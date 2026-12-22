"""Render the Galaxplode "Cosmic Cruise" background-music loop (Step 18.6.4b).

Extends audition demo B (94 BPM) from generate_music_audition.py, reusing its synthesis
primitives, instrument presets, effect settings and stem levels. Offline, deterministic and
standard-library only. Every sound is synthesized: no recordings, samples or third-party
material. All melodies, voicings and rhythms were written for this project.

Seamless loop method
- The loop is exactly LOOP_FRAMES samples (32 bars at 94 BPM).
- Every note, drum hit and bell is rendered once and placed three times on one continuous
  timeline: at its loop position, one loop earlier (the pre-roll) and one loop later (the
  post-roll).
- Reverb, echo, note releases and the DC-blocking filter therefore run continuously across both
  boundaries.
- The loop is cut from the middle copy, so material that rings past the loop end is already
  present at the loop start, exactly as it is during repeated playback.
- Per-event random values (velocity, phase, noise) come from a seed built from the event's
  identity, so all three copies are identical.
- No fade is applied.

Usage (from the project root, into a fresh directory):
    python -B Docs/Audio/Music/GenerateCosmicCruiseLoop.py --output <dir>
"""
import argparse
import hashlib
import json
import math
import random
import sys
import wave
from array import array
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from generate_music_audition import (RATE, bell, db, hf_share_db, kick, lufs, midi_hz, noise_hit,  # noqa: E402
                                     pingpong, reverb, synth, wood, zeros)

BPM = 94
BEAT = 60.0 / BPM
BARS = 32
LOOP_FRAMES = round(BARS * 4 * BEAT * RATE)
PRE_FRAMES = 12 * RATE      # longer than every note, bell, echo and reverb tail
POST_FRAMES = 8 * RATE      # continuous render past the loop end, used for verification
TOTAL = PRE_FRAMES + LOOP_FRAMES + POST_FRAMES
SEED = "galaxplode-cosmic-cruise-loop-v1"
TARGET_LUFS = -18.0

# Carried over unchanged from audition demo B.
STEM_TARGETS = dict(lead=-22.0, keys=-25.0, pad=-22.5, bass=-25.0, drums=-31.0, sparkle=-29.0)
SENDS = dict(lead=(.35, .15), keys=(.35, .35), pad=(.45, 0), bass=(0, 0), drums=(.15, 0), sparkle=(.6, .5))
FX = dict(rt60=2.6, predelay=.03, damp=3800, delay_beats=.75, fb=.38, dly_lp=2500)
LEAD = dict(table="soft", a=.06, d=.6, s=.8, r=.30, vib_rate=4.8, vib_cents=14, vib_delay=.3, cut=2100)
KEYS = dict(table="keys", a=.005, d=.5, s=.2, r=.5, pluck=1.2, cut=2400, cut_end=900, cut_tau=.3)
PAD = dict(table="warm", a=.9, d=1.5, s=.9, r=1.8, detune=(-11, -3, 4, 12), cut=1300, poles=2)
BASS = dict(table="bass", a=.03, d=.6, s=.8, r=.3, cut=600)

CHORDS = {  # name: (pad voicing, arpeggio tones, bass root)
    "Fmaj9": ([53, 57, 60, 64, 67], [57, 60, 64, 67], 41),
    "G/F": ([53, 59, 62, 67], [55, 59, 62, 65], 41),
    "Em7": ([52, 55, 59, 62], [55, 59, 62, 64], 40),
    "Am7": ([57, 60, 64, 67], [55, 57, 60, 64], 45),
    "Dm9": ([53, 57, 60, 64], [53, 57, 60, 64], 38),
    "Bbmaj7": ([58, 62, 65, 69], [53, 57, 58, 62], 46),
    "Gm7": ([55, 58, 62, 65], [53, 55, 58, 62], 43),
    "Csus4": ([55, 60, 65, 67], [53, 55, 60, 65], 48),  # resolves to C on beat 3
}
C_MAJOR_PAD = [55, 60, 64, 67]
THEME = ["Fmaj9", "G/F", "Em7", "Am7", "Dm9", "Bbmaj7", "Gm7", "Csus4"]
BRIDGE = ["Bbmaj7", "Am7", "Gm7", "Fmaj9", "Bbmaj7", "Am7", "Dm9", "Csus4"]
# A1 theme | A2 answer | B sparser bridge | A3 theme return; bar 32 (C) resolves into bar 1 (F).
PROGRESSION = THEME + THEME + BRIDGE + THEME
SECTIONS = {"A1 theme": (1, 8), "A2 answer": (9, 16), "B sparser bridge": (17, 24), "A3 return": (25, 32)}

