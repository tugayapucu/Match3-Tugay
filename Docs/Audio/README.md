# Galaxplode sound effects

The 16 files in [the approved manifest](selected.sha256) are original procedural effects. The recipes synthesize tones and seeded noise with the Python standard library. They use no recordings, external samples or third-party assets. The approved palette combines nine cues carried forward from Revision A with seven revised cues, including the extended victory and defeat stingers. The imports use the approved WAV bytes from the listening package.

## Provenance

The audition renders used CPython 3.12.10 on AMD64 Windows 11 build 26300. Independent generation processes in that environment produced identical WAV bytes. The selected files are pinned by SHA-256 in `selected.sha256`, with paths relative to `Assets/Audio/Sfx/`.

| File | SHA-256 |
|---|---|
| `GenerateRevisionA.py` and the reviewed Revision A `generate_audio.py` | `6df00e1c8e5c82aa9b192c3c71c369aaac8f630126352013b76de5511d89156a` |
| Reviewed Revision B `generate_revision_b.py` | `197de245a63a50840cd7d1269ad800428365598000a868128b2f1f61298ac3a5` |
| `GenerateGalaxplodeSfx.py`, with the selected-only export entry point | `6d8348380680de6ff7b757e46168436884445b8a17629e6df8c0b93686313523` |

[GenerateRevisionA.py](GenerateRevisionA.py) preserves the original Revision A recipes. [GenerateGalaxplodeSfx.py](GenerateGalaxplodeSfx.py) retains the reviewed Revision B synthesis functions and chooses the accepted recipe for each clip. The durations, tone frequencies, envelopes, seeds, peak targets and cascade pitches are defined in those recipes. The audition packages remain in the ignored `Builds/Validation/Phase18_4/step18_4_1/` directory, with Revision B in `revision_b/`.

For a future offline reproduction, run this from the project root with a fresh output directory.

```powershell
python -B Docs/Audio/GenerateGalaxplodeSfx.py --output Builds/Validation/Phase18_4/selected-repro
```

The exporter checks each rendered WAV against the approved manifest before writing any files. It writes the 16 selected cues into the new directory. Slice 1 copied the existing approved files and checked their hashes.

## Unity import

Unity 6000.5.10f1 with Android active inherited the Default settings for all 16 clips. They use PCM, Decompress On Load, Preserve Sample Rate and Preload Audio Data. Force To Mono and Load In Background are off. Unity imported the clips as 48 kHz mono with the expected sample counts and durations.

All 413,424 imported samples matched the approved PCM exactly in `AudioClip.GetData` readback. The source WAVs total 827,552 bytes, including 826,848 bytes of PCM. Unity Editor sound-size readback totalled 887,008 bytes and the sum of the Editor's runtime object size estimates was 936,432 bytes. The latter two are Editor accounting figures. Packaged size and physical-device memory are still unmeasured.

`SfxImportTests` pins all 16 source hashes and importer settings, plus the conservative peak bound for the planned two-source playback. At gains of 0.78 and 0.65, `nova-a.wav` and `victory.wav` give a worst-case sum of 0.592133 full scale (−4.55 dBFS), below the 0.80 limit. Device resampling and actual playback remain for later validation.
