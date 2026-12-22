"""Galaxplode Step 18.6.4a background-music audition renderer.

Offline, deterministic and standard-library only, like Docs/Audio/GenerateGalaxplodeSfx.py.
Every sound is synthesized here: wavetable voices, synthesized drums and noise from seeded
random.Random generators. No recordings, samples or third-party material are used. All
melodies, chord voicings and rhythms below were written for this project.

Usage (from the project root, into a fresh directory):
    python -B <this file> --output <dir>

Each demo is rendered as separate stems (lead, keys, pad, bass, drums, sparkle). Each stem gets
its own reverb/delay sends and is set to a documented integrated-loudness target, so the mix
balance is a written parameter, not a guess. The summed mix is DC-blocked, given a short fade at
the very end, normalised to TARGET_LUFS with a built-in ITU-R BS.1770-4 meter, and written as
48 kHz 16-bit stereo PCM WAV with metrics in <dir>/metrics.json.
"""
import argparse
import hashlib
import json
import math
import random
import sys
import wave
from array import array
from multiprocessing import Pool
from pathlib import Path

RATE = 48000
TABLE_SIZE = 4096
TARGET_LUFS = -18.0

# Band-limited single-cycle wavetables: (harmonic, amplitude).
TABLE_SPECS = {
    "soft": [(1, 1.0), (2, .20), (3, .10), (4, .04)],             # flute-like lead
    "round": [(1, 1.0), (2, .10), (3, .24), (5, .07), (7, .025)],  # soft square-ish lead
    "warm": [(n, 1.0 / n ** 1.35) for n in range(1, 11)],         # rolled-off saw for pads
    "keys": [(1, 1.0), (2, .38), (3, .12), (4, .05)],             # soft electric-piano-like
    "bass": [(1, 1.0), (2, .50), (3, .22), (4, .07)],             # harmonics keep it audible on phones
}


def zeros(n):
    return array("d", bytes(8 * n))


def build_table(partials):
    t = [0.0] * TABLE_SIZE
    for k, amp in partials:
        w = 2 * math.pi * k / TABLE_SIZE
        for i in range(TABLE_SIZE):
            t[i] += amp * math.sin(w * i)
    peak = max(abs(x) for x in t)
    t = [x / peak for x in t]
    t.append(t[0])
    return t


TABLES = {name: build_table(spec) for name, spec in TABLE_SPECS.items()}


def midi_hz(n):
    return 440.0 * 2 ** ((n - 69) / 12)


# ---------------------------------------------------------------- voices

def synth(hz, dur, gain, table, a=.01, d=.3, s=.7, r=.2, pluck=0.0, detune=(0.0,),
          vib_rate=0.0, vib_cents=0.0, vib_delay=.2, cut=None, cut_end=None, cut_tau=.15,
          poles=1, phase=0.0):
    """One note: wavetable oscillator(s) -> optional 1/2-pole low-pass -> envelope."""
    n = int((dur + r) * RATE) + 1
    gate = int(dur * RATE)
    out = zeros(n)
    tab = TABLES[table]
    ts = TABLE_SIZE
    nd = len(detune)
    incs = [hz * 2 ** (c / 1200) * ts / RATE for c in detune]
    phs = [((phase + 0.381966 * k) % 1.0) * ts for k in range(nd)]
    norm = gain / math.sqrt(nd)

    def held(t):
        e = t / a if t < a else s + (1 - s) * math.exp(-(t - a) / d)
        return e * math.exp(-pluck * t) if pluck else e

    end_level = held(dur)
    vk = vib_cents * math.log(2) / 1200
    vw = 2 * math.pi * vib_rate
    y1 = y2 = 0.0
    c = 1.0
    if cut is not None:
        c = 1 - math.exp(-2 * math.pi * cut / RATE)
    inv = 1.0 / RATE
    for i in range(n):
        t = i * inv
        if i < gate:
            if t < a:
                e = t / a
            else:
                e = s + (1 - s) * math.exp(-(t - a) / d)
            if pluck:
                e *= math.exp(-pluck * t)
        else:
            x = (t - dur) / r
            e = end_level * (1 - x) * (1 - x) if x < 1 else 0.0
        if cut_end is not None and (i & 15) == 0:
            fc = cut_end + (cut - cut_end) * math.exp(-t / cut_tau)
            c = 1 - math.exp(-2 * math.pi * fc / RATE)
        m = 1.0
        if vk and t > vib_delay:
            m = 1 + vk * math.sin(vw * (t - vib_delay)) * min(1.0, (t - vib_delay) / .35)
        v = 0.0
        for k in range(nd):
            p = phs[k] + incs[k] * m
            if p >= ts:
                p -= ts
            phs[k] = p
            j = int(p)
            v += tab[j] + (tab[j + 1] - tab[j]) * (p - j)
        if cut is not None:
            y1 += c * (v - y1)
            if poles == 2:
                y2 += c * (y1 - y2)
                v = y2
            else:
                v = y1
        out[i] = v * e * norm
    return out


