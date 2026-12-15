"""Original Galaxplode sound previews. Offline generation, Python standard library."""
import argparse
import json
import math
from pathlib import Path
import random
import struct
import wave

RATE = 48000
BASE_SEED = 184100
D5 = 587.3295358348151

# Each entry is (frequency ratio, relative level, decay multiplier).
VOICINGS = {
    "glass": [(1, .74, 1), (2.003, .19, 1.6), (2.985, .10, 2.2),
              (4.16, .044, 3.5), (5.41, .022, 4.2), (7.02, .010, 5.8)],
    "round": [(1, .86, 1), (2.0, .20, 1.7), (3.0, .05, 2.8)],
    "air": [(1, .66, 1), (1.997, .16, 1.6), (3.015, .061, 2.5),
            (4.16, .028, 4.0), (6.03, .015, 5.2)],
}


def tone(offset, length, start, level, *, end=None, attack=.008, release=.034, decay=2.3, voice="glass"):
    return dict(offset=offset, length=length, start=start, end=end if end else start,
                level=level, attack=attack, release=release, decay=decay, voice=voice)


def noise(offset, length, level, *, lo=650, hi=4050, attack=.012, release=.036, decay=3.0):
    return dict(offset=offset, length=length, level=level, lo=lo, hi=hi,
                attack=attack, release=release, decay=decay)


def cue(seconds, peak, layers, breath=(), seed=0):
    return dict(seconds=seconds, peak=peak, layers=list(layers), breath=list(breath), seed=BASE_SEED + seed)


def match(semitones=0):
    f = D5 * 2 ** (semitones / 12)
    return cue(.229, .29, [
        tone(.0, .192, f, .79, attack=.006, release=.046, decay=3.0),
        tone(.034, .186, f * 1.5, .42, attack=.012, release=.044, decay=2.7),
        tone(.059, .136, f * 2, .105, attack=.015, decay=3.3, voice="air"),
    ], [noise(.001, .099, .069, lo=1300, hi=5100, attack=.006)], seed=10)


