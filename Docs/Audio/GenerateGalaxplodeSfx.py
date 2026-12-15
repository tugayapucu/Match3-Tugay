"""Reproduce the selected Galaxplode sound effects in a fresh offline directory."""
import argparse
import hashlib
import io
import math
from pathlib import Path
import random
import struct
import wave

import GenerateRevisionA as revision_a

RATE = 48000
BASE_SEED = 184200
SPECTRA = {
    # Frequency ratios and amplitudes for band-limited additive bodies.
    "pure": [(1, 1)],
    "glass": [(1, .82), (2.005, .20), (3.07, .13), (4.27, .045), (6.1, .021)],
    "warm": [(1, .92), (2, .18), (3, .081)],
    "metal": [(1, .82), (1.42, .39), (2.16, .28), (2.79, .13), (4.09, .061)],
    "spark": [(1, .71), (1.507, .31), (2.08, .14), (2.87, .095)],
}
ROOT = Path(__file__).resolve().parent


def midi(number):
    return 440 * 2 ** ((number - 69) / 12)


def tone(at, length, hz, gain, *, end=None, spectrum="glass", a=.01, r=.05,
         decay=2, vibrato=0, flutter=0, depth=0, fm=0, ratio=1.4):
    return dict(kind="tone", at=at, length=length, start_hz=hz, end_hz=hz if end is None else end,
                gain=gain, spectrum=spectrum, attack=a, release=r, decay=decay,
                vibrato=vibrato, flutter=flutter, depth=depth, fm_index=fm, fm_ratio=ratio)


def grain(at, length, hz, gain, *, end=None, q=1.1, a=.008, r=.048,
          decay=2.4, flutter=0, depth=0):
    return dict(kind="noise", at=at, length=length, start_hz=hz, end_hz=hz if end is None else end,
                gain=gain, q=q, attack=a, release=r, decay=decay, flutter=flutter, depth=depth)


def part(note, at, length, gain, **kw):
    return tone(at, length, midi(note), gain, **kw)


def cue(length, peak, seed, layers):
    return dict(seconds=length, target_peak=peak, seed=BASE_SEED + seed, layers=layers)