def bell(hz, gain, length=2.2):
    """Soft additive bell: near-harmonic partials, higher ones decay faster."""
    partials = ((1.0, 1.0, 1.7), (2.0, .30, 3.2), (3.01, .10, 5.5), (4.07, .04, 8.0))
    n = int(length * RATE)
    out = zeros(n)
    for ratio, amp, dec in partials:
        w = 2 * math.pi * hz * ratio / RATE
        for i in range(n):
            t = i / RATE
            out[i] += amp * math.exp(-dec * t) * math.sin(w * i)
    att = int(.004 * RATE)
    fade = int(.05 * RATE)
    for i in range(n):
        g = gain
        if i < att:
            g *= i / att
        if i >= n - fade:
            g *= (n - i) / fade
        out[i] *= g
    return out


def kick(gain, length=.30):
    n = int(length * RATE)
    out = zeros(n)
    ph = 0.0
    fade = int(.012 * RATE)
    for i in range(n):
        t = i / RATE
        f = 46 + 64 * math.exp(-t * 32)
        ph += 2 * math.pi * f / RATE
        env = math.exp(-t * 10) * min(1.0, t / .002)
        knock = .12 * math.sin(4 * ph) * math.exp(-t * 40)
        v = gain * env * (math.sin(ph) + .18 * math.sin(2 * ph) + knock)
        if i >= n - fade:
            v *= (n - i) / fade
        out[i] = v
    return out


def noise_hit(rng, gain, length, hp_hz, lp_hz, decay, attack=.001, bursts=()):
    """Seeded noise through a 2-stage high-pass and a 1-pole low-pass."""
    n = int(length * RATE)
    out = zeros(n)
    ahp = 1 / (1 + 2 * math.pi * hp_hz / RATE)
    clp = 1 - math.exp(-2 * math.pi * lp_hz / RATE)
    h1 = h2 = xp = h1p = lo = 0.0
    fade = int(.008 * RATE)
    for i in range(n):
        t = i / RATE
        x = rng.uniform(-1.0, 1.0)
        h1 = ahp * (h1 + x - xp)
        xp = x
        h2 = ahp * (h2 + h1 - h1p)
        h1p = h1
        lo += clp * (h2 - lo)
        if bursts:
            env = 0.0
            for off in bursts:
                if t >= off:
                    env = max(env, math.exp(-(t - off) * 160))
            last = bursts[-1]
            if t >= last:
                env = max(env, .8 * math.exp(-(t - last) * decay))
        else:
            env = math.exp(-t * decay)
        env *= min(1.0, t / attack) if attack else 1.0
        v = gain * env * lo
        if i >= n - fade:
            v *= (n - i) / fade
        out[i] = v
    return out


def wood(gain, length=.09):
    n = int(length * RATE)
    out = zeros(n)
    for i in range(n):
        t = i / RATE
        env = math.exp(-t * 65) * min(1.0, t / .0015)
        out[i] = gain * env * (math.sin(2 * math.pi * 700 * t) + .45 * math.sin(2 * math.pi * 1180 * t))
    return out


# ---------------------------------------------------------------- effects

def reverb(inp, rt60, predelay, damp_hz, hp_hz=180.0):
    """Mono in, stereo out: input high-pass, 4 series allpasses, 4-line Hadamard FDN."""
    n = len(inp)
    out_l = zeros(n)
    out_r = zeros(n)
    pre = int(predelay * RATE)
    ahp = 1 / (1 + 2 * math.pi * hp_hz / RATE)
    cd = 1 - math.exp(-2 * math.pi * damp_hz / RATE)
    ag = .55
    al = (245, 371, 479, 605)
    a1, a2, a3, a4 = (zeros(x) for x in al)
    l1, l2, l3, l4 = al
    j1 = j2 = j3 = j4 = 0
    dl = (2203, 2797, 3371, 4093)
    g0, g1, g2, g3 = (10 ** (-3 * x / (rt60 * RATE)) * .5 for x in dl)
    d0, d1, d2, d3 = (zeros(x) for x in dl)
    m0, m1, m2, m3 = dl
    k0 = k1 = k2 = k3 = 0
    f0 = f1 = f2 = f3 = 0.0
    hy = hx = 0.0
    for i in range(n):
        x = inp[i - pre] if i >= pre else 0.0
        hy = ahp * (hy + x - hx)
        hx = x
        x = hy
        b = a1[j1]; y = b - ag * x; a1[j1] = x + ag * y; x = y
        j1 += 1
        if j1 == l1: j1 = 0
        b = a2[j2]; y = b - ag * x; a2[j2] = x + ag * y; x = y
        j2 += 1
        if j2 == l2: j2 = 0
        b = a3[j3]; y = b - ag * x; a3[j3] = x + ag * y; x = y
        j3 += 1
        if j3 == l3: j3 = 0
        b = a4[j4]; y = b - ag * x; a4[j4] = x + ag * y; x = y
        j4 += 1
        if j4 == l4: j4 = 0
        o0 = d0[k0]; o1 = d1[k1]; o2 = d2[k2]; o3 = d3[k3]
        f0 += cd * (o0 - f0); f1 += cd * (o1 - f1); f2 += cd * (o2 - f2); f3 += cd * (o3 - f3)
        s01 = f0 + f1; m01 = f0 - f1; s23 = f2 + f3; m23 = f2 - f3
        d0[k0] = x + g0 * (s01 + s23)
        d1[k1] = -x + g1 * (m01 + m23)
        d2[k2] = x + g2 * (s01 - s23)
        d3[k3] = -x + g3 * (m01 - m23)
        out_l[i] = o0 + .7 * o2
        out_r[i] = o1 + .7 * o3
        k0 += 1
        if k0 == m0: k0 = 0
        k1 += 1
        if k1 == m1: k1 = 0
        k2 += 1
        if k2 == m2: k2 = 0
        k3 += 1
        if k3 == m3: k3 = 0
    return out_l, out_r


