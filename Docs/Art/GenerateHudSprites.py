"""HUD sprites from the approved B4-A Final Polish v3 design; Python standard library only.

Run from any directory: python /path/to/GenerateHudSprites.py [--tier compact|regular|tall] [--buttons [--palette primary]] [--out DIR]
The default tier is Compact. The output folder is Assets/Art/Hud/<Tier> for HUD sprites
and Assets/Art/Hud/Buttons/<Tier> for the shared button controls (Buttons/Primary for --palette primary).

Dimensions are in Canvas units (u) at the 1080-wide reference. Sprites are drawn at 2 pixels per
unit and imported at 200 pixels per unit,
so they stay sharp where the Canvas scales up (1440-wide screens draw 1.33 pixels per unit).

Shapes are anti-aliased with 4 x 4 samples per pixel. Colours are mixed like the browser that renders
the design: premultiplied, in sRGB. Blurs use the three box blurs the CSS filter specification
describes for a Gaussian. Only additions, multiplications, divisions and square roots are used, so
the output does not depend on the platform's maths library. Regular and Tall use the same baked
progress-fill highlight.
"""
import argparse
from functools import partial
import math
from pathlib import Path
import struct
import zlib


SCALE = 2          # pixels per unit
SAMPLES = 4        # samples per axis and pixel

# HUD shell: 112 u tall, radius 34, 2 u stroke, vertical gradient, 2 u inner top highlight.
SHELL_HEIGHT = 112
SHELL_RADIUS = 34
SHELL_STROKE = 2
SHELL_WIDTH = 2 * SHELL_RADIUS + 4          # 4 u straight centre column, stretched by the 9-slice
SHELL_TOP = (40, 50, 132, 0.84)
SHELL_BOTTOM = (22, 29, 84, 0.88)
SHELL_STROKE_COLOR = (150, 165, 255, 0.20)
SHELL_HIGHLIGHT = (255, 255, 255, 0.09)

# Drop shadow: 0 18 u offset, 40 u blur, rgba(3, 5, 25, .5); drawn only outside the shell, like CSS.
SHADOW_OFFSET = 18
SHADOW_BLUR = 40                            # CSS blur radius; the Gaussian's sigma is half of it
SHADOW_COLOR = (3, 5, 25, 0.5)
SHADOW_MARGIN = 60                          # covers the blur's full reach (about 1.5 box widths)

# Goal halo: 80 u circle, radial rgba(80, 160, 255, .28) to transparent at 70% of the corner distance.
HALO_SIZE = 80
HALO_COLOR = (80, 160, 255, 0.28)

# Goal bar: 14 u tall, radius 7. The track adds a 2 u ring outside the bar and an inset shadow
# (0 2 u offset, 4 u blur, rgba(0, 0, 0, .6)) inside it.
BAR_HEIGHT = 14
BAR_RADIUS = 7
TRACK_RING = 2
TRACK_COLOR = (7, 11, 42, 1.0)
TRACK_RING_COLOR = (150, 165, 255, 0.12)
TRACK_SHADOW_OFFSET = 2
TRACK_SHADOW_BLUR = 4
TRACK_SHADOW_COLOR = (0, 0, 0, 0.6)
TRACK_WIDTH = 2 * (BAR_RADIUS + TRACK_RING) + 16    # long enough that the centre column is uniform
FILL_WIDTH = 2 * BAR_RADIUS + 4
FILL_STOPS = ((0.0, (127, 228, 255, 1.0)), (0.45, (58, 168, 255, 1.0)), (1.0, (43, 107, 255, 1.0)))
FILL_HIGHLIGHT = (255, 255, 255, 0.5)

REGULAR_SHELL_HEIGHT = 440
REGULAR_SHELL_RADIUS = 48
REGULAR_SHELL_WIDTH = 2 * REGULAR_SHELL_RADIUS + 4
REGULAR_WELL_RADIUS = 32
REGULAR_WELL_WIDTH = 2 * REGULAR_WELL_RADIUS + 4
REGULAR_BAR_HEIGHT = 24
REGULAR_BAR_RADIUS = 12
TALL_SHELL_HEIGHT = 700
TALL_BAR_HEIGHT = 32
TALL_BAR_RADIUS = 16