def recipes():
    # Beam A uses decaying FM sidebands, an initially sharp jet and a downward
    # air sweep. Beam B is a two-stage rail discharge with crossing resonances.
    beam_a = cue(.456, .412, 1, [
        grain(0, .048, 4200, .88, end=2350, q=.71, a=.003, r=.016, decay=3.6),
        tone(0, .139, 1310, .72, end=689, a=.0035, r=.038, decay=3.5,
             spectrum="pure", fm=2.1, ratio=1.72),
        tone(.02, .394, 853, .55, end=332, a=.014, r=.071, decay=2.55,
             spectrum="glass", fm=1.0, ratio=1.49),
        grain(.026, .411, 3070, .51, end=750, q=1.65, a=.023, r=.10, decay=2.0),
        tone(.086, .30, 1390, .22, end=603, spectrum="metal", a=.015, r=.071, decay=3.5),
    ])
    beam_b = cue(.384, .40, 2, [
        grain(0, .055, 2960, .89, end=3900, q=.85, a=.003, r=.019, decay=2.6),
        tone(0, .099, 483, .66, end=1260, a=.004, r=.031, decay=2.75,
             spectrum="metal", fm=1.28, ratio=1.9),
        grain(.047, .319, 2580, .57, end=745, q=2.6, a=.010, r=.080, decay=2.55),
        grain(.061, .298, 838, .54, end=2060, q=2.8, a=.009, r=.070, decay=2.9),
        tone(.057, .287, 987, .45, end=505, a=.007, r=.08, decay=3.6, spectrum="warm"),
    ])

    # Two flutter rates beat against each other in a single arc, with a soft
    # midrange arrival gesture. The split alternative has a brighter flight
    # whistle and a distinct, compact impact timed to a real target if used.
    wisp_a = cue(.568, .356, 3, [
        grain(0, .47, 1710, .55, end=3490, q=1.35, a=.014, r=.104, decay=1.92, flutter=19, depth=.49),
        tone(0, .48, 555, .54, end=1155, a=.012, r=.082, decay=1.23, flutter=18, depth=.66,
             vibrato=19, spectrum="pure"),
        tone(.041, .429, 1480, .30, end=663, a=.028, r=.087, decay=2.0, flutter=23, depth=.66,
             vibrato=16, spectrum="warm"),
        tone(.146, .285, 989, .19, end=1390, a=.020, r=.065, decay=2.7, flutter=15, depth=.53,
             spectrum="spark"),
        grain(.373, .14, 1490, .50, end=900, a=.006, r=.056, decay=3),
        tone(.373, .169, 784, .73, end=740, a=.006, r=.056, decay=3.4, spectrum="glass"),
        tone(.401, .152, 1174, .27, a=.010, r=.062, decay=3.1, spectrum="spark"),
    ])
    wisp_launch = cue(.414, .265, 4, [
        grain(0, .401, 980, .66, end=3440, q=1.84, a=.014, r=.090, decay=1.19, flutter=16, depth=.5),
        tone(.006, .39, 620, .55, end=1615, a=.012, r=.072, decay=.96, vibrato=32,
             flutter=12.8, depth=.73, spectrum="pure", fm=.19, ratio=2.31),
        tone(.06, .337, 777, .30, end=1200, a=.017, r=.084, decay=1.92,
             flutter=19, depth=.59, spectrum="pure"),
    ])
    wisp_landing = cue(.186, .324, 5, [
        grain(0, .104, 2470, .66, end=1210, q=.9, a=.004, r=.036, decay=3.2),
        tone(0, .153, 917, .79, end=706, a=.006, r=.045, decay=3.8, spectrum="metal"),
        tone(.025, .147, 1396, .49, end=1175, a=.009, r=.055, decay=3.2, spectrum="spark"),
    ])

    # A mid-forward pressure packet followed by a receding, widening wave.
    # A secondary, much weaker low layer adds headphone body.
    nova_a = cue(.692, .455, 6, [
        grain(0, .25, 1180, 1.52, end=655, q=.66, a=.004, r=.061, decay=4.0),
        grain(.002, .171, 2850, .83, end=1370, q=.8, a=.004, r=.049, decay=4.1),
        tone(0, .206, 672, .99, end=462, a=.005, r=.052, decay=3.3, spectrum="warm"),
        tone(.009, .255, 922, .72, end=602, a=.005, r=.071, decay=3, spectrum="metal"),
        tone(.022, .214, 252, .41, end=168, a=.008, r=.087, decay=3.5, spectrum="pure"),
        grain(.046, .616, 1770, .86, end=579, q=.89, a=.036, r=.18, decay=3.2),
        grain(.115, .534, 1070, .80, end=547, q=1.2, a=.032, r=.15, decay=3.8),
        tone(.076, .42, 512, .52, end=412, a=.021, r=.124, decay=2.6, spectrum="warm"),
        tone(.191, .423, 787, .25, end=521, a=.037, r=.132, decay=3.5, spectrum="glass"),
    ])
    # B is drier. A front-loaded cluster of filtered fragments and short
    # inharmonic ringing bodies replaces the long rolling first wave.
    nova_b = cue(.573, .431, 7, [
        grain(0, .203, 1670, 1.18, end=814, q=.63, a=.003, r=.045, decay=3.8),
        tone(0, .155, 734, .94, end=556, a=.004, r=.042, decay=4.1, spectrum="metal"),
        tone(.01, .232, 498, .68, end=418, a=.004, r=.069, decay=3.9, spectrum="warm"),
        tone(0, .169, 235, .16, end=161, a=.009, r=.062, decay=4.0, spectrum="pure"),
        grain(.02, .093, 2300, .59, end=1470, q=1.33, a=.004, r=.043, decay=2.9),
        grain(.042, .114, 3030, .49, end=1900, q=1.17, a=.005, r=.051, decay=2.5),
        grain(.083, .155, 1790, .43, end=1120, q=1.50, a=.008, r=.073, decay=3.0),
        grain(.137, .263, 957, .45, end=607, q=.84, a=.035, r=.079, decay=3),
        tone(.084, .417, 944, .32, end=754, a=.016, r=.13, decay=4.4, spectrum="metal"),
        tone(.143, .396, 1174, .18, end=1060, a=.018, r=.098, decay=3.8, spectrum="spark"),
    ])

    # Spectrum A blooms from a suspended charge into a D-add9 resolution.
    # B uses timed lattice strikes and a short final chord in place of the wash.
    spectrum_a = cue(1.046, .443, 8, [
        grain(0, .133, 2910, .84, end=4100, q=.86, a=.006, r=.034, decay=1.9),
        tone(0, .283, 473, .65, end=738, a=.008, r=.06, decay=2.7, spectrum="metal", fm=.53),
        part(62, .037, .465, .60, a=.046, r=.113, decay=1.8, spectrum="warm"),
        part(69, .072, .405, .59, a=.032, r=.099, decay=2.0),
        part(76, .133, .453, .47, a=.026, r=.111, decay=2.2, spectrum="spark"),
        part(78, .227, .417, .52, a=.027, r=.104, decay=2.2, spectrum="spark"),
        part(81, .305, .485, .36, a=.041, r=.115, decay=2.4, spectrum="spark"),
        grain(.18, .666, 3480, .47, end=6040, q=1.15, a=.073, r=.16, decay=2.7, flutter=8, depth=.47),
        part(62, .417, .587, .48, a=.031, r=.173, decay=2.3, spectrum="warm"),
        part(74, .434, .583, .55, a=.030, r=.165, decay=2.3),
        part(78, .447, .554, .40, a=.027, r=.147, decay=2.6),
        part(83, .498, .455, .32, a=.032, r=.146, decay=2.7, spectrum="spark"),
        part(88, .548, .452, .21, a=.040, r=.124, decay=3.2, spectrum="spark"),
    ])
    spectrum_b = cue(.963, .436, 9, [
        grain(0, .141, 2660, .80, end=5710, q=.87, a=.006, r=.037, decay=1.93),
        tone(0, .187, 378, .76, end=782, a=.006, r=.054, decay=2.9, spectrum="metal", fm=.67),
        *[part(note, at, .248, gain, a=.007, r=.078, decay=2.9,
               spectrum="glass", fm=.40, ratio=1.97)
          for note, at, gain in [(66,.028,.78),(69,.09,.67),(74,.153,.63),(76,.218,.56),
                                 (78,.282,.57),(81,.35,.53),(86,.429,.52),(90,.49,.38)]],
        part(62, .465, .466, .61, a=.021, r=.151, decay=2.65, spectrum="warm"),
        part(69, .482, .451, .43, a=.024, r=.127),
        part(74, .511, .409, .38, a=.021, r=.134),
        grain(.316, .60, 4810, .27, end=3190, q=1.29, a=.09, r=.144, decay=2.8,
              flutter=17, depth=.29),
    ])

    creation = cue(.414, .32, 10, [
        part(74, 0, .181, .77, a=.009, r=.044, decay=3.3),
        part(78, .063, .201, .70, a=.009, r=.061, decay=2.85),
        part(86, .128, .237, .58, a=.014, r=.083, decay=2.7),
        part(93, .178, .203, .20, a=.020, r=.091, spectrum="spark"),
        grain(.066, .31, 3510, .17, end=5900, q=1.5, a=.022, r=.091, decay=2.6),
    ])

    # Preserve the opening D–F#–A–D victory contour and F#–E–D defeat contour.
    # Add a short response and a real ending to each phrase.
    victory = cue(2.158, .365, 11, [
        *[part(note, at, length, gain, a=.011, r=min(length*.46, .20), decay=2.3,
               spectrum="glass" if at < .59 else "spark")
          for note,at,length,gain in [(74,0,.25,.72),(78,.10,.25,.68),(81,.22,.30,.66),(86,.36,.42,.67),
          (83,.63,.31,.61),(88,.81,.44,.64),(90,1.02,.38,.44),(88,1.22,.36,.50),(86,1.43,.655,.67)]],
        part(62, .32, .376, .28, a=.04, r=.14, spectrum="warm"),
        part(69, .76, .537, .38, a=.05, r=.18, spectrum="warm"),
        part(61, 1.21, .344, .36, a=.055, r=.146, spectrum="warm"),
        part(62, 1.42, .695, .52, a=.052, r=.26, decay=2.55, spectrum="warm"),
        part(69, 1.45, .654, .35, a=.053, r=.23, decay=2.9),
        part(78, 1.475, .619, .35, a=.049, r=.21, decay=3.0),
        grain(1.47, .621, 4220, .14, end=2600, q=.96, a=.079, r=.24, decay=3.3),
    ])
    defeat = cue(1.594, .261, 12, [
        part(78, 0, .301, .64, a=.014, r=.09, decay=2.4, spectrum="glass"),
        part(76, .13, .359, .63, a=.018, r=.104, decay=2.4, spectrum="warm"),
        part(74, .286, .371, .68, a=.025, r=.118, decay=2.5, spectrum="warm"),
        part(69, .56, .391, .53, a=.031, r=.126, decay=2.0, spectrum="warm"),
        part(73, .775, .396, .52, a=.032, r=.144, decay=2.17, spectrum="glass"),
        part(74, .976, .573, .64, a=.037, r=.219, decay=2.85, spectrum="warm"),
        part(62, .984, .583, .41, a=.063, r=.21, decay=2.62, spectrum="warm"),
        part(69, 1.025, .515, .24, a=.045, r=.21, decay=2.84, spectrum="glass"),
        grain(.995, .537, 2150, .094, end=1260, q=1.04, a=.075, r=.212, decay=2.6),
    ])
    return {"beam-a": beam_a, "beam-b": beam_b, "wisp-a": wisp_a,
            "wisp-b-launch": wisp_launch, "wisp-b-landing": wisp_landing,
            "nova-a": nova_a, "nova-b": nova_b, "spectrum-a": spectrum_a, "spectrum-b": spectrum_b,
            "create": creation, "victory": victory, "defeat": defeat}