def pingpong(inp, delay_s, fb, lp_hz):
    n = len(inp)
    dn = int(delay_s * RATE)
    bl = zeros(dn)
    br = zeros(dn)
    out_l = zeros(n)
    out_r = zeros(n)
    c = 1 - math.exp(-2 * math.pi * lp_hz / RATE)
    fl = fr = 0.0
    j = 0
    for i in range(n):
        yl = bl[j]
        yr = br[j]
        fl += c * (yl - fl)
        fr += c * (yr - fr)
        bl[j] = inp[i] + fb * fr
        br[j] = fb * fl
        out_l[i] = fl
        out_r[i] = fr
        j += 1
        if j == dn:
            j = 0
    return out_l, out_r


# ---------------------------------------------------------------- measurement

def biquad(x, b0, b1, b2, a1, a2):
    y = zeros(len(x))
    x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):
        v = x[i]
        o = b0 * v + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2 = x1; x1 = v; y2 = y1; y1 = o
        y[i] = o
    return y


# ITU-R BS.1770-4 K-weighting coefficients for 48 kHz.
K_SHELF = (1.53512485958697, -2.69169618940638, 1.19839281085285, -1.69065929318241, .73248077421585)
K_RLB = (1.0, -2.0, 1.0, -1.99004745483398, .99007225036621)


def lufs(left, right):
    """Integrated loudness (BS.1770-4: 400 ms blocks, 75 % overlap, -70 / -10 LU gates)."""
    block = int(.4 * RATE)
    hop = int(.1 * RATE)
    sums = []
    for ch in (left, right):
        k = biquad(biquad(ch, *K_SHELF), *K_RLB)
        cs = zeros(len(k) + 1)
        acc = 0.0
        for i in range(len(k)):
            acc += k[i] * k[i]
            cs[i + 1] = acc
        sums.append(cs)
    z = []
    start = 0
    n = len(left)
    while start + block <= n:
        z.append(sum((cs[start + block] - cs[start]) / block for cs in sums))
        start += hop
    loud = [(-0.691 + 10 * math.log10(v)) if v > 0 else -999.0 for v in z]
    gated = [v for v, l in zip(z, loud) if l > -70]
    if not gated:
        return float("-inf")
    rel = -0.691 + 10 * math.log10(sum(gated) / len(gated)) - 10
    final = [v for v, l in zip(z, loud) if l > -70 and l > rel]
    return -0.691 + 10 * math.log10(sum(final) / len(final))


def db(v):
    return 20 * math.log10(v) if v > 0 else float("-inf")


def hf_share_db(left, right, corner=5000.0):
    """Energy above `corner` (2nd-order Butterworth high-pass) relative to total, in dB."""
    mono = array("d", ((a + b) * .5 for a, b in zip(left, right)))
    w0 = 2 * math.pi * corner / RATE
    alpha = math.sin(w0) / (2 * (1 / math.sqrt(2)))
    cw = math.cos(w0)
    a0 = 1 + alpha
    hp = biquad(mono, (1 + cw) / 2 / a0, -(1 + cw) / a0, (1 + cw) / 2 / a0, -2 * cw / a0, (1 - alpha) / a0)
    e_all = sum(v * v for v in mono)
    e_hf = sum(v * v for v in hp)
    return 10 * math.log10(e_hf / e_all)


# ---------------------------------------------------------------- arrangement helpers