def recipes():
    cues = {
        "select": cue(.107, .137, [
            tone(0, .095, 786, .92, end=798, attack=.007, release=.032, decay=4.1),
            tone(.014, .068, 1174, .25, attack=.010, decay=3.6, voice="round"),
        ], [noise(0, .052, .050, lo=1200, hi=4300, attack=.006, release=.022)], seed=1),
        "swap": cue(.167, .185, [
            tone(0, .143, 508, .80, end=617, attack=.013, release=.041, decay=2.0, voice="air"),
            tone(.039, .111, 880, .29, end=933, attack=.017, release=.035, voice="round"),
        ], [noise(.002, .139, .17, lo=490, hi=3200, attack=.016)], seed=2),
        "rollback": cue(.181, .193, [
            tone(0, .165, 588, .78, end=441, attack=.011, release=.049, decay=2.1, voice="round"),
            tone(.037, .123, 415, .32, end=391, attack=.019, release=.042, decay=2.7, voice="air"),
        ], [noise(.004, .120, .068, lo=430, hi=2370)], seed=3),
        "clear": match(),
    }
    for i, semitones in enumerate((2, 4, 5, 7), start=1):
        name = f"cascade-{i}"
        cues[name] = match(semitones)
        cues[name]["pitch_offset_semitones"] = semitones

    cues.update({
        "create": cue(.317, .274, [
            tone(.0, .183, 587.33, .48, attack=.008),
            tone(.057, .186, 739.99, .56, attack=.009, release=.052),
            tone(.112, .193, 1174.66, .45, attack=.012, release=.065, decay=2.0),
        ], [noise(0, .185, .065, lo=1560, hi=5280)], seed=11),
        "beam": cue(.245, .337, [
            tone(0, .204, 480, .72, end=775, attack=.011, release=.044, decay=1.6, voice="air"),
            tone(.030, .157, 982, .36, end=1175, attack=.014, release=.047, voice="glass"),
            tone(.105, .129, 1480, .145, end=1654, attack=.016, release=.042, voice="air"),
        ], [noise(.009, .168, .203, lo=920, hi=4900, decay=1.8)], seed=12),
        "wisp": cue(.332, .270, [
            tone(0, .238, 661, .66, end=1011, attack=.015, release=.053, voice="air"),
            tone(.060, .208, 990, .29, end=1320, attack=.020, release=.054, voice="air"),
            tone(.174, .147, 1175, .26, end=1011, attack=.015, release=.049, voice="glass"),
        ], [noise(0, .272, .151, lo=770, hi=3900, attack=.021, release=.064, decay=1.9)], seed=13),
        "nova": cue(.322, .372, [
            tone(.0, .235, 355, .87, end=293.67, attack=.009, release=.058, decay=3.1, voice="round"),
            tone(.010, .205, 595, .32, end=518, attack=.012, release=.067, voice="glass"),
            tone(.059, .251, 880, .25, end=835, attack=.011, release=.080, decay=2.8, voice="air"),
        ], [noise(0, .228, .40, lo=380, hi=3400, attack=.008, release=.061, decay=3.0)], seed=14),
        "spectrum": cue(.408, .338, [
            tone(0, .229, 587.33, .58, attack=.015, release=.071),
            tone(.033, .244, 739.99, .39, attack=.021, release=.064, voice="air"),
            tone(.068, .269, 880, .35, attack=.019, release=.093, decay=1.9),
            tone(.111, .278, 1174.66, .30, attack=.018, release=.096, decay=2.9),
        ], [noise(.011, .235, .107, lo=1160, hi=5240, release=.072, decay=2.2)], seed=15),
        "victory": cue(.650, .358, [
            tone(0, .259, 587.33, .65, attack=.010, release=.053, decay=1.9),
            tone(.091, .269, 739.99, .61, attack=.010, release=.065, decay=2.4),
            tone(.184, .322, 880, .66, attack=.013, release=.103, decay=1.9),
            tone(.298, .330, 1174.66, .60, attack=.016, release=.098, decay=2.8),
            tone(.298, .321, 587.33, .24, attack=.020, release=.091, decay=2.7, voice="round"),
        ], seed=16),
        "defeat": cue(.479, .237, [
            tone(0, .238, 739.99, .51, attack=.017, release=.065, decay=2.5, voice="air"),
            tone(.083, .267, 659.25, .53, attack=.019, release=.079, decay=2.2, voice="round"),
            tone(.175, .287, 587.33, .61, attack=.022, release=.082, decay=2.1, voice="round"),
        ], seed=17),
        "ui-soft": cue(.085, .095, [
            tone(0, .075, 680, 1.0, end=711, attack=.006, release=.027, decay=4.3, voice="round"),
        ], [noise(.004, .039, .070, lo=850, hi=2700, attack=.008, release=.018)], seed=18),
        "clear-alt": cue(.237, .28, [
            tone(0, .196, 493.88, .87, attack=.009, release=.047, voice="round"),
            tone(.042, .174, 739.99, .48, attack=.014, release=.041, decay=2.8),
            tone(.073, .145, 987.77, .11, attack=.018, release=.040, voice="air"),
        ], [noise(.007, .105, .07, lo=990, hi=3850)], seed=19),
        "nova-alt": cue(.331, .36, [
            tone(0, .213, 311.13, .89, end=282, attack=.008, release=.052, voice="round"),
            tone(.023, .199, 588, .40, end=557, attack=.015, release=.070, voice="glass"),
            tone(.062, .251, 1175, .12, end=950, attack=.017, release=.075, voice="air"),
        ], [noise(0, .254, .55, lo=520, hi=3850, attack=.015, release=.060)], seed=20),
    })
    return cues


def samples(seconds):
    return round(seconds * RATE)


def ramp(x):
    if x >= 1.0:
        return 1.0
    return 0.5 - 0.5 * math.cos(math.pi * max(0.0, x))


def envelope(i, n, attack, release, decay):
    return ramp(i / attack) * ramp((n - 1 - i) / release) * math.exp(-decay * i / (n - 1))


def add_tone(out, layer):
    n, offset = samples(layer["length"]), samples(layer["offset"])
    attack, release, decay = samples(layer["attack"]), samples(layer["release"]), layer["decay"]
    duration = n / RATE
    start, end, gain = layer["start"], layer["end"], layer["level"]
    sweep = (end - start) / (2 * duration)
    partials = VOICINGS[layer["voice"]]
    assert offset + n <= len(out)
    assert max(start, end) * max(row[0] for row in partials) < RATE / 2
    for i in range(n):
        t = i / RATE
        phase = math.tau * t * (start + sweep * t)
        body = 0.0
        for ratio, level, damping in partials:
            body += math.sin(phase * ratio) * level * math.exp(-(damping - 1) * decay * t / duration)
        out[offset + i] += body * gain * envelope(i, n, attack, release, decay)


def add_noise(out, layer, rng):
    n, offset = samples(layer["length"]), samples(layer["offset"])
    attack, release = samples(layer["attack"]), samples(layer["release"])
    hi, lo = (1 - math.exp(-math.tau * layer[k] / RATE) for k in ("hi", "lo"))
    lowpass, lower, band = 0.0, 0.0, 0.0
    assert offset + n <= len(out)
    for i in range(n):
        lowpass += hi * (rng.uniform(-1, 1) - lowpass)
        lower += lo * (lowpass - lower)
        band += hi * (lowpass - lower - band)
        out[offset + i] += band * layer["level"] * envelope(i, n, attack, release, layer["decay"])