def ramp(x):
    return .5 - .5 * math.cos(math.pi * max(0, min(x, 1)))


def frames(seconds):
    return round(RATE * seconds)


def env(i, n, layer):
    return (math.exp(-layer["decay"] * i / (n - 1)) *
            ramp(i / frames(layer["attack"])) * ramp((n - 1 - i) / frames(layer["release"])))


def flutter(t, layer):
    return 1 - layer["depth"] * (.5 - .5 * math.cos(math.tau * layer["flutter"] * t))


def add_tone(out, n, start, layer):
    f0 = layer["start_hz"]
    du = math.log(layer["end_hz"] / f0) / (n / RATE)
    partials = SPECTRA[layer["spectrum"]]
    for i in range(n):
        t = i / RATE
        base = math.tau * f0 * (math.expm1(du * t) / du if du else t)
        base += layer["vibrato"] / 11.7 * (.2 + .8 * ramp(t / .052)) * math.sin(math.tau * 11.7 * t)
        modulation = layer["fm_index"] * math.exp(-5.5 * i / n) * math.sin(base * layer["fm_ratio"])
        wave_value = sum(level * math.sin(base * harmonic + modulation)
                         * math.exp(-.29 * (harmonic - 1) * i / n)
                         for harmonic, level in partials)
        out[i + start] += layer["gain"] * env(i, n, layer) * flutter(t, layer) * wave_value