THEME_MELODY = {
    2: [(1, 1.0, 69), (2, .5, 71), (2.5, 1.5, 74)],
    3: [(0, 2.0, 76), (2, 1.0, 74), (3, 1.0, 71)],
    4: [(0, 1.5, 72), (1.5, .5, 69), (2, 2.0, 76)],
    5: [(0, 1.0, 77), (1, 1.0, 76), (2, 1.0, 74), (3, .5, 72), (3.5, .5, 69)],
    6: [(0, 3.0, 74), (3, 1.0, 77)],
}
MELODY = {
    **THEME_MELODY,                                                    # A1 (bar 1 rests)
    7: [(0, 1.0, 70), (1, 1.0, 74), (2, 1.0, 77), (3, 1.0, 74)],
    8: [(0, 2.0, 77), (2, 2.0, 76)],
    9: [(0, 1.5, 76), (1.5, .5, 74), (2, 2.0, 72)],                    # A2 answer
    10: [(0, 1.0, 71), (1, 1.0, 74), (2, 2.0, 79)],
    11: [(0, 1.5, 76), (1.5, .5, 74), (2, 2.0, 71)],
    12: [(0, 1.0, 72), (1, 1.0, 76), (2, 1.5, 79), (3.5, .5, 76)],
    13: [(0, 2.0, 77), (2, 1.0, 74), (3, 1.0, 72)],
    14: [(0, 1.0, 74), (1, 1.0, 70), (2, 2.0, 69)],
    15: [(0, 1.5, 70), (1.5, .5, 72), (2, 2.0, 74)],
    16: [(0, 2.0, 72), (2, 2.0, 67)],
    21: [(0, 3.0, 77), (3, 1.0, 76)],                                  # bridge: lead rests in 17-20
    22: [(0, 2.0, 72), (2, 2.0, 76)],
    23: [(0, 2.0, 74), (2, 1.0, 72), (3, 1.0, 69)],
    24: [(0, 2.0, 70), (2, 2.0, 67)],
    25: [(1, 1.0, 72), (2, 2.0, 69)],                                  # A3 return
    **{bar + 24: notes for bar, notes in THEME_MELODY.items()},
    31: [(0, 1.0, 70), (1, 1.0, 74), (2, 2.0, 77)],
    32: [(0, 2.0, 77), (2, 1.0, 76), (3, 1.0, 72)],
}
BELLS = [(1, 0, 84), (3, 2.5, 88), (5, 0, 84), (7, 2.5, 86),
         (9, 0, 89), (11, 2.5, 88), (13, 0, 86), (15, 2.5, 84),
         (17, 0, 88), (18, 1.5, 91), (19, 0, 86), (20, 1.5, 89), (21, 0, 84), (23, 2.5, 86),
         (25, 0, 84), (27, 2.5, 88), (29, 0, 84), (31, 2.5, 89)]


class Loop:
    def __init__(self):
        self.stems = {}

    @staticmethod
    def frame(bar, beat):
        return round(((bar - 1) * 4 + beat) * BEAT * RATE)

    @staticmethod
    def rng(*identity):
        return random.Random(SEED + ":" + ":".join(str(x) for x in identity))

    def place(self, stem, local, samples, pan=0.0):
        """Add one rendered event at its loop position, one loop earlier and one loop later."""
        if stem not in self.stems:
            self.stems[stem] = (zeros(TOTAL), zeros(TOTAL))
        left, right = self.stems[stem]
        gl = math.cos((pan + 1) * math.pi / 4)
        gr = math.sin((pan + 1) * math.pi / 4)
        for copy in (-1, 0, 1):
            s = PRE_FRAMES + copy * LOOP_FRAMES + local
            lo, hi = max(0, s), min(TOTAL, s + len(samples))
            for i in range(lo, hi):
                v = samples[i - s]
                left[i] += v * gl
                right[i] += v * gr

    def note(self, stem, bar, beat, beats, pitch, gain, preset, pan=0.0, jitter=0.0):
        r = self.rng(stem, bar, beat, pitch)
        g = gain * (1 + r.uniform(-jitter, jitter)) if jitter else gain
        self.place(stem, self.frame(bar, beat), synth(midi_hz(pitch), beats * BEAT, g, phase=r.random(), **preset),
                   pan)

    def chord(self, stem, bar, beat, beats, pitches, gain, preset, spread=.35):
        for idx, p in enumerate(pitches):
            pan = spread * (1 if idx % 2 else -1) * (.5 + .5 * idx / max(1, len(pitches) - 1))
            self.note(stem, bar, beat, beats, p, gain, preset, pan)