def rounded_rect(x0, y0, x1, y1, radius):
    def inside(x, y):
        if x < x0 or x > x1 or y < y0 or y > y1:
            return False
        dx = x - min(max(x, x0 + radius), x1 - radius)
        dy = y - min(max(y, y0 + radius), y1 - radius)
        return dx * dx + dy * dy <= radius * radius
    return inside


def coverage(width, height, test):
    """Fraction of each pixel's samples for which test(x, y) holds; x and y in units."""
    pixels_w, pixels_h = width * SCALE, height * SCALE
    offsets = [(k + 0.5) / SAMPLES for k in range(SAMPLES)]
    result = []
    for py in range(pixels_h):
        for px in range(pixels_w):
            hits = 0
            for oy in offsets:
                y = (py + oy) / SCALE
                for ox in offsets:
                    if test((px + ox) / SCALE, y):
                        hits += 1
            result.append(hits / (SAMPLES * SAMPLES))
    return result


def box_sizes(blur_radius):
    """The CSS filter specification's three box blurs for sigma = blur_radius / 2, in pixels."""
    sigma = blur_radius / 2 * SCALE
    d = int(sigma * 3 * math.sqrt(2 * math.pi) / 4 + 0.5)
    if d % 2:
        return [(d, 0), (d, 0), (d, 0)]
    return [(d, -1), (d, 0), (d + 1, 0)]     # two even boxes shifted half a pixel each way, then d + 1


def box_blur_1d(values, size, shift):
    """Mean over a window of `size` samples; values outside are 0.

    An odd window is centred on the sample. An even window cannot be: shift -1 puts the extra sample
    on the left, shift 0 on the right.
    """
    count = len(values)
    low = -(size // 2)
    if size % 2 == 0 and shift == 0:
        low += 1
    prefix = [0.0]
    for value in values:
        prefix.append(prefix[-1] + value)
    out = []
    for i in range(count):
        start = min(max(i + low, 0), count)
        end = min(max(i + low + size, 0), count)
        out.append((prefix[end] - prefix[start]) / size)
    return out


def blur(mask, width, height, blur_radius):
    pixels_w, pixels_h = width * SCALE, height * SCALE
    data = list(mask)
    for size, shift in box_sizes(blur_radius):
        for row in range(pixels_h):
            data[row * pixels_w:(row + 1) * pixels_w] = box_blur_1d(
                data[row * pixels_w:(row + 1) * pixels_w], size, shift)
    for size, shift in box_sizes(blur_radius):
        for col in range(pixels_w):
            column = box_blur_1d(data[col::pixels_w], size, shift)
            for row in range(pixels_h):
                data[row * pixels_w + col] = column[row]
    return data


def mix(stops, t):
    """CSS gradient colour at t: stops interpolated premultiplied, returned premultiplied."""
    if t <= stops[0][0]:
        return premultiply(stops[0][1])
    for (t0, c0), (t1, c1) in zip(stops, stops[1:]):
        if t <= t1:
            f = (t - t0) / (t1 - t0)
            p0, p1 = premultiply(c0), premultiply(c1)
            return tuple(a + (b - a) * f for a, b in zip(p0, p1))
    return premultiply(stops[-1][1])


def premultiply(color):
    r, g, b, a = color
    return (r * a, g * a, b * a, a)


class Canvas:
    def __init__(self, width, height):
        self.width, self.height = width, height
        self.pixels = [(0.0, 0.0, 0.0, 0.0)] * (width * SCALE * height * SCALE)

    def paint(self, amounts, color_at_row):
        """Composite a premultiplied colour (per pixel row) over the canvas, scaled by amounts."""
        pixels_w = self.width * SCALE
        for i, amount in enumerate(amounts):
            if amount <= 0:
                continue
            r, g, b, a = color_at_row(i // pixels_w)
            r, g, b, a = r * amount, g * amount, b * amount, a * amount
            dr, dg, db, da = self.pixels[i]
            keep = 1 - a
            self.pixels[i] = (r + dr * keep, g + dg * keep, b + db * keep, a + da * keep)

    def png(self):
        pixels_w, pixels_h = self.width * SCALE, self.height * SCALE
        raw = bytearray()
        for row in range(pixels_h):
            raw.append(0)
            for r, g, b, a in self.pixels[row * pixels_w:(row + 1) * pixels_w]:
                alpha = round(a * 255)
                if alpha == 0:
                    raw += b'\0\0\0\0'
                else:
                    raw += bytes((min(255, round(r / a)), min(255, round(g / a)), min(255, round(b / a)), alpha))

        def chunk(kind, data):
            return struct.pack('!I', len(data)) + kind + data + struct.pack('!I', zlib.crc32(kind + data))

        return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('!2I5B', pixels_w, pixels_h, 8, 6, 0, 0, 0))
                + chunk(b'IDAT', zlib.compress(bytes(raw), 9)) + chunk(b'IEND', b''))


