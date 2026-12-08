"""Rasterize the frozen B4-A background CSS to opaque sRGB PNGs (stdlib only)."""

import argparse
import hashlib
import math
import struct
import zlib
from array import array
from pathlib import Path


# The frozen HTML uses absolute ellipse radii and a transparent stop.
# Centers and the base gradient midpoint are relative to the reference screen.
PALETTES = {
    "tall": ((19, 27, 84), (12, 18, 64), (7, 10, 38), .46),
    "regular": ((19, 27, 84), (12, 18, 64), (7, 10, 38), .46),
    "compact": ((18, 26, 82), (12, 18, 64), (8, 11, 42), .50),
}
GLOWS = {
    "tall": ((.09, 1100, 620, .24), (.60, 900, 700, .12)),
    "regular": ((.07, 1100, 560, .24), (.57, 900, 700, .12)),
    "compact": ((.00, 900, 420, .22), (.55, 800, 600, .11)),
}
FIRST_STARS = (
    (360, 420), (0, 0), .50,
    ((.12, .18, 2.0, (255, 255, 255), .90),
     (.68, .07, 1.5, (255, 255, 255), .70),
     (.41, .63, 1.5, (200, 210, 255), .80),
     (.88, .44, 2.0, (255, 255, 255), .60),
     (.27, .89, 1.5, (255, 255, 255), .50)),
)
SECOND_STARS = (
    (610, 530), (120, 60), .35,
    ((.30, .40, 2.5, (255, 255, 255), .90),
     (.80, .75, 1.5, (190, 200, 255), .80),
     (.55, .15, 1.5, (255, 255, 255), .60)),
)


def paint_glows(width, height, profile, units):
    top, middle, bottom, middle_stop = PALETTES[profile]
    violet, blue = GLOWS[profile]
    v_center, v_rx, v_ry, v_opacity = violet
    b_center, b_rx, b_ry, b_opacity = blue
    center_x = width / 2
    violet_x = [(((x + .5 - center_x) * units) / (v_rx * .62)) ** 2 for x in range(width)]
    blue_x = [(((x + .5 - center_x) * units) / (b_rx * .66)) ** 2 for x in range(width)]
    pixels = array("f")
    for y in range(height):
        t = (y + .5) / height
        if t < middle_stop:
            a, b, f = top, middle, t / middle_stop
        else:
            a, b, f = middle, bottom, (t - middle_stop) / (1 - middle_stop)
        r, g, b = (first + (last - first) * f for first, last in zip(a, b))
        vy = (((t - v_center) * height * units) / (v_ry * .62)) ** 2
        by = (((t - b_center) * height * units) / (b_ry * .66)) ** 2
        scanline = array("f")
        for vx, bx in zip(violet_x, blue_x):
            v = v_opacity * max(0, 1 - math.sqrt(vx + vy))
            wash = b_opacity * max(0, 1 - math.sqrt(bx + by))
            scanline.extend(((r + (56-r)*wash) * (1-v) + 104*v,
                             (g + (96-g)*wash) * (1-v) + 92*v,
                             (b + (235-b)*wash) * (1-v) + 235*v))
        pixels.extend(scanline)
    return pixels


def paint_stars(pixels, width, height, units, layer):
    (tile_w, tile_h), (offset_x, offset_y), group_alpha, stars = layer
    # Frozen CSS circles use a 1 u fade outside their solid stops. Sample
    # 4x4 subpixels before quantization to retain these small highlights.
    offsets = tuple((i + .5) / 4 for i in range(4))
    for tile_y in range(-1, math.ceil(height * units / tile_h) + 1):
        for tile_x in range(-1, math.ceil(width * units / tile_w) + 1):
            for x, y, radius, color, opacity in stars:
                cx = (offset_x + tile_w * (tile_x + x)) / units
                cy = (offset_y + tile_h * (tile_y + y)) / units
                outer = (radius + 1) / units
                for py in range(max(0, math.floor(cy - outer)), min(height, math.ceil(cy + outer))):
                    for px in range(max(0, math.floor(cx - outer)), min(width, math.ceil(cx + outer))):
                        coverage = sum(max(0, min(1, radius + 1 -
                            math.hypot(px + dx - cx, py + dy - cy) * units))
                            for dx in offsets for dy in offsets) / 16
                        a = coverage * opacity * group_alpha
                        index = 3 * (py * width + px)
                        for channel, value in enumerate(color):
                            old = pixels[index + channel]
                            pixels[index + channel] = old + a * (value - old)


def noise_byte(x, y):
    # Coordinate hash. A shared offset for R, G and B avoids chromatic speckle.
    value = ((x + 1) * 0x9E3779B1 + (y + 1) * 0x85EBCA77) & 0xFFFFFFFF
    value ^= value >> 16
    value = (value * 0x7FEB352D) & 0xFFFFFFFF
    value ^= value >> 15
    value = (value * 0x846CA68B) & 0xFFFFFFFF
    value ^= value >> 16
    return (value & 255) / 256 - .5


def png_bytes(width, height, pixels, dither):
    raw = bytearray()
    for y in range(height):
        row = bytearray(1 + 3 * width)  # Filter 0 for each row.
        for x in range(width):
            start = 3 * (y * width + x)
            offset = noise_byte(x, y) if dither else 0
            for channel in range(3):
                row[1 + 3*x + channel] = min(255, max(0, math.floor(pixels[start + channel] + offset + .5)))
        raw.extend(row)

    def chunk(kind, data):
        return (struct.pack("!I", len(data)) + kind + data
                + struct.pack("!I", zlib.crc32(kind + data)))

    head = struct.pack("!IIBBBBB", width, height, 8, 2, 0, 0, 0)
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", head) + chunk(b"sRGB", b"\0")
            + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


def generate(profile, width, height, output, *, dither):
    units = 1080 / width
    pixels = paint_glows(width, height, profile, units)
    paint_stars(pixels, width, height, units, FIRST_STARS)
    if profile != "compact":
        paint_stars(pixels, width, height, units, SECOND_STARS)
    data = png_bytes(width, height, pixels, dither)
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_bytes(data)
    print(f"{hashlib.sha256(data).hexdigest()}  {output}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--profile", choices=PALETTES, default="tall")
    parser.add_argument("--size", nargs=2, type=int, default=(720, 1560))
    parser.add_argument("--dither", action=argparse.BooleanOptionalAction, default=True)
    args = parser.parse_args()
    generate(args.profile, *args.size, args.output, dither=args.dither)