class Song:
    def __init__(self, key, title, bpm, bars, tail_s, seed, fx, stem_targets, sends):
        self.key, self.title, self.bpm, self.bars = key, title, bpm, bars
        self.beat = 60.0 / bpm
        self.length_s = bars * 4 * self.beat + tail_s
        self.n = int(round(self.length_s * RATE))
        self.rng = random.Random(seed)
        self.seed = seed
        self.fx = fx
        self.stem_targets = stem_targets
        self.sends = sends
        self.stems = {}
        self.duck = None

    def t(self, bar, beat):
        return ((bar - 1) * 4 + beat) * self.beat

    def add(self, stem, start_s, samples, pan=0.0):
        if stem not in self.stems:
            self.stems[stem] = (zeros(self.n), zeros(self.n))
        left, right = self.stems[stem]
        gl = math.cos((pan + 1) * math.pi / 4)
        gr = math.sin((pan + 1) * math.pi / 4)
        s = int(round(start_s * RATE))
        end = min(self.n, s + len(samples))
        for i in range(max(0, s), end):
            v = samples[i - s]
            left[i] += v * gl
            right[i] += v * gr

    def note(self, stem, bar, beat, beats, pitch, gain, preset, pan=0.0, jitter=0.0):
        g = gain * (1 + self.rng.uniform(-jitter, jitter)) if jitter else gain
        self.add(stem, self.t(bar, beat),
                 synth(midi_hz(pitch), beats * self.beat, g, phase=self.rng.random(), **preset), pan)

    def chord(self, stem, bar, beat, beats, pitches, gain, preset, spread=.25):
        for idx, p in enumerate(pitches):
            pan = spread * (1 if idx % 2 else -1) * (.5 + .5 * idx / max(1, len(pitches) - 1))
            self.note(stem, bar, beat, beats, p, gain, preset, pan)

    def melody(self, stem, bar, notes, gain, preset, pan=0.0):
        for beat, beats, pitch in notes:
            self.note(stem, bar, beat, beats, pitch, gain, preset, pan, jitter=.06)

    def ducking(self, times_s, depth, tau):
        env = array("d", [1.0]) * self.n
        span = int(4 * tau * RATE)
        att = int(.004 * RATE)
        for t0 in times_s:
            s = int(round(t0 * RATE))
            for i in range(max(0, s), min(self.n, s + span)):
                k = i - s
                g = 1 - depth * math.exp(-k / (tau * RATE)) * (min(1.0, k / att) if att else 1)
                if g < env[i]:
                    env[i] = g
        self.duck = env


# ---------------------------------------------------------------- A: Galactic Playground

def song_a():
    song = Song("A", "Galactic Playground", 104, 12, 1.6, 46401,
                fx=dict(rt60=1.6, predelay=.02, damp=4500, delay_beats=.75, fb=.32, dly_lp=3000),
                stem_targets=dict(lead=-21.0, keys=-23.5, pad=-26.0, bass=-24.0, drums=-26.0, sparkle=-31.0),
                sends=dict(lead=(.22, .12), keys=(.25, .25), pad=(.35, 0), bass=(0, 0),
                           drums=(.08, 0), sparkle=(.5, .45)))
    lead = dict(table="round", a=.012, d=.35, s=.7, r=.14, pluck=.35, detune=(0, 7),
                vib_rate=5.5, vib_cents=10, vib_delay=.22, cut=2600)
    arp = dict(table="warm", a=.003, d=.12, s=.25, r=.10, pluck=2.5, cut=3400, cut_end=800,
               cut_tau=.09, poles=2)
    pad = dict(table="warm", a=.45, d=1.0, s=.85, r=1.0, detune=(-9, 0, 9), cut=1500, poles=2)
    bass = dict(table="bass", a=.006, d=.25, s=.6, r=.08, cut=900)

    chords = {  # bar: (pad voicing, arp tones, bass root)
        1: ([55, 59, 62, 66], [62, 66, 67, 71], 43),   # Gmaj7
        2: ([57, 61, 64, 69], [61, 64, 69, 73], 45),   # A
        3: ([50, 57, 61, 66], [62, 66, 69, 73], 38),   # Dmaj7
        4: ([54, 57, 59, 62], [62, 66, 69, 71], 47),   # Bm7
        5: ([55, 59, 62, 66], [62, 66, 67, 71], 43),   # Gmaj7
        6: ([57, 61, 64, 66], [61, 64, 66, 69], 45),   # A6
        7: ([50, 57, 61, 66], [62, 66, 69, 73], 38),   # Dmaj7
        8: ([54, 57, 61, 64], [61, 64, 66, 69], 42),   # F#m7
        9: ([55, 59, 62, 66], [62, 66, 67, 71], 43),   # Gmaj7
        10: ([57, 62, 64, 69], [62, 64, 69, 74], 45),  # Asus4 -> A
        11: ([55, 59, 62, 66], [62, 66, 67, 71], 43),  # Gmaj7
        12: ([50, 57, 61, 66], [62, 66, 69, 73], 38),  # Dmaj7 (final)
    }
    arp_steps = [0, 1, 2, 3, 1, 2, 3, 2]
    for bar, (voicing, tones, root) in chords.items():
        if bar == 10:
            song.chord("pad", bar, 0, 2, voicing, .10, pad)
            song.chord("pad", bar, 2, 2, [57, 61, 64, 69], .10, pad)
        else:
            song.chord("pad", bar, 0, 4, voicing, .10, pad)
        steps = arp_steps if bar < 12 else [0, 1, 2, 3]
        for k, idx in enumerate(steps):
            tone = tones[idx]
            if bar == 10 and k >= 4 and tone in (62, 74):
                tone -= 1  # sus4 D resolves to C# when the chord becomes A
            song.note("keys", bar, k * .5, .45, tone, .16 if k % 2 == 0 else .12, arp, -.35, jitter=.08)
        if bar >= 3:
            pattern = [(0, .9, 0), (1.5, .45, 0), (2, .9, 7), (3.5, .45, 12)] if bar < 12 else [(0, 3.0, 0)]
            for beat, beats, iv in pattern:
                song.note("bass", bar, beat, beats, root + iv, .34, bass)

    melody = {
        3: [(0, .5, 69), (.5, .5, 74), (1, 1.0, 78), (2.5, .5, 76), (3, .5, 74)],
        4: [(0, .5, 71), (.5, .5, 74), (1, 1.5, 76), (3, .5, 78), (3.5, .5, 76)],
        5: [(0, 1.0, 74), (1, .5, 71), (1.5, .5, 74), (2, 1.0, 79), (3, 1.0, 78)],
        6: [(0, 1.5, 76), (1.5, .5, 73), (2, 1.5, 69)],
        7: [(0, .5, 69), (.5, .5, 74), (1, .5, 78), (1.5, 1.0, 81), (2.5, .5, 78), (3, .5, 76), (3.5, .5, 74)],
        8: [(0, 1.0, 73), (1, .5, 76), (1.5, 1.0, 81), (2.5, .5, 76), (3, 1.0, 73)],
        9: [(0, .5, 71), (.5, .5, 74), (1, .5, 79), (1.5, .5, 78), (2, .5, 76), (2.5, .5, 74), (3, 1.0, 71)],
        10: [(0, 1.0, 74), (1, 1.0, 73), (2, .5, 76), (2.5, 1.5, 69)],
        11: [(0, 1.5, 78), (1.5, .5, 76), (2, 2.0, 74)],
        12: [(0, 3.0, 74)],
    }
    for bar, notes in melody.items():
        song.melody("lead", bar, notes, .30, lead)

    rng = song.rng
    kicks = []
    for bar in range(1, 13):
        for k in range(8):
            if bar == 12 and k > 0:
                break
            accent = .055 if k % 2 else .04
            song.add("drums", song.t(bar, k * .5),
                     noise_hit(rng, accent * (1 + rng.uniform(-.1, .1)), .09, 4500, 9000, 45, attack=.006), .35)
        if 3 <= bar <= 12:
            for beat in ((0, 2) if bar < 12 else (0,)):
                song.add("drums", song.t(bar, beat), kick(.55))
                kicks.append(song.t(bar, beat))
        if 3 <= bar <= 11:
            for beat in (1, 3):
                song.add("drums", song.t(bar, beat),
                         noise_hit(rng, .12, .25, 900, 3000, 24, bursts=(0, .008, .016)), .1)
    for bar, pitch in ((1, 81), (3, 78), (5, 83), (7, 81), (9, 85), (11, 78), (12, 86)):
        song.add("sparkle", song.t(bar, 0), bell(midi_hz(pitch), .08), .4)
    return song