def constant(color):
    value = premultiply(color)
    return lambda row: value


def shell(width=SHELL_WIDTH, height=SHELL_HEIGHT, radius=SHELL_RADIUS):
    canvas = Canvas(width, height)
    outer = rounded_rect(0, 0, width, height, radius)
    s = SHELL_STROKE
    inner = rounded_rect(s, s, width - s, height - s, radius - s)
    lowered = rounded_rect(s, 2 * s, width - s, height, radius - s)
    stops = ((0.0, SHELL_TOP), (1.0, SHELL_BOTTOM))
    canvas.paint(coverage(width, height, outer), lambda row: mix(stops, (row + 0.5) / (height * SCALE)))
    # Inset 0 2 u highlight: the padding box minus itself moved down 2 u, under the stroke.
    canvas.paint(coverage(width, height, lambda x, y: inner(x, y) and not lowered(x, y)),
                 constant(SHELL_HIGHLIGHT))
    canvas.paint(coverage(width, height, lambda x, y: outer(x, y) and not inner(x, y)),
                 constant(SHELL_STROKE_COLOR))
    return canvas


def shadow(shell_width=SHELL_WIDTH, shell_height=SHELL_HEIGHT, radius=SHELL_RADIUS,
           offset=SHADOW_OFFSET, blur_radius=SHADOW_BLUR, margin=SHADOW_MARGIN, color=SHADOW_COLOR):
    """Cut the rounded rectangle out of its downward-offset drop shadow, as in CSS."""
    width = shell_width + 2 * margin
    height = shell_height + 2 * margin
    top, left = margin - offset, margin
    cast = rounded_rect(left, margin, left + shell_width, margin + shell_height, radius)
    body = rounded_rect(left, top, left + shell_width, top + shell_height, radius)
    blurred = blur(coverage(width, height, cast), width, height, blur_radius)
    under = coverage(width, height, body)
    canvas = Canvas(width, height)
    canvas.paint([b * (1 - u) for b, u in zip(blurred, under)], constant(color))
    return canvas


def halo(size=HALO_SIZE, middle_alpha=None):
    canvas = Canvas(size, size)
    centre = size / 2
    end = 0.7 * math.sqrt(2) * centre
    middle = 0.48 * math.sqrt(2) * centre
    middle_amount = middle_alpha / HALO_COLOR[3] if middle_alpha is not None else None
    pixels = size * SCALE
    amounts = []
    for py in range(pixels):
        for px in range(pixels):
            dx, dy = (px + 0.5) / SCALE - centre, (py + 0.5) / SCALE - centre
            distance = math.sqrt(dx * dx + dy * dy)
            if middle_amount is None:
                amount = max(0.0, 1 - distance / end)
            elif distance <= middle:
                amount = 1 + (middle_amount - 1) * distance / middle
            else:
                amount = max(0.0, middle_amount * (end - distance) / (end - middle))
            amounts.append(amount)
    canvas.paint(amounts, constant(HALO_COLOR))
    return canvas


