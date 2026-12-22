# Galaxplode background music

This archive holds the original procedural music for Galaxplode: the three audition candidates
from Step 18.6.4a and the generator for the selected production loop. It sits outside `Assets/`,
so nothing here is imported by Unity or included in the Android build.

## Provenance

All music here was synthesized offline with the Python standard library (CPython 3.12.10, AMD64,
Windows 11 build 26300).
- **Sound sources:** wavetable voices, synthesized drums, seeded noise and additive bells,
  plus a feedback-delay-network reverb and a ping-pong delay.
- **No outside material:** no recordings, samples, vocals or third-party assets. The melodies,
  chord voicings and rhythms were written for this project and are not modelled on any existing
  soundtrack.
- **Reproducible:** generation is deterministic. Independent runs produced byte-identical WAVs.

| File | Purpose | SHA-256 |
|---|---|---|
| `generate_music_audition.py` | The three audition demos; shared synthesis primitives | `b9c0eb7f4ffcc6ec2ed043be754361200a56a8cf49ad3d8c8b8e143afe341869` |
| `GenerateCosmicCruiseLoop.py` | The Cosmic Cruise production loop; imports the primitives above | `f0bad3a950528ffac5ab9f0f4feeb78d2291071d3d14f4ed15c9334a317fa5c2` |

## Audition candidates (Step 18.6.4a)

`Audition/` keeps the original WAV renders, MP3 listening copies (LAME VBR q2), `metrics.json`
(parameters, stem levels and measurements) and the ffmpeg EBU R128 cross-check.

## Checksums

`MANIFEST.sha256` pins every other file in this archive. Check it from this folder with
`sha256sum -c MANIFEST.sha256`.
- **Audio (WAV, MP3)** is hashed byte for byte.
- **Text provenance files** are hashed as canonical LF bytes. This folder's `.gitattributes`
  keeps them LF on every checkout, whatever `core.autocrlf` is set to.
- **`metrics.json`:** the original file in the ignored evidence folder
  (`Builds/Validation/Phase18_6/step4a_music_audition/wav/`) was written with CRLF line endings
  (SHA-256 `eafde3c3…67206`). The archive copy is the same content with LF endings (SHA-256
  `bf465653…ef23ec`).
- **Generator and ffmpeg file:** `generate_music_audition.py` and `ffmpeg_ebur128.txt` are
  byte-identical to the evidence copies.

| Demo | Tempo | Key | Length | Loudness | True peak | Status |
|---|---|---|---|---|---|---|
| A Galactic Playground | 104 BPM | D major | 29.292 s | -18.0 LUFS | -4.7 dBTP | Retained candidate |
| B Cosmic Cruise | 94 BPM | F major (Lydian colour) | 28.532 s | -18.0 LUFS | -6.1 dBTP | **Selected** (owner, 2026-12-22) |
| C Stardust Groove | 116 BPM | D Dorian | 27.028 s | -18.0 LUFS | -2.5 dBTP | Retained candidate |

- **All three demos:** 48 kHz, 16-bit, stereo PCM, with no clipped samples.
- **A and C** are kept as candidates for possible future menus, events or game modes. No such
  feature is planned or implemented, and no full-length versions of A or C exist.

To re-render the auditions into a fresh directory:

```powershell
python -B Docs/Audio/Music/generate_music_audition.py --output <new directory>
```

Compare the WAV hashes with `MANIFEST.sha256`.

## Cosmic Cruise production loop (Step 18.6.4b)

The owner accepted this composition on 2026-12-23.
- **Location:** the loop is imported as `Assets/Audio/Music/cosmic-cruise-loop.wav`.
- **Import:** Streaming, Vorbis quality 0.5, preserved sample rate, Preload Audio Data off, stereo, with no Android
  override.
- **Imported size:** 1,467,328 bytes in the Editor. Packaged size is not yet measured.
- **Gain:** the game plays it at 0.35.

`GenerateCosmicCruiseLoop.py` extends demo B into a 32-bar loop at 94 BPM: 3,921,702 frames,
81.702 s.
- **Form:** A1 theme | A2 answer | B, a sparser bridge | A3 theme return. The closing C chord
  resolves into the opening F chord.
- **Seamless loop:** every event is rendered once and placed at its loop position, one loop
  earlier and one loop later on one continuous timeline. The loop is cut from the middle copy, so
  reverb and echo tails wrap correctly. There is no fade.
- **Expected WAV SHA-256:**
  `3d82d3e728b7882ac518f2dcb32ea3eaa5efe3e35f73d3111a1a8e6ef2fc69be`.
- **Location:** the rendered loop is kept outside `Assets/` until the owner accepts the final
  track.

```powershell
python -B Docs/Audio/Music/GenerateCosmicCruiseLoop.py --output <new directory>
```