def render_cue(spec):
    out = [0.0] * samples(spec["seconds"])
    for layer in spec["layers"]:
        add_tone(out, layer)
    rng = random.Random(spec["seed"])
    for layer in spec["breath"]:
        add_noise(out, layer, rng)
    # A short boundary fade keeps even the brighter pitch variants gentle at sample onset.
    fade = samples(.004)
    out = [v * ramp(i / fade) * ramp((len(out) - 1 - i) / fade) for i, v in enumerate(out)]
    # Remove DC with a smooth zero-ended correction, retaining exact silence at both boundaries.
    shape = [math.sin(math.pi * i / (len(out) - 1)) ** 2 for i in range(len(out))]
    dc = math.fsum(out) / math.fsum(shape)
    out = [v - dc * s for v, s in zip(out, shape)]
    # Apply the art-directed peak hierarchy. Variants keep the clear cue's target level.
    gain = spec["peak"] / max(abs(v) for v in out)
    return [round(v * gain * 32767) for v in out]


def sequences():
    # Timings are seconds. Illustrative offsets use the scene's 0.20 s swap,
    # 0.10 s clear, 0.15 s fall/refill, 0.12 s special and 0.25 s Wisp flight.
    # Default mixes use unity gain and no limiter or normalization.
    repeated = []
    for i in range(10):
        t = .14 + i * 1.08
        repeated.extend([(t, "select"), (t + .26, "swap"), (t + .46, "clear")])
        if i in (2, 6, 8):
            repeated.append((t + .86, "cascade-1"))
    return {
        "01-selection-swap-match": (1.25, [(.14, "select"), (.42, "swap"), (.62, "clear")]),
        "02-invalid-rollback": (1.18, [(.14, "select"), (.40, "swap"), (.60, "rollback")]),
        "03-capped-cascades": (3.48, [(.12, "select"), (.36, "swap"), (.56, "clear"),
            (.96, "cascade-1"), (1.36, "cascade-2"), (1.76, "cascade-3"),
            (2.16, "cascade-4"), (2.56, "cascade-4")]),
        "04-create-and-activate": (2.74, [(.10, "select"), (.36, "swap"), (.56, "clear"),
            (.68, "create"), (1.56, "select"), (1.79, "swap"), (1.99, "beam")]),
        "05-dense-special-chain": (2.58, [(.12, "select"), (.29, "swap"), (.49, "beam"),
            (.61, "nova"), (.73, "wisp"), (1.22, "spectrum"),
            (1.74, "cascade-1"), (2.14, "cascade-2")]),
        "06-victory": (1.90, [(.11, "select"), (.31, "swap"), (.51, "clear"), (1.01, "victory")]),
        "07-defeat": (1.78, [(.11, "select"), (.31, "swap"), (.51, "clear"), (1.01, "defeat")]),
        "08-repeated-matches": (11.36, repeated),
    }


def render_sequence(seconds, events, bank):
    out = [0] * samples(seconds)
    for at, name in events:
        start = samples(at)
        assert start + len(bank[name]) <= len(out)
        for i, value in enumerate(bank[name]):
            out[start + i] += value
    assert max(map(abs, out)) < 32767, "Sequence would clip"
    return out


def write_wave(path, pcm):
    data = struct.pack("<" + str(len(pcm)) + "h", *pcm)
    with wave.open(str(path), "wb") as stream:
        stream.setparams((1, 2, RATE, len(pcm), "NONE", "not compressed"))
        stream.writeframes(data)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    output = parser.parse_args().output
    output.mkdir(parents=True, exist_ok=False)
    for name in ("sounds", "sequences"):
        (output / name).mkdir()
    palette, timelines = recipes(), sequences()
    bank = {name: render_cue(spec) for name, spec in palette.items()}
    for name, pcm in bank.items():
        write_wave(output / "sounds" / (name + ".wav"), pcm)
    for name, (length, events) in timelines.items():
        write_wave(output / "sequences" / (name + ".wav"), render_sequence(length, events, bank))
    parameters = {
        "format": {"sample_rate": RATE, "channels": 1, "bits_per_sample": 16},
        "base_seed": BASE_SEED, "voicings": VOICINGS, "cues": palette,
        "timelines": {name: {"seconds": length, "events": events} for name, (length, events) in timelines.items()},
    }
    (output / "parameters.json").write_text(json.dumps(parameters, indent=2) + "\n", encoding="utf-8")
    print(f"Generated {len(bank)} individual cues and {len(timelines)} offline mixes at {output}")


if __name__ == "__main__":
    main()