def track(width=TRACK_WIDTH, bar_height=BAR_HEIGHT, radius=BAR_RADIUS,
          shadow_offset=TRACK_SHADOW_OFFSET, shadow_blur=TRACK_SHADOW_BLUR):
    height = bar_height + 2 * TRACK_RING
    ring = TRACK_RING
    outer = rounded_rect(0, 0, width, height, radius + ring)
    bar = rounded_rect(ring, ring, width - ring, height - ring, radius)
    bar_cover = coverage(width, height, bar)
    canvas = Canvas(width, height)
    # The 2 u ring is an outer box-shadow spread: drawn outside the bar only.
    canvas.paint(coverage(width, height, lambda x, y: outer(x, y) and not bar(x, y)), constant(TRACK_RING_COLOR))
    canvas.paint(bar_cover, constant(TRACK_COLOR))
    # Inset shadow: the blurred area outside the lowered bar, kept inside the bar.
    paint_inset_shadow(canvas, ring, radius, bar_cover, shadow_offset, shadow_blur, TRACK_SHADOW_COLOR)
    return canvas


def paint_inset_shadow(canvas, inset, radius, inside, offset, blur_radius, color):
    width, height = canvas.width, canvas.height
    lowered = rounded_rect(inset, inset + offset, width - inset, height - inset + offset, radius)
    lit = blur(coverage(width, height, lowered), width, height, blur_radius)
    canvas.paint([(1 - light) * area for light, area in zip(lit, inside)], constant(color))


def fill(width=FILL_WIDTH, height=BAR_HEIGHT, radius=BAR_RADIUS, highlight=False):
    canvas = Canvas(width, height)
    shape = rounded_rect(0, 0, width, height, radius)
    canvas.paint(coverage(width, height, shape), lambda row: mix(FILL_STOPS, (row + 0.5) / (height * SCALE)))
    if highlight:
        lowered = rounded_rect(0, 2, width, height + 2, radius)
        canvas.paint(coverage(width, height, lambda x, y: shape(x, y) and not lowered(x, y)),
                     constant(FILL_HIGHLIGHT))
    return canvas


def well(height, opacity, shadow_offset, shadow_blur, shadow_opacity):
    width, radius, stroke = REGULAR_WELL_WIDTH, REGULAR_WELL_RADIUS, 2
    outer = rounded_rect(0, 0, width, height, radius)
    inner = rounded_rect(stroke, stroke, width - stroke, height - stroke, radius - stroke)
    inside = coverage(width, height, inner)
    canvas = Canvas(width, height)
    canvas.paint(inside, constant((8, 12, 44, opacity)))
    paint_inset_shadow(canvas, stroke, radius - stroke, inside, shadow_offset, shadow_blur,
                       (0, 0, 0, shadow_opacity))
    canvas.paint(coverage(width, height, lambda x, y: outer(x, y) and not inner(x, y)),
                 constant(TRACK_RING_COLOR))
    return canvas


def gem_shadow(size=176, radius_x=64, radius_y=50, offset=8, blur_radius=12):
    # One soft ellipse per tier, shared by all six goal gems.
    centre = size / 2

    def ellipse(x, y):
        dx = (x - centre) / radius_x
        dy = (y - centre - offset) / radius_y
        return dx * dx + dy * dy <= 1

    mask = coverage(size, size, ellipse)
    canvas = Canvas(size, size)
    canvas.paint(blur(mask, size, size, blur_radius), constant((0, 0, 0, 0.42)))
    return canvas