# ---------------------------------------------------------------- B: Cosmic Cruise

def song_b():
    song = Song("B", "Cosmic Cruise", 94, 10, 3.0, 46402,
                fx=dict(rt60=2.6, predelay=.03, damp=3800, delay_beats=.75, fb=.38, dly_lp=2500),
                stem_targets=dict(lead=-22.0, keys=-25.0, pad=-22.5, bass=-25.0, drums=-31.0, sparkle=-29.0),
                sends=dict(lead=(.35, .15), keys=(.35, .35), pad=(.45, 0), bass=(0, 0),
                           drums=(.15, 0), sparkle=(.6, .5)))
    lead = dict(table="soft", a=.06, d=.6, s=.8, r=.30, vib_rate=4.8, vib_cents=14, vib_delay=.3, cut=2100)
    keys = dict(table="keys", a=.005, d=.5, s=.2, r=.5, pluck=1.2, cut=2400, cut_end=900, cut_tau=.3)
    pad = dict(table="warm", a=.9, d=1.5, s=.9, r=1.8, detune=(-11, -3, 4, 12), cut=1300, poles=2)
    bass = dict(table="bass", a=.03, d=.6, s=.8, r=.3, cut=600)

    chords = {  # bar: (pad voicing, arp tones, bass root)
        1: ([53, 57, 60, 64, 67], [57, 60, 64, 67], 41),  # Fmaj9
        2: ([53, 59, 62, 67], [55, 59, 62, 65], 41),      # G/F
        3: ([52, 55, 59, 62], [55, 59, 62, 64], 40),      # Em7
        4: ([57, 60, 64, 67], [55, 57, 60, 64], 45),      # Am7
        5: ([53, 57, 60, 64], [53, 57, 60, 64], 38),      # Dm9
        6: ([58, 62, 65, 69], [53, 57, 58, 62], 46),      # Bbmaj7
        7: ([57, 60, 64, 67], [55, 57, 60, 64], 45),      # Am7
        8: ([55, 58, 62, 65], [53, 55, 58, 62], 43),      # Gm7
        9: ([55, 60, 65, 67], [53, 55, 60, 65], 48),      # Csus4 -> C
        10: ([53, 57, 60, 64, 67], [57, 60, 64, 67], 41),  # Fmaj9 (final)
    }
    arp_pattern = [(0, 0), (1, 1), (1.5, 2), (2.5, 3), (3, 2)]
    for bar, (voicing, tones, root) in chords.items():
        if bar == 9:
            song.chord("pad", bar, 0, 2, voicing, .085, pad, spread=.35)
            song.chord("pad", bar, 2, 2, [55, 60, 64, 67], .085, pad, spread=.35)
        else:
            song.chord("pad", bar, 0, 4, voicing, .085, pad, spread=.35)
        pattern = arp_pattern if bar < 10 else [(0, 0), (.5, 1), (1, 2), (1.5, 3)]
        for beat, idx in pattern:
            tone = tones[idx]
            if bar == 9 and beat >= 2 and tone == 65:
                tone = 64
            song.note("keys", bar, beat, .9, tone, .20, keys, .35, jitter=.08)
        bass_pattern = [(0, 2.6, 0), (2.75, 1.1, 7)] if bar < 10 else [(0, 4.0, 0)]
        for beat, beats, iv in bass_pattern:
            song.note("bass", bar, beat, beats, root + iv, .34, bass)

    melody = {
        2: [(1, 1.0, 69), (2, .5, 71), (2.5, 1.5, 74)],
        3: [(0, 2.0, 76), (2, 1.0, 74), (3, 1.0, 71)],
        4: [(0, 1.5, 72), (1.5, .5, 69), (2, 2.0, 76)],
        5: [(0, 1.0, 77), (1, 1.0, 76), (2, 1.0, 74), (3, .5, 72), (3.5, .5, 69)],
        6: [(0, 3.0, 74), (3, 1.0, 77)],
        7: [(0, 1.5, 76), (1.5, .5, 72), (2, 2.0, 69)],
        8: [(0, 1.0, 70), (1, 1.0, 74), (2, 1.0, 77), (3, 1.0, 74)],
        9: [(0, 2.0, 77), (2, 2.0, 76)],
        10: [(0, 4.0, 69)],
    }
    for bar, notes in melody.items():
        song.melody("lead", bar, notes, .30, lead)

    rng = song.rng
    for bar in range(2, 11):
        for k in range(8):
            if bar == 10 and k > 3:
                break
            swing = .04 if k % 2 else 0.0
            song.add("drums", song.t(bar, k * .5 + swing),
                     noise_hit(rng, (.045 if k % 2 else .032) * (1 + rng.uniform(-.12, .12)), .1, 4000, 8000, 38,
                               attack=.008), -.3)
        song.add("drums", song.t(bar, 0), kick(.42))
        if bar < 10:
            song.add("drums", song.t(bar, 2), wood(.07), .2)
    for bar, beat, pitch in ((1, 0, 84), (3, 2.5, 88), (5, 0, 84), (7, 2.5, 86), (9, 0, 89), (10, 0, 84)):
        song.add("sparkle", song.t(bar, beat), bell(midi_hz(pitch), .07, 2.8), .45)
    return song


