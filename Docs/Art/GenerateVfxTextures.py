"""Special-item VFX textures (Phase 18.6.2); Python standard library only, deterministic output.

Run from any directory: python /path/to/GenerateVfxTextures.py [--out DIR]
The default output folder is Assets/Art/Vfx. Every texture is white with a soft alpha shape, so one set serves every
effect: SpriteRenderers, particles and lines tint it at runtime.

- VfxGlow.png (128 x 128): a round glow with a bright core, for flashes, takeoff and impact pulses and particles.
- VfxRing.png (256 x 256): a soft ring at 78 % of the radius, for the Nova shockwave and the Wisp impact.
- VfxStreak.png (256 x 64): a horizontal energy streak with a bright centre line and soft ends, for Beam strips and for
  Wisp trails and Spectrum arcs (as the line material's texture).

Each pixel samples 4 x 4 sub-pixels. Only +, -, *, / and exp are used, so the output does not depend on the platform.
"""
import argparse
import math
from pathlib import Path
import struct
import zlib

SAMPLES = 4


def png(width, height, alpha_rows):
    raw = bytearray()
    for row in alpha_rows:
        raw.append(0)
        for alpha in row:
            raw += bytes((255, 255, 255, alpha))

    def chunk(kind, data):
        return struct.pack('!I', len(data)) + kind + data + struct.pack('!I', zlib.crc32(kind + data))

    header = struct.pack('!IIBBBBB', width, height, 8, 6, 0, 0, 0)
    return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', header)
            + chunk(b'IDAT', zlib.compress(bytes(raw), 9)) + chunk(b'IEND', b''))


def render(width, height, shape):
    rows = []
    for py in range(height):
        row = []
        for px in range(width):
            total = 0.0
            for sy in range(SAMPLES):
                for sx in range(SAMPLES):
                    # Normalised coordinates in [-1, 1], y up.
                    u = ((px + (sx + 0.5) / SAMPLES) / width) * 2.0 - 1.0
                    v = 1.0 - ((py + (sy + 0.5) / SAMPLES) / height) * 2.0
                    total += shape(u, v)
            row.append(max(0, min(255, int(total / (SAMPLES * SAMPLES) * 255.0 + 0.5))))
        rows.append(row)
    return rows


def glow(u, v):
    r = math.sqrt(u * u + v * v)
    if r >= 1.0:
        return 0.0
    # A soft halo plus a tighter bright core; both reach zero at the edge.
    edge = (1.0 - r) * (1.0 - r)
    return min(1.0, 0.55 * math.exp(-(r / 0.45) ** 2) + 0.45 * math.exp(-(r / 0.16) ** 2)) * min(1.0, edge * 4.0)


def ring(u, v):
    r = math.sqrt(u * u + v * v)
    if r >= 1.0:
        return 0.0
    band = math.exp(-((r - 0.78) / 0.085) ** 2)
    fill = 0.12 * math.exp(-((r - 0.62) / 0.2) ** 2)
    return min(1.0, band + fill) * min(1.0, (1.0 - r) * 12.0)


def streak(u, v):
    across = math.exp(-(v / 0.42) ** 2) * 0.6 + math.exp(-(v / 0.12) ** 2) * 0.4
    end = min(1.0, (1.0 - abs(u)) / 0.18)
    end = end * end * (3.0 - 2.0 * end)
    return min(1.0, across) * end * min(1.0, (1.0 - abs(v)) * 6.0)


TEXTURES = {
    'VfxGlow.png': (128, 128, glow),
    'VfxRing.png': (256, 256, ring),
    'VfxStreak.png': (256, 64, streak),
}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path)
    args = parser.parse_args()
    out = args.out or Path(__file__).resolve().parents[2] / 'Assets' / 'Art' / 'Vfx'
    out.mkdir(parents=True, exist_ok=True)
    for name, (width, height, shape) in TEXTURES.items():
        (out / name).write_bytes(png(width, height, render(width, height, shape)))
        print(name, width, height)


if __name__ == '__main__':
    main()