def level_rule():
    width, height = 170, 2
    canvas = Canvas(width, height)
    # The prefab mirrors this image for the right rule, with the bright end facing the label.
    pixels = width * SCALE
    amounts = [(x + 0.5) / pixels for x in range(pixels)] * (height * SCALE)
    canvas.paint(amounts, constant((255, 203, 82, 0.40)))
    return canvas


COMPACT_SPRITES = {
    'HudShell.png': shell,
    'HudShellShadow.png': shadow,
    'GoalHalo.png': halo,
    'GoalTrack.png': track,
    'GoalFill.png': fill,
}

REGULAR_SPRITES = {
    'HudShell.png': partial(shell, REGULAR_SHELL_WIDTH, REGULAR_SHELL_HEIGHT, REGULAR_SHELL_RADIUS),
    'HudShellShadow.png': partial(shadow, REGULAR_SHELL_WIDTH, REGULAR_SHELL_HEIGHT, REGULAR_SHELL_RADIUS,
                                  offset=28, blur_radius=56, margin=84),
    'MissionWell.png': partial(well, 216, opacity=0.55, shadow_offset=6, shadow_blur=18, shadow_opacity=0.32),
    'StatWell.png': partial(well, 96, opacity=0.45, shadow_offset=4, shadow_blur=12, shadow_opacity=0.22),
    'GoalHalo.png': partial(halo, 160, middle_alpha=0.08),
    'GemShadow.png': gem_shadow,
    'LevelRule.png': level_rule,
    'GoalTrack.png': partial(track, 44, REGULAR_BAR_HEIGHT, REGULAR_BAR_RADIUS, shadow_offset=3, shadow_blur=6),
    'GoalFill.png': partial(fill, 28, REGULAR_BAR_HEIGHT, REGULAR_BAR_RADIUS, highlight=True),
}

TALL_SPRITES = {
    'HudShell.png': partial(shell, REGULAR_SHELL_WIDTH, TALL_SHELL_HEIGHT, REGULAR_SHELL_RADIUS),
    'HudShellShadow.png': partial(shadow, REGULAR_SHELL_WIDTH, TALL_SHELL_HEIGHT, REGULAR_SHELL_RADIUS,
                                  offset=28, blur_radius=56, margin=84),
    'MissionWell.png': partial(well, 324, opacity=0.55, shadow_offset=6, shadow_blur=18, shadow_opacity=0.32),
    'StatWell.png': partial(well, 176, opacity=0.45, shadow_offset=4, shadow_blur=12, shadow_opacity=0.22),
    'GoalHalo.png': partial(halo, 216, middle_alpha=0.08),
    'GemShadow.png': partial(gem_shadow, 224, radius_x=84, radius_y=66, offset=10, blur_radius=16),
    'GoalTrack.png': partial(track, 52, TALL_BAR_HEIGHT, TALL_BAR_RADIUS, shadow_offset=3, shadow_blur=6),
    'GoalFill.png': partial(fill, 36, TALL_BAR_HEIGHT, TALL_BAR_RADIUS, highlight=True),
}

# Tall references Regular's existing LevelRule sprite.
TIERS = {'compact': COMPACT_SPRITES, 'regular': REGULAR_SPRITES, 'tall': TALL_SPRITES}

# Height, radius, lip, shadow offset and CSS blur in Canvas units.
BUTTON_GEOMETRY = {'compact': (112, 34, 10, 12, 24),
                   'regular': (136, 40, 12, 14, 28),
                   'tall': (144, 40, 12, 14, 28)}