def coefficients(kind, freq, q):
    w = math.tau * freq / RATE
    co, si = math.cos(w), math.sin(w)
    a0 = 1 + si / (2 * q)
    a1, a2 = -2 * co / a0, (1 - si / (2 * q)) / a0
    if kind == "bp":
        b = si / (2 * q * a0)
        return b, 0.0, -b, a1, a2
    if kind == "hp":
        b = (1 + co) / (2 * a0)
        return b, -2*b, b, a1, a2
    b = (1 - co) / (2 * a0)
    return b, 2*b, b, a1, a2


def add_grain(out, n, start, layer, rng):
    # Swept resonant colored noise. Update coefficients every 16 samples.
    ratio = layer["end_hz"] / layer["start_hz"]
    x1 = x2 = y1 = y2 = 0.0
    for i in range(n):
        if i % 16 == 0:
            b0, b1, b2, a1, a2 = coefficients("bp", layer["start_hz"] * ratio ** (i / n), layer["q"])
        x0 = rng.uniform(-1, 1)
        y0 = b0*x0 + b1*x1 + b2*x2 - a1*y1 - a2*y2
        x2, x1, y2, y1 = x1, x0, y1, y0
        out[i + start] += layer["gain"] * env(i, n, layer) * flutter(i / RATE, layer) * y0