# ---------------------------------------------------------------- C: Stardust Groove

def song_c():
    song = Song("C", "Stardust Groove", 116, 12, 2.2, 46403,
                fx=dict(rt60=1.2, predelay=.015, damp=5000, delay_beats=.75, fb=.28, dly_lp=3200),
                stem_targets=dict(lead=-22.0, keys=-24.5, pad=-28.0, bass=-22.0, drums=-24.5, sparkle=-31.0),
                sends=dict(lead=(.15, .18), keys=(.2, .1), pad=(.3, 0), bass=(0, 0),
                           drums=(.05, 0), sparkle=(.45, .4)))
    lead = dict(table="round", a=.006, d=.14, s=.45, r=.07, pluck=1.0, detune=(0, 8),
                cut=3000, cut_end=1500, cut_tau=.1)
    stab = dict(table="warm", a=.004, d=.08, s=.3, r=.09, pluck=3, detune=(-6, 6),
                cut=2600, cut_end=700, cut_tau=.07, poles=2)
    pad = dict(table="warm", a=.3, d=.8, s=.8, r=.8, detune=(-8, 0, 8), cut=1200, poles=2)
    bass = dict(table="bass", a=.004, d=.15, s=.5, r=.05, cut=1500, cut_end=350, cut_tau=.09, poles=2)

    dm9 = [53, 57, 60, 64]
    g9 = [53, 57, 59, 62]
    bbmaj7 = [57, 58, 62, 65]
    a7sus = [55, 57, 62, 64]
    a7 = [55, 57, 61, 64]
    dm, gd, bb, aa = (dm9, 38, 10), (g9, 43, 10), (bbmaj7, 46, 7), (a7sus, 45, 10)
    # Bars 1-2 intro, 3-10 two 4-bar cycles under the lead, 11-12 turnaround, hit on bar 13.
    per_bar = [None, dm, gd, dm, gd, bb, aa, dm, gd, bb, aa, bb, aa]
    for bar in range(1, 13):
        voicing, root, seventh = per_bar[bar]
        if voicing is a7sus:
            song.chord("pad", bar, 0, 2, a7sus, .08, pad)
            song.chord("pad", bar, 2, 2, a7, .08, pad)
        else:
            song.chord("pad", bar, 0, 4, voicing, .08, pad)
        stabs = [(1.5, .28, 1.0), (3.5, .28, 1.0)] + ([(2.75, .22, .6)] if bar >= 3 else [])
        for beat, beats, vel in stabs:
            v = a7 if (voicing is a7sus and beat >= 2) else voicing
            song.chord("keys", bar, beat, beats, [p + 12 for p in v], .07 * vel, stab, spread=.3)
        for beat, beats, iv, vel in ((0, .45, 0, 1.0), (.75, .2, 12, .7), (1.5, .45, 7, .85),
                                     (2.5, .2, seventh, .7), (2.75, .45, 0, .85), (3.5, .4, 12, .75)):
            song.note("bass", bar, beat, beats, root + iv, .36 * vel, bass, jitter=.05)
    # Ending hit on bar 13, beat 0.
    song.chord("pad", 13, 0, 1.0, dm9, .08, pad)
    song.chord("keys", 13, 0, .5, [p + 12 for p in dm9], .07, dict(stab, r=.6, pluck=1.2), spread=.3)
    song.note("bass", 13, 0, .9, 38, .36, dict(bass, r=.3))

    melody = {
        3: [(0, .25, 74), (.5, .25, 77), (.75, .5, 81), (1.5, .25, 79), (2, .5, 77), (2.75, .25, 74), (3, .5, 72)],
        4: [(0, .5, 71), (.5, .25, 74), (1, .5, 77), (1.75, .25, 76), (2, 1.0, 74)],
        5: [(0, .25, 74), (.5, .25, 77), (.75, .5, 81), (1.5, .5, 79), (2, .25, 77), (2.5, .25, 76),
            (2.75, .25, 77), (3, .75, 74)],
        6: [(0, .5, 76), (.5, .25, 74), (1, .75, 74), (2, .75, 73), (3, .25, 76), (3.5, .5, 79)],
        7: [(0, .25, 74), (.5, .25, 77), (.75, .5, 81), (1.5, .25, 79), (1.75, .25, 81), (2, .5, 79),
            (2.75, .25, 77), (3, .5, 76)],
        8: [(0, .5, 74), (.75, .25, 71), (1, .5, 74), (1.5, .25, 77), (2, .5, 79), (2.75, .25, 77), (3, .75, 74)],
        9: [(0, .25, 77), (.5, .25, 74), (.75, .5, 70), (1.5, .5, 74), (2, .25, 77), (2.5, .5, 81),
            (3.25, .25, 79), (3.5, .5, 77)],
        10: [(0, .75, 76), (1, .5, 74), (2, .5, 73), (2.5, .25, 76), (3, .5, 79), (3.5, .5, 76)],
        11: [(0, 1.0, 77), (1.5, .5, 74), (2.5, .25, 70), (2.75, .75, 74)],
        12: [(0, .5, 76), (.75, .25, 74), (1, .5, 73), (2, .25, 69), (2.5, .25, 73), (3, .25, 76), (3.5, .5, 79)],
        13: [(0, 1.5, 74)],
    }
    for bar, notes in melody.items():
        song.melody("lead", bar, notes, .30, lead)

    rng = song.rng
    kicks = []
    for bar in range(1, 13):
        for k in range(16):
            pos = k * .25 + (.03 if k % 2 else 0.0)
            if k % 4 == 2:
                song.add("drums", song.t(bar, pos),
                         noise_hit(rng, .07 * (1 + rng.uniform(-.1, .1)), .07, 7000, 11000, 70), .3)
            else:
                song.add("drums", song.t(bar, pos),
                         noise_hit(rng, .028 * (1 + rng.uniform(-.15, .15)), .07, 5000, 9000, 55, attack=.004), -.3)
        if bar >= 2:
            for beat, gain in ((0, .55), (2, .55), (2.75, .28)):
                song.add("drums", song.t(bar, beat), kick(gain))
                kicks.append(song.t(bar, beat))
        if bar >= 3:
            for beat in (1, 3):
                song.add("drums", song.t(bar, beat),
                         noise_hit(rng, .13, .25, 900, 3000, 24, bursts=(0, .008, .016)), .1)
    song.add("drums", song.t(13, 0), kick(.55))
    kicks.append(song.t(13, 0))
    song.ducking(kicks, .35, .14)
    for bar, pitches in ((3, (81, 86, 88)), (7, (81, 86, 88)), (13, (86,))):
        for k, p in enumerate(pitches):
            song.add("sparkle", song.t(bar, k * .25), bell(midi_hz(p), .06, 1.8), .45)
    return song


