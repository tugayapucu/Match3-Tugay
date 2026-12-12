"""Generate the single-cell selection tint using the HUD mask and PNG writer."""
import argparse
from pathlib import Path

from GenerateHudSprites import Canvas, SCALE, constant, coverage, rounded_rect


def generate():
    # Design coordinates are in pixels. The HUD rasterizer takes canvas units.
    size = 120 // SCALE
    inset = 4 / SCALE
    shape = rounded_rect(inset, inset, size - inset, size - inset, 22 / SCALE)
    canvas = Canvas(size, size)
    canvas.paint(coverage(size, size, shape), constant((200, 215, 255, 33 / 255)))
    return canvas.png()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    args.output.write_bytes(generate())
