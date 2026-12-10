"""Bake the frozen B4-A chessboard treatment into a centered, transparent PNG."""

import argparse
from array import array
import hashlib
import importlib.util
import json
import math
from pathlib import Path
import struct
import sys
import zlib

# Use the audited CSS three-box blur from the HUD generator. Keep its
# 2x settings intact on disk and perform this import without bytecode.
sys.dont_write_bytecode = True

hud_path = Path(__file__).with_name("GenerateHudSprites.py")
spec = importlib.util.spec_from_file_location("hud_art", hud_path)
hud = importlib.util.module_from_spec(spec)
spec.loader.exec_module(hud)
hud.SCALE = 1

CELL = 120
CHECKER = 8 * CELL
WIDTH = HEIGHT = 1368
SAMPLES = 4


def rect_mask(width, height, rect, radius):
    """Coverage of a rounded rectangle using four rows of four subpixels."""
    left, top, right, bottom = rect
    mask = array("f", [0]) * (width * height)
    for y in range(max(0, math.floor(top)), min(height, math.ceil(bottom))):
        spans = []
        for sy in range(SAMPLES):
            py = y + (sy + .5) / SAMPLES
            if not top <= py <= bottom:
                continue
            dy = py - min(max(py, top + radius), bottom - radius)
            inset = radius - math.sqrt(max(0.0, radius * radius - dy * dy))
            start = max(0, math.ceil((left + inset) * SAMPLES - .5))
            stop = min(width * SAMPLES, math.floor((right - inset) * SAMPLES - .5) + 1)
            if stop > start:
                spans.append((start, stop))
        if not spans:
            continue
        first = min(start for start, _ in spans) // SAMPLES
        last = math.ceil(max(stop for _, stop in spans) / SAMPLES)
        full_start = math.ceil(max(start for start, _ in spans) / SAMPLES)
        full_stop = min(stop for _, stop in spans) // SAMPLES
        row = y * width
        if full_start < full_stop:
            mask[row + full_start:row + full_stop] = array("f", [len(spans) / SAMPLES]) * (full_stop - full_start)
        for x in list(range(first, min(full_start, last))) + list(range(max(full_start, full_stop), last)):
            lo, hi = x * SAMPLES, (x + 1) * SAMPLES
            count = sum(max(0, min(stop, hi) - max(start, lo)) for start, stop in spans)
            mask[row + x] = count / (SAMPLES * SAMPLES)
    return mask


def inset(rect, pad):
    l, t, r, b = rect
    return l + pad, t + pad, r - pad, b - pad


def shift(rect, dy):
    l, t, r, b = rect
    return l, t + dy, r, b + dy


class PanelImage:
    def __init__(self):
        self.pixels = array("f", [0]) * (4 * WIDTH * HEIGHT)

    @staticmethod
    def channels(rgb):
        return tuple(c / 255 for c in rgb)

    def paint(self, mask, rgb, opacity):
        red, green, blue = self.channels(rgb)
        for i, coverage in enumerate(mask):
            if coverage:
                self.over(i, red, green, blue, opacity * coverage)

    def over(self, index, r, g, b, alpha):
        p = 4 * index
        keep = 1 - alpha
        self.pixels[p] = r * alpha + self.pixels[p] * keep
        self.pixels[p + 1] = g * alpha + self.pixels[p + 1] * keep
        self.pixels[p + 2] = b * alpha + self.pixels[p + 2] * keep
        self.pixels[p + 3] = alpha + self.pixels[p + 3] * keep

    def encode(self):
        # CSS layers accumulate in premultiplied sRGB. Store straight RGBA
        # for Unity to decode and composite onto the scene in linear light.
        pixels = bytearray(WIDTH * HEIGHT * 4)
        for p in range(0, len(pixels), 4):
            alpha = self.pixels[p + 3]
            a = round(255 * alpha)
            if a:
                straight = [self.pixels[p+c] / alpha for c in range(3)]
                pixels[p:p + 4] = bytes([min(255, max(0, round(255 * c))) for c in straight] + [a])
        raw = bytearray()
        for y in range(HEIGHT):
            raw.append(0)
            raw.extend(pixels[y * WIDTH * 4:(y + 1) * WIDTH * 4])
        def chunk(kind, data):
            return struct.pack("!I", len(data)) + kind + data + struct.pack("!I", zlib.crc32(kind + data))
        header = struct.pack("!IIBBBBB", WIDTH, HEIGHT, 8, 6, 0, 0, 0)
        png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"sRGB", b"\0")
        png += chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
        return png, pixels