SONGS = {"A": (song_a, "A_galactic_playground"), "B": (song_b, "B_cosmic_cruise"),
         "C": (song_c, "C_stardust_groove")}
KEYS = {"A": "D major", "B": "F major (Lydian colour)", "C": "D Dorian"}


# ---------------------------------------------------------------- render

def render(key, out_dir):
    builder, stem_name = SONGS[key]
    song = builder()
    n = song.n
    fx = song.fx
    mix_l = zeros(n)
    mix_r = zeros(n)
    stem_report = {}
    for name in sorted(song.stems):
        left, right = song.stems[name]
        rev_send, dly_send = song.sends.get(name, (0, 0))
        if rev_send or dly_send:
            mono = array("d", ((a + b) * .5 for a, b in zip(left, right)))
            if rev_send:
                rl, rr = reverb(array("d", (v * rev_send for v in mono)), fx["rt60"], fx["predelay"], fx["damp"])
                for i in range(n):
                    left[i] += rl[i]
                    right[i] += rr[i]
            if dly_send:
                dl_, dr_ = pingpong(array("d", (v * dly_send for v in mono)), fx["delay_beats"] * song.beat,
                                    fx["fb"], fx["dly_lp"])
                for i in range(n):
                    left[i] += dl_[i]
                    right[i] += dr_[i]
        if song.duck is not None and name in ("pad",):
            env = song.duck
            for i in range(n):
                left[i] *= env[i]
                right[i] *= env[i]
        measured = lufs(left, right)
        target = song.stem_targets[name]
        gain = 10 ** ((target - measured) / 20)
        for i in range(n):
            mix_l[i] += left[i] * gain
            mix_r[i] += right[i] * gain
        stem_report[name] = dict(target_lufs=target, gain_db=round(db(gain), 2))

    # DC block (~25 Hz one-pole high-pass) and a 0.3 s raised-cosine fade at the very end.
    a = 1 / (1 + 2 * math.pi * 25 / RATE)
    for ch in (mix_l, mix_r):
        y = xp = 0.0
        for i in range(n):
            x = ch[i]
            y = a * (y + x - xp)
            xp = x
            ch[i] = y
        fade = int(.3 * RATE)
        for k in range(fade):
            ch[n - fade + k] *= .5 * (1 + math.cos(math.pi * (k + 1) / fade))

    pre = lufs(mix_l, mix_r)
    g = 10 ** ((TARGET_LUFS - pre) / 20)
    for ch in (mix_l, mix_r):
        for i in range(n):
            ch[i] *= g
    loud = lufs(mix_l, mix_r)

    # Relative stem loudness inside the final mix (each stem at its applied gain x master gain).
    for name, info in stem_report.items():
        info["relative_to_mix_lu"] = round(info["target_lufs"] - pre, 2)

    pcm = array("h", bytes(4 * n))
    clipped = 0
    peak = 0.0
    sq = 0.0
    cross = 0.0
    sl = sr = 0.0
    for i in range(n):
        lv = mix_l[i]
        rv = mix_r[i]
        peak = max(peak, abs(lv), abs(rv))
        sq += lv * lv + rv * rv
        cross += lv * rv
        sl += lv * lv
        sr += rv * rv
        for j, v in ((0, lv), (1, rv)):
            q = int(round(v * 32767))
            if q > 32767 or q < -32768:
                clipped += 1
                q = max(-32768, min(32767, q))
            pcm[2 * i + j] = q
    if sys.byteorder != "little":
        pcm.byteswap()
    path = Path(out_dir) / f"{stem_name}.wav"
    with wave.open(str(path), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())
    digest = hashlib.sha256(path.read_bytes()).hexdigest()
    return dict(
        key=key, title=song.title, file=path.name, sha256=digest, tempo_bpm=song.bpm, musical_key=KEYS[key],
        bars=song.bars, duration_s=round(n / RATE, 3), frames=n, format="PCM 16-bit, 48000 Hz, stereo",
        seed=song.seed, integrated_lufs=round(loud, 2), sample_peak_dbfs=round(db(peak), 2),
        rms_dbfs=round(db(math.sqrt(sq / (2 * n))), 2), clipped_samples=clipped,
        lr_correlation=round(cross / math.sqrt(sl * sr), 3), hf_above_5k_db=round(hf_share_db(mix_l, mix_r), 1),
        stems=stem_report, effects=fx)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", required=True)
    parser.add_argument("--only", default="ABC")
    args = parser.parse_args()
    out = Path(args.output)
    out.mkdir(parents=True, exist_ok=False)
    keys = [k for k in args.only if k in SONGS]
    with Pool(len(keys)) as pool:
        results = pool.starmap(render, [(k, str(out)) for k in keys])
    (out / "metrics.json").write_text(json.dumps(dict(target_lufs=TARGET_LUFS, python=sys.version.split()[0],
                                                      demos=results), indent=2) + "\n")
    for r in results:
        print(f"{r['key']} {r['title']}: {r['duration_s']} s, {r['tempo_bpm']} BPM, {r['integrated_lufs']} LUFS, "
              f"peak {r['sample_peak_dbfs']} dBFS, RMS {r['rms_dbfs']} dBFS, clipped {r['clipped_samples']}, "
              f"corr {r['lr_correlation']}, HF>5k {r['hf_above_5k_db']} dB")


if __name__ == "__main__":
    main()