def arrange():
    song = Loop()
    for bar, name in enumerate(PROGRESSION, start=1):
        voicing, tones, root = CHORDS[name]
        bridge = 17 <= bar <= 24
        if name == "Csus4":
            song.chord("pad", bar, 0, 2, voicing, .085, PAD)
            song.chord("pad", bar, 2, 2, C_MAJOR_PAD, .085, PAD)
        else:
            song.chord("pad", bar, 0, 4, voicing, .085, PAD)

        # Gentle arpeggio: the A2 answer adds one more note; while the lead rests in bars 17-20 the
        # arpeggio moves up an octave and descends to carry the melody; bars 21-24 descend in place.
        if bridge:
            pattern, lift, gain = [(0, 3), (.5, 2), (1.5, 1), (2, 0), (3, 1)], (12 if bar <= 20 else 0), .17
        elif 9 <= bar <= 16:
            pattern, lift, gain = [(0, 0), (1, 1), (1.5, 2), (2.5, 3), (3, 2), (3.5, 1)], 0, .20
        else:
            pattern, lift, gain = [(0, 0), (1, 1), (1.5, 2), (2.5, 3), (3, 2)], 0, .20
        for beat, idx in pattern:
            tone = tones[idx]
            if name == "Csus4" and beat >= 2 and tone % 12 == 5:
                tone -= 1  # sus4 F resolves to E with the C chord
            song.note("keys", bar, beat, .9, tone + lift, gain, KEYS, .35, jitter=.08)

        if bridge:
            bass = [(0, 3.6, 0)]
        elif 9 <= bar <= 16:
            bass = [(0, 2.6, 0), (2.75, .6, 7), (3.5, .45, 12)]
        else:
            bass = [(0, 2.6, 0), (2.75, 1.1, 7)]
        for beat, beats, interval in bass:
            song.note("bass", bar, beat, beats, root + interval, .34, BASS)

        # Restrained percussion; the bridge thins it out (no kick or wood in 17-20).
        for k in range(8):
            if 17 <= bar <= 20 and k % 2 == 0:
                continue
            r = song.rng("shaker", bar, k)
            level = (.045 if k % 2 else .032) * (.7 if 17 <= bar <= 20 else 1.0)
            song.place("drums", song.frame(bar, k * .5 + (.04 if k % 2 else 0.0)),
                       noise_hit(r, level * (1 + r.uniform(-.12, .12)), .1, 4000, 8000, 38, attack=.008), -.3)
        if not 17 <= bar <= 20:
            song.place("drums", song.frame(bar, 0), kick(.42))
        if not bridge:
            song.place("drums", song.frame(bar, 2), wood(.07), .2)
            if bar in (12, 16, 28):
                song.place("drums", song.frame(bar, 3.5), wood(.045), -.2)

    for bar, notes in MELODY.items():
        for beat, beats, pitch in notes:
            song.note("lead", bar, beat, beats, pitch, .30, LEAD, 0.0, jitter=.06)
    for bar, beat, pitch in BELLS:
        song.place("sparkle", song.frame(bar, beat), bell(midi_hz(pitch), .07, 2.8), .45)
    return song