def bake():
    padding = 24
    shell_size = CHECKER + 2 * padding
    radius = 48
    checker_radius = 28
    cell_radius = 22
    cell_inset = 4
    drop_y = 28
    drop_blur = 56
    halo_blur = 90
    border = 2
    cell_shade = 3
    i = (WIDTH - CHECKER) // 2
    grid = i, i, i + CHECKER, i + CHECKER
    shell = inset(grid, -padding)
    inside = inset(shell, border)
    outer = rect_mask(WIDTH, HEIGHT, shell, radius)
    inner = rect_mask(WIDTH, HEIGHT, inside, radius - border)
    panel = PanelImage()

    halo = hud.blur(outer, WIDTH, HEIGHT, halo_blur)
    panel.paint((a * (1-b) for a,b in zip(halo, outer)), (70, 90, 255), .10)
    del halo
    shadow = hud.blur(rect_mask(WIDTH, HEIGHT, shift(shell, drop_y), radius), WIDTH, HEIGHT, drop_blur)
    panel.paint((a * (1-b) for a,b in zip(shadow, outer)), (3, 5, 25), .50)
    del shadow
    panel.paint(outer, (7, 10, 38), .86)
    lowered = rect_mask(WIDTH, HEIGHT, shift(inside, border), radius - border)
    panel.paint((max(0, a-b) for a,b in zip(inner, lowered)), (255, 255, 255), .07)
    panel.paint((max(0, a-b) for a,b in zip(outer, inner)), (150, 165, 255), .20)
    del outer, inner, lowered

    checker = rect_mask(WIDTH, HEIGHT, grid, checker_radius)
    color = panel.channels((130, 150, 255))
    for y in range(CHECKER):
        for x in range(CHECKER):
            pixel = (y + i) * WIDTH + x + i
            alpha = .055 if (x // CELL + y // CELL) % 2 else .02
            if checker[pixel]:
                panel.over(pixel, *color, alpha * checker[pixel])

    rect = (cell_inset, cell_inset, CELL - cell_inset, CELL - cell_inset)
    tile = rect_mask(CELL, CELL, rect, cell_radius)
    raised = rect_mask(CELL, CELL, shift(rect, -cell_shade), cell_radius)
    fill = panel.channels((160, 175, 255))
    for cell_y in range(8):
        for cell_x in range(8):
            for y in range(CELL):
                row = (i + cell_y * CELL + y) * WIDTH + i + cell_x * CELL
                for x in range(CELL):
                    p = y * CELL + x
                    if tile[p]:
                        panel.over(row + x, *fill, .04 * tile[p])
                        if tile[p] > raised[p]:
                            panel.over(row + x, 0, 0, 0, .18 * (tile[p] - raised[p]))
    return panel, shell_size, radius


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    panel, shell_size, radius = bake()
    png, pixels = panel.encode()
    alpha = pixels[3::4]
    box = [WIDTH, HEIGHT, -1, -1]
    for i, value in enumerate(alpha):
        if value:
            x, y = i % WIDTH, i // WIDTH
            box = [min(box[0], x), min(box[1], y), max(box[2], x), max(box[3], y)]
    guards = [box[0], box[1], WIDTH - 1 - box[2], HEIGHT - 1 - box[3]]
    assert min(guards) >= 8, guards
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_bytes(png)
    stats = {
        "size": [WIDTH, HEIGHT], "pixels_per_cell": CELL, "checker_px": CHECKER,
        "shell_px": shell_size, "radius_px": radius, "center_px": [WIDTH / 2, HEIGHT / 2],
        "nonzero_alpha_bounds_inclusive": box, "transparent_guard_px_LTRB": guards,
        "outermost_pixel_alpha": 0, "rgba32_bytes": WIDTH * HEIGHT * 4,
        "sha256": hashlib.sha256(png).hexdigest(),
    }
    args.output.with_suffix(".json").write_text(json.dumps(stats, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(stats))


if __name__ == "__main__":
    main()