# Lip, face stops (0%, 60%, 100%), stroke and highlight per palette. Standard is the shared gameplay
# button; Primary is the Phase 18.5 violet-magenta Main Menu Play face (#D65CFF to #8030E0, approved
# in Concept Revision B), drawn on the same geometry.
BUTTON_PALETTES = {
    'standard': {'lip': (10, 14, 54),
                 'Normal': ([(46, 54, 136), (35, 42, 112), (29, 35, 96)], (150, 165, 255, .28), .12),
                 'Highlighted': (None, (170, 185, 255, .5), .12),
                 # Provisional muted palette for the later modal-dimmer review.
                 'Disabled': ([(37, 42, 75), (31, 35, 65), (26, 30, 56)], (150, 165, 255, .16), .05)},
    'primary': {'lip': (32, 10, 78),
                'Normal': ([(214, 92, 255), (162, 66, 236), (128, 48, 224)], (246, 200, 255, .34), .16),
                'Highlighted': (None, (252, 222, 255, .55), .16),
                'Disabled': ([(84, 58, 122), (72, 48, 106), (62, 42, 94)], (246, 200, 255, .16), .05)},
}


def button_surface(width, height, radius, lip, state, palette='standard'):
    face_height = height - lip
    top = lip if state == 'Pressed' else 0
    face = rounded_rect(0, top, width, top + face_height, radius)
    inner = rounded_rect(2, top + 2, width - 2, top + face_height - 2, radius - 2)
    lowered = rounded_rect(2, top + 4, width - 2, top + face_height, radius - 2)
    canvas = Canvas(width, height)
    colours = BUTTON_PALETTES[palette]
    canvas.paint(coverage(width, height, rounded_rect(0, 0, width, height, radius)),
                 constant((*colours['lip'], 1)))
    colors, stroke, highlight = colours['Normal']
    if state == 'Highlighted':
        # Brighten the Normal stops by 10% in sRGB, clamped to 8 bits.
        colors = [tuple(min(255, round(c * 1.1)) for c in rgb) for rgb in colors]
        stroke, highlight = colours['Highlighted'][1:]
    elif state == 'Disabled':
        colors, stroke, highlight = colours['Disabled']
    stops = [(pos, (*rgb, 1)) for pos, rgb in zip((0, .6, 1), colors)]
    canvas.paint(coverage(width, height, face),
                 lambda row: mix(stops, ((row + .5) / SCALE - top) / face_height))
    canvas.paint(coverage(width, height, lambda x, y: inner(x, y) and not lowered(x, y)),
                 constant((255, 255, 255, highlight)))
    canvas.paint(coverage(width, height, lambda x, y: face(x, y) and not inner(x, y)),
                 constant(stroke))
    return canvas


def button_sprites(tier, palette='standard'):
    height, radius, lip, offset, blur_radius = BUTTON_GEOMETRY[tier]
    width = 2 * radius + 4
    sprites = {state + '.png': partial(button_surface, width, height, radius, lip, state, palette)
               for state in ('Normal', 'Highlighted', 'Pressed', 'Disabled')}
    if palette == 'standard':
        # The Main Menu buttons have no Shadow child, so the Primary set has no shadow sprite.
        sprites['Shadow.png'] = partial(shadow, width, height, radius, offset, blur_radius,
                                        3 * blur_radius // 2, (0, 0, 0, .4))
    return sprites


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument('--tier', choices=TIERS, default='compact')
    parser.add_argument('--buttons', action='store_true', help='generate the shared gameplay button artwork')
    parser.add_argument('--palette', choices=BUTTON_PALETTES, default='standard',
                        help='button colours; primary (Main Menu Play) needs --buttons --tier regular')
    parser.add_argument('--out', type=Path)
    args = parser.parse_args()
    if args.palette != 'standard' and not (args.buttons and args.tier == 'regular'):
        parser.error('--palette primary is only defined for --buttons --tier regular')
    root = Path(__file__).resolve().parents[2] / 'Assets/Art/Hud'
    sprites = TIERS[args.tier]
    if args.buttons:
        root = root / 'Buttons'
        sprites = button_sprites(args.tier, args.palette)
    folder = args.tier.title() if args.palette == 'standard' else args.palette.title()
    target = args.out or root / folder
    target.mkdir(parents=True, exist_ok=True)
    for name, draw in sprites.items():
        data = draw().png()
        (target / name).write_bytes(data)
        print(f'{target / name}: {len(data)} bytes')


if __name__ == '__main__':
    main()