def window(a, start, length):
    return a[start:start + length]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", required=True)
    out = Path(parser.parse_args().output)
    out.mkdir(parents=True, exist_ok=False)

    song = arrange()
    mix_l, mix_r = zeros(TOTAL), zeros(TOTAL)
    stems = {}
    for name in sorted(song.stems):
        left, right = song.stems[name]
        rev_send, dly_send = SENDS[name]
        mono = array("d", ((a + b) * .5 for a, b in zip(left, right)))
        if rev_send:
            rl, rr = reverb(array("d", (v * rev_send for v in mono)), FX["rt60"], FX["predelay"], FX["damp"])
            for i in range(TOTAL):
                left[i] += rl[i]
                right[i] += rr[i]
        if dly_send:
            dl, dr = pingpong(array("d", (v * dly_send for v in mono)), FX["delay_beats"] * BEAT, FX["fb"],
                              FX["dly_lp"])
            for i in range(TOTAL):
                left[i] += dl[i]
                right[i] += dr[i]
        measured = lufs(window(left, PRE_FRAMES, LOOP_FRAMES), window(right, PRE_FRAMES, LOOP_FRAMES))
        gain = 10 ** ((STEM_TARGETS[name] - measured) / 20)
        for i in range(TOTAL):
            mix_l[i] += left[i] * gain
            mix_r[i] += right[i] * gain
        stems[name] = dict(target_lufs=STEM_TARGETS[name], gain_db=round(db(gain), 2))

    a = 1 / (1 + 2 * math.pi * 25 / RATE)  # DC block, run continuously across both boundaries
    for ch in (mix_l, mix_r):
        y = xp = 0.0
        for i in range(TOTAL):
            x = ch[i]
            y = a * (y + x - xp)
            xp = x
            ch[i] = y

    pre = lufs(window(mix_l, PRE_FRAMES, LOOP_FRAMES), window(mix_r, PRE_FRAMES, LOOP_FRAMES))
    g = 10 ** ((TARGET_LUFS - pre) / 20)
    q = [array("h", (max(-32768, min(32767, int(round(v * g * 32767)))) for v in ch)) for ch in (mix_l, mix_r)]
    clipped = sum(1 for ch in (mix_l, mix_r) for v in window(ch, PRE_FRAMES, LOOP_FRAMES) if abs(v * g) * 32767 > 32767.5)

    # Seam verification on the quantized output: what the continuous render plays after the loop
    # end must equal the loop start, and what it plays before the loop start must equal the loop end.
    def max_diff(start_a, start_b, length):
        return max(abs(ch[start_a + i] - ch[start_b + i]) for ch in q for i in range(length))
    after = max_diff(PRE_FRAMES + LOOP_FRAMES, PRE_FRAMES, POST_FRAMES)
    before_len = 4 * RATE
    before = max_diff(PRE_FRAMES - before_len, PRE_FRAMES + LOOP_FRAMES - before_len, before_len)

    loop_l = window(q[0], PRE_FRAMES, LOOP_FRAMES)
    loop_r = window(q[1], PRE_FRAMES, LOOP_FRAMES)
    pcm = array("h", bytes(4 * LOOP_FRAMES))
    pcm[0::2] = loop_l
    pcm[1::2] = loop_r
    if sys.byteorder != "little":
        pcm.byteswap()
    path = out / "cosmic_cruise_loop.wav"
    with wave.open(str(path), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm.tobytes())

    fl = array("d", (v / 32767 for v in loop_l))
    fr = array("d", (v / 32767 for v in loop_r))
    deltas = sorted(max(abs(loop_l[i] - loop_l[i - 1]), abs(loop_r[i] - loop_r[i - 1])) for i in range(1, LOOP_FRAMES))
    seam_step = max(abs(loop_l[0] - loop_l[-1]), abs(loop_r[0] - loop_r[-1]))
    sections = {}
    for name, (b0, b1) in SECTIONS.items():
        s = Loop.frame(b0, 0)
        e = Loop.frame(b1 + 1, 0) if b1 < BARS else LOOP_FRAMES
        sections[name] = round(lufs(window(fl, s, e - s), window(fr, s, e - s)), 2)
    peak = max(max(abs(v) for v in fl), max(abs(v) for v in fr))
    rms = math.sqrt((sum(v * v for v in fl) + sum(v * v for v in fr)) / (2 * LOOP_FRAMES))
    for info in stems.values():
        info["relative_to_mix_lu"] = round(info["target_lufs"] - pre, 2)
    metrics = dict(
        title="Cosmic Cruise (production loop candidate)", file=path.name,
        sha256=hashlib.sha256(path.read_bytes()).hexdigest(), python=sys.version.split()[0],
        tempo_bpm=BPM, bars=BARS, musical_key="F major (Lydian colour)", frames=LOOP_FRAMES,
        duration_s=round(LOOP_FRAMES / RATE, 4), format="PCM 16-bit, 48000 Hz, stereo",
        integrated_lufs=round(lufs(fl, fr), 2), sample_peak_dbfs=round(db(peak), 2), sample_peak_fs=round(peak, 6),
        rms_dbfs=round(db(rms), 2), clipped_samples=clipped, hf_above_5k_db=round(hf_share_db(fl, fr), 1),
        section_lufs=sections, stems=stems, effects=FX,
        seam=dict(
            post_roll_vs_loop_start_max_lsb=after, post_roll_checked_s=POST_FRAMES / RATE,
            pre_roll_vs_loop_end_max_lsb=before, pre_roll_checked_s=before_len / RATE,
            boundary_step_lsb=seam_step,
            interior_step_lsb_p50=deltas[len(deltas) // 2], interior_step_lsb_p99=deltas[int(len(deltas) * .99)],
            interior_step_lsb_max=deltas[-1]))
    (out / "loop_metrics.json").write_text(json.dumps(metrics, indent=2) + "\n")
    print(json.dumps({k: metrics[k] for k in ("duration_s", "integrated_lufs", "sample_peak_dbfs", "rms_dbfs",
                                              "clipped_samples", "section_lufs", "seam")}, indent=1))


if __name__ == "__main__":
    main()