def boundary(out, seconds):
    fade = frames(seconds)
    for i in range(fade):
        gain = ramp(i / fade)
        out[i] *= gain
        out[len(out) - 1 - i] *= gain
    # Remove DC with a zero-ended weighted correction, then quantize.
    weights = [math.sin(math.pi * i / (len(out) - 1))**2 for i in range(len(out))]
    correction = math.fsum(out) / math.fsum(weights)
    return [v - correction * w for v, w in zip(out, weights)]


def render(spec):
    out = [0.] * frames(spec["seconds"])
    rng = random.Random(spec["seed"])
    for layer in spec["layers"]:
        count, start = frames(layer["length"]), frames(layer["at"])
        assert 0 <= start and start + count <= len(out)
        if layer["kind"] == "tone":
            add_tone(out, count, start, layer)
        else:
            add_grain(out, count, start, layer, rng)
    out = boundary(out, .004)
    gain = spec["target_peak"] * 32767 / max(map(abs, out))
    return [round(v * gain) for v in out]


CARRIED = {
    "select", "swap", "rollback", "clear", "cascade-1", "cascade-2",
    "cascade-3", "cascade-4", "ui-soft",
}
REVISED = {"create", "beam-a", "wisp-a", "nova-a", "spectrum-a", "victory", "defeat"}


def encode(pcm):
    output = io.BytesIO()
    with wave.open(output, "wb") as stream:
        stream.setparams((1, 2, RATE, len(pcm), "NONE", "not compressed"))
        stream.writeframes(struct.pack("<" + str(len(pcm)) + "h", *pcm))
    return output.getvalue()


def export_selected(output):
    # The destination is a new offline folder. Verify the reviewed bytes
    # before creating it. This tool never writes files under Assets.
    output = output.resolve()
    if "assets" in {part.lower() for part in output.parts}:
        raise ValueError("Use a fresh output folder outside Assets.")
    if output.exists():
        raise FileExistsError(output)

    accepted = {}
    for line in (ROOT / "selected.sha256").read_text(encoding="utf-8").splitlines():
        digest, name = line.split("  ", 1)
        accepted[name] = digest
    if set(accepted) != {name + ".wav" for name in CARRIED | REVISED}:
        raise ValueError("The approved WAV list does not match the selected recipes.")

    a = revision_a.recipes()
    b = recipes()
    verified = {}
    for name in accepted:
        key = Path(name).stem
        pcm = revision_a.render_cue(a[key]) if key in CARRIED else render(b[key])
        wav = encode(pcm)
        if hashlib.sha256(wav).hexdigest() != accepted[name]:
            raise ValueError(f"Rendered bytes differ from the accepted WAV for {name}.")
        verified[name] = wav

    output.mkdir(parents=True, exist_ok=False)
    for name, wav in verified.items():
        with (output / name).open("xb") as stream:
            stream.write(wav)
    print(f"Reproduced {len(verified)} accepted WAVs in {output}.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    export_selected(parser.parse_args().output)
