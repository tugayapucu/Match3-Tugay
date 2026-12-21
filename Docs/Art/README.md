# Art Provenance

## Phase 18.6.2 — Special-item VFX textures

[GenerateVfxTextures.py](GenerateVfxTextures.py) draws three white textures
with soft alpha shapes. It uses no reference images or external artwork.
Sprites, particles and lines tint the same textures at runtime, so one set
serves all four effects. Each pixel averages 4×4 sub-samples, and the script
uses only Python's standard library. Run it from the repository root:

```text
python -I Docs/Art/GenerateVfxTextures.py
```

It writes to `Assets/Art/Vfx/` by default; `--out DIR` chooses another
folder. Two runs on Windows with CPython 3.12.10 and zlib 1.3.1 produced
identical bytes.

| File | Size | Use | SHA-256 |
|---|---|---|---|
| `VfxGlow.png` | 128×128 | flashes, takeoff and impact glows, particles | `e413976304530c531653a2543b27db78e9473df05f7f81e2d31078ad129a7a0b` |
| `VfxRing.png` | 256×256 | Nova shockwave, Wisp impact ring | `9c459804bd4f96aeb6ba459fdf597e7c92a1666e9a0c5bb39b0869a75e6669b8` |
| `VfxStreak.png` | 256×64 | Beam strips, Wisp trail, Spectrum arcs | `2700d6affdb0971ee3885490c865f49c8f04fd0bca7be2c3c006074b309050f1` |
| [GenerateVfxTextures.py](GenerateVfxTextures.py) (LF) | — | generator | `a84fa33b1d6de92bab7653a17401352d6742e10f02965c4b47df507eefdc8873` |

Unity imports each one as a centred Single sprite with a Full Rect mesh and
pixels-per-unit equal to its width, so every sprite is one world unit wide.
Other settings: sRGB, Alpha Is Transparency, Clamp and Bilinear; mipmaps are
off. Android uses uncompressed RGBA32 with a 256 px maximum, to avoid banding
in the soft gradients. The three textures hold 384 KiB (0.375 MiB) of raw
pixels.

`VfxParticle.mat` (glow texture) and `VfxLine.mat` (streak texture) use URP's
`Sprite-Unlit-Default` shader. The effect sprites use the same shader, with
normal alpha blending rather than additive, so 2D lights don't dim the effects.
All effects share these materials; nothing is copied per effect. Batching,
overdraw and memory on a physical device are measured in Phase 19.

## Phase 18.3.2b — Orbital Energy normal gems

[GenerateOrbitalGems.cs](GenerateOrbitalGems.cs) bakes the six Treatment C
marks into copies of the Phase 11 Prismatic Energy artwork. Under
`Assets/Art/Tiles/PrismaticEnergy/`, `Normal/` contains the original inputs
and `Orbital/` contains the derived 512×512 sprites with the same filenames.
At this checkpoint, scenes and prefabs still reference the originals.
Independent review and technical acceptance of the artwork and import
are complete. Personal matching and final visual acceptance remain open.

The reviewed 18.3.1 symbol sheet `C-orbit.png` has SHA-256
`e9d321c2b9c0dd32cf3cddebf80bbfcee4d2438323bb79645c191b13e3df4293`.
The generator reconstructs its six 128×128 slots with 4×4 subpixel sampling
and 12 px internal margins. Each slot spans 245.76 px (48% of a cell).
For each axis the mapping is `(x + 0.5 − 256) × 128 / 245.76 + 63.5`.
Interpolation and source-over blending use premultiplied linear light.
The output is straight-alpha sRGB. Zero-coverage pixels retain their original
bytes. Alpha can increase within the mark. The outer silhouette is unchanged.

### Reproduce from the repository root

Run in PowerShell with a fresh output directory. The tool refuses to
overwrite an existing output folder. It uses only the six source PNGs.

```powershell
New-Item -ItemType Directory -Force -Path 'Builds\Validation\Phase18_3\step18_3_2b' | Out-Null
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$dir = 'Builds\Validation\Phase18_3\step18_3_2b'
& $compiler /nologo /optimize+ /r:System.Drawing.dll /out:$dir\GenerateOrbitalGems.exe Docs\Art\GenerateOrbitalGems.cs
if ($LASTEXITCODE -ne 0) { throw 'Compile failed' }
& "$dir\GenerateOrbitalGems.exe" Assets\Art\Tiles\PrismaticEnergy\Normal "$dir\verified-lf" | Tee-Object -FilePath "$dir\generation-lf.txt"
if ($LASTEXITCODE -ne 0) { throw 'Generation failed' }
```

Verified on Windows x64 with .NET Framework 4.8.10008, CLR 4.0.30319.42000,
Framework64 csc 14.8.10001.0, System.Drawing 4.0.0.0 and Windows GDI+
10.0.26100.10248. The generator SHA-256 is
`d9daa7dbd2ba6cfaa0db803e8211ca72c230d844d22cdf8b6310a6561a940072`.
The reviewed 18.3.2a copy (`12298d1b996f6a9c175e9c9580e38c87af25e73783ac7046fbc5205b73f70e3e`)
differs only in its final CRLF, normalized to LF per `.gitattributes`.

Independent processes on this machine produced identical files and decoded
pixels for both generator copies. PNG encoders and drawing libraries may
differ on other systems. Cross-machine reproducibility remains untested.
The independent CPython 3.12.10 decoder uses struct and zlib 1.3.1 with CRC
and row-filter checks. RGBA hashes cover unconverted RGBA8 samples, packed
left to right and top to bottom without headers. Purple retains the source
sRGB intent 0 and gAMA 45455. The other five outputs also carry these tags.

| Original PNG | File SHA-256 | Decoded RGBA SHA-256 |
|---|---|---|
| Red.png | `ab5de9add4e03db586295c42fa02a42360fb91f48c2c63cbbf17dcbcbb1839e2` | `e91b94f35ceec9d8417686f2ea504712979ebc83dee6c1d284dbaf8cbb7cc5d6` |
| Green.png | `63a35e7281f60226f23ca05dd558eb351bccdcf79c5885ad093b2e227fa73fce` | `ba40e4f5a14deeb68afb5b6a31509356ed5d336cf7987be54276490e556dac87` |
| Blue.png | `acb83c791ad9f83e1c9816689f159bb113f6a775845cfc664ea730c6f93f46d6` | `3cf9cafb0e98ee9a8f31363aa6052a2b06e01a367ff32bf9a3d008561f5d60ef` |
| Yellow.png | `bd945131777ee695c3bd7c774cfab2d3cceeeb04d6df6c000df76844ce1a92a6` | `306e27ea5a155043a1d2e39d1226a21b550c7e671fb3e3223ff783791ccc170f` |
| Purple.png | `c892b8f2e327e7432f2cf8ffdfa3a470964c6d9dfeb66151d0250fa174209f64` | `d83d2cd162d9034b61ea9ff24b1ede9912ff2ab8dd64ad573365e1302015ff53` |
| Orange.png | `4e5678f6759897d9a9dfb7e8a94bb1cb09d9691a3c3b0ab4b8e1164771591304` | `829112d650181f0a028893016b2fa66c6d015a9dbdce63fa815baa93bf613a80` |

| Derived PNG | Mark | File SHA-256 | Decoded RGBA SHA-256 |
|---|---|---|---|
| Red.png | Five-point star | `1c6e77e77f1f2f582f509ebac57b337c4a46ce4ae728bbc2d11cf79607ad8422` | `b477fb79bcc6b61eb9fc2fd522d8545599c8e7dbbb4b720a295bf5438e0a947a` |
| Green.png | Ringed planet | `414067567f4725378bed41628bf1ef35041c7959f77244ade07905dee31c7919` | `223c2ecc040ba7fcfd257a900010a6b4085c9e5923cf48c0dcbac1be74086e92` |
| Blue.png | Comet | `4da39fe5f4b82c443c2fc358aaed0136fab94871d2bad3738f993d1087447464` | `9a114a12f682ed6fa99a899d37f658d3809973e93e5bd2d00f7098549220d86c` |
| Yellow.png | Twin glints | `222683abd90d2f67d207b25cfe4f595d8e75abec6a15714c1fd6de49f4a2f967` | `2ab10f16089377413ff2aa5b537f338537f22050132d407d0e9dd791ce21ed2f` |
| Purple.png | Crescent | `35847a2e70d2eb8973d4905e837f216efd47d22af4985ed6c614e74c19b516bb` | `ee9ba1911fd12ed25955ae485452d11bdebe00f4aa9626b32bcb907ab56f8bae` |
| Orange.png | Energy bolt | `8d4e2a8e13b760e71c2c96dd63a0035ece75eb56d2297cac55a9755b4600bb42` | `15ecb3f8d11a50e8aac7aa6d8bc4d3950720091973d3b25e29d9814a5ccb932c` |

### Unity import and validation

Both sets use Sprite Single, Tight mesh, 512 PPU, centered pivot,
sRGB with Alpha Is Transparency, Clamp, NPOT None, ten mip levels with
zero bias and CPU readback off. Orbital uses Trilinear in place of Bilinear.
Each mesh matches the original vertices and triangles. The existing
explicit tile collider remains independent of the sprite physics shape.

With Android active, Unity 6000.5.10f1 resolves Automatic to RGBA32 for all
twelve textures. The Android override is off, so the default Uncompressed
setting applies even though the inactive Android row says Compressed.
The earlier ETC2 estimate was incorrect. Both sets report
`R8G8B8A8_SRGB`. Each set of six complete RGBA32 mip chains totals
8,388,600 bytes (about 8 MiB). The Editor's Very Low profile applies mip
limit 1, leaving about 2 MiB per set from 256×256 down. The Android project
default is Medium with limit 0. We expect no additional gameplay texture
storage only if the originals cease to be loaded and the same mip levels
are resident. Verify dependencies and residency in 18.3.2c.

Two exploratory GPU comparisons failed because the copy used mismatched
mip limits and the clone required readable textures. These were validation
tooling errors. The replacement used temporary GPU textures with the
source's active mip limit, copied the source mip chains and sampled both
sets with Trilinear filtering. All 96,456 outer-band samples matched across
the four sizes. The ignored `step18_3_2b/` folder retains both failed
attempts, `console-preserved.json`, `Filtered.cs` and `filtered.tsv`.

Local evidence under `Builds/Validation/Phase18_3/` includes
`step18_3_2a/verify.py`, `step18_3_2a/pixels.tsv` and
`step18_3_2b/` with the regenerated hashes, importer readback, offscreen
Editor samples and focused EditMode results. The previews show imported
textures. Gameplay and physical-device checks remain separate.

## Phase 18 — Gameplay space background

`Assets/Art/Backgrounds/GameplayBackground.png` is the single approved
720×1560 opaque sRGB background. It uses the B4-A Final Polish v3 Tall
composition across all screen shapes. Compact keeps the brighter violet
area created by the top-anchored crop. The broad blue wash and both sparse
star layers come from the frozen Tall CSS.

| Frozen source in `Builds/Validation/Phase18Step2/design_final/` | SHA-256 |
| --- | --- |
| `Galaxplode B4-A Final Polish.dc.html` (Tall and Compact) | `902ea9b617ab336b41e30319582dc05b3da6d24284de3083c450f3b5b0b1e9e6` |
| `RegularScreen.dc.html` (comparison) | `0c79a31ffe3d5a869bde972b2ace31e586ede4d792a7a6b46054e5cb30db900b` |
| `handoff/B4A_Visual_Spec.md` | `22e6eb72f997b4f6ed9a7620fe4721c42183c775fa1e93ac5177e5f9ae60bc1c` |

Run the standard-library generator from the repository root:

```powershell
python -I Docs/Art/GenerateSpaceBackground.py Assets/Art/Backgrounds/GameplayBackground.png
```

The original runs used Python 3.12.10 and zlib 1.3.1. ChatGPT independently
regenerated the approved PNG with Python 3.13.5, then repeated the byte-for-byte
verification from the supplied Step 9.1 ZIP. The gradient uses
`#131B54 → #0C1240 → #070A26` at 0%, 46% and 100%. The `#685CEB` glow
peaks at 24% at (50%, 9%) and the `#3860EB` wash peaks at 12% at
(50%, 60%). Star tiles are 360×420 and 610×530 design units with the
frozen offsets and opacities. Four-by-four subpixel sampling softens
star edges. A fixed coordinate hash adds the same ±0.5-level offset
to all three channels before 8-bit quantization.

Output SHA-256 is
`ec2608311510424aa4f4999f33e2ed56764e0faa67ecaf5557e6e87c246c00c6`
(455,747 bytes). Step 9.2 independently regenerated the imported PNG
byte for byte. The importer uses Default / 2D, sRGB, NPOT None, Clamp,
Bilinear, no alpha, no mipmaps, CPU readback or compression, and a
2048 maximum. The Android override imports the texture at 720×1560
RGBA32 (`R8G8B8A8_SRGB`), one mip level, 4.28 MiB of raw texel storage.
The 9.1 artwork comparisons and 9.2 integration captures are in
`Builds/Validation/Phase18Step2/step9_1/` and `step9_2/` (ignored).

## Phase 18.5 — Main Menu background

`Assets/Art/Backgrounds/MenuBackground.png` is the Main Menu illustration from the
human-approved Concept Revision B (2026-12-18). It is a 720×1560 opaque sRGB image:
- the navy-violet gradient with a soft light behind the title;
- nebulae, kept calm behind the buttons, over a seeded starfield;
- a ringed violet giant with a moon (top right), a teal world (left) and a warm dwarf
  (bottom right);
- a small distant spiral galaxy (top left);
- five faint glints and a gentle vignette.

No gameplay gem or other game art appears in it. The menu's `SpaceBackground` RawImage
shows it with the gameplay background's top-anchored cover fit, so the controls sit over
the calm centre on every screen shape. Gameplay keeps `GameplayBackground.png` unchanged.

[GenerateMenuBackground.cs](GenerateMenuBackground.cs) is a .NET 10 file-based app that
uses only the base class library. Run it from the repository root. The `--file` option
is needed because Unity's generated `.csproj` files sit in the root:

```powershell
dotnet run --file Docs/Art/GenerateMenuBackground.cs -- Assets/Art/Backgrounds/MenuBackground.png
```

Output SHA-256 is
`c431a2c9cd1dfdd7ee67a28246f7d08972dc007a7490979b751c0a8a144e5e83`
(957,917 bytes). The PNG is byte-identical to the approved concept image and to repeated
runs with SDK 10.0.401. The painting is deterministic. The PNG bytes also depend on the
runtime's zlib, so a different .NET version can produce the same pixels in a different
file.

The texture was created by duplicating the gameplay background's importer settings,
then replacing the pixels. The importer therefore matches exactly:
- Default / 2D, sRGB, NPOT None, Clamp, Bilinear, no alpha, no mipmaps, non-readable,
  2048 maximum;
- Android override RGBA32 (`R8G8B8A8_SRGB`): 4.28 MiB of raw texel storage, loaded with
  the scene.

`MenuBackgroundImportTests` checks both backgrounds. The concept history (Revision A with
gems, then Revision B) and the production captures are in
`Builds/Validation/Phase18_5/step5_visual_concept/` and `step5_visual_implementation/`
(ignored).

## Phase 18 — Shared gameplay button sprites

`GenerateHudSprites.py --buttons --tier compact|regular|tall` writes one tier
at a time under `Assets/Art/Hud/Buttons/`. Menu and Restart share the artwork.
Sources are the frozen B4-A Final Polish v3 export and handoff spec cited in
the Tall HUD section, and `RegularScreen.dc.html` (SHA-256
`0c79a31ffe3d5a869bde972b2ace31e586ede4d792a7a6b46054e5cb30db900b`).
The frozen correction in `Docs/Phases/PHASE18_EXECUTION.md` supersedes the
HTML preview's 8 u Compact and 10 u Tall press offsets. The face moves down
by the full lip height in every tier (10 / 12 / 12 u). The label stays over
the resting face throughout the press.

| Tier | Resting face + lip (u) | Radius (u) | Surface px / side slice px / max | Shadow px / side slice px / max |
| --- | --- | --- | --- | --- |
| Compact | 102 + 10 | 34 | 144×224 / 68 / 256 | 288×368 / 140 / 512 |
| Regular | 124 + 12 | 40 | 168×272 / 80 / 512 | 336×440 / 164 / 512 |
| Tall | 132 + 12 | 40 | 168×288 / 80 / 512 | 336×456 / 164 / 512 |

- Normal has gradient stops at 0%, 60%, 100% in `#2E3688 / #232A70 / #1D2360`, a 2 u `#96A5FF` border at 28%, a 2 u white inset highlight at 12% and a `#0A0E36` lip.
- Highlighted brightens the face stops by 10% in sRGB and uses `#AAB9FF` at 50% for the border. Selected will reuse Highlighted.
- Pressed keeps the lip base fixed and translates the normal face, stroke and highlight downward by exactly the lip height within the same PNG.
- Disabled uses provisional stops `#252A4B / #1F2341 / #1A1E38`, a 16% normal-colour stroke and a 5% white highlight. Its sign-off is under the actual modal dimmers in 8.3.
- The black 40% drop shadow uses the generator's CSS blur, with its body cut out. Compact uses y offset 12 u, blur 24 u and margin 36 u. Its sprite extends 36 u left/right, 24 above and 48 below the button. Regular and Tall use offset 14 u, blur 28 u and margin 42 u, extending 42 left/right, 28 above and 56 below. These extents are decorative.
- Generation is at 2 px/u. PNGs use horizontal slicing only, with independent left and right caps and zero top/bottom borders. Import as Single, Full Rect, centered, 200 PPU, NPOT None, sRGB, alpha from input, Alpha Is Transparency, bilinear, clamp, uncompressed, no mipmaps, CPU readback or physics shape. Android overrides to RGBA32 at the same maximum as default. The import tests verify source and imported dimensions.
- Offline sRGB previews are in `Builds/Validation/Phase18Step2/step8_1/design-widths.png` (340, 340, 360 u) and `minimum-220u.png` (all tiers at 220 u). Each shows actual horizontal slices composited with the corresponding shadow. The column headings identify the state. Unity label placement and Linear-space rendering are later checks.

| Button sprite | SHA-256 (PNG file) |
| --- | --- |
| Compact/Disabled | 0363fe5d0bbc36b54612c586cbd093c1ee23caf99a65a38d960ca30ae8619fe5 |
| Compact/Highlighted | 2b621ed6249c313547907469d56238d13bdc9b198d39dd51080ba61eb3d49f56 |
| Compact/Normal | 0c48d6d70a78316f4ea08e65ba308898317e7f16710fe4bd460ef72f8376bdc8 |
| Compact/Pressed | 8df6e65c553f3c389ae7dd30450b8760241c8c4d9135ff0821ad3c2351971f77 |
| Compact/Shadow | 2a3f738627d62f2d18d1183a50e874b595fde774cd13a40925965acda033d1c8 |
| Regular/Disabled | d5c06f1724bda228224ebc35a0d9ff4db384ce808baff54be55659c21a7904e5 |
| Regular/Highlighted | f64637185b34a857c5360140be9ea5711fa9d434b8b31eeb51fcaadbed27f639 |
| Regular/Normal | 7ce2baffa911ef1ab057611060557cac71eaac1f952571391ea6019249524a8e |
| Regular/Pressed | ad5d2bebc44b2bfc7d4c801f8664184b5d3a1855c86f75f76260ec5c0184e2d7 |
| Regular/Shadow | 378d934b145b00ee1e5a01291c924207606ad191bfdc6a37e482d3903910cda9 |
| Tall/Disabled | 5b8330704ab2cb6ba2fdb859805468ae301544f118fdfffdc852ab2be5a7571d |
| Tall/Highlighted | 77bf0eba0755f2794d0c2d06121cae9a24d516062d16b025157a41a761e175f0 |
| Tall/Normal | 624a2d6afaced7ff2b116b1ae41eddc671a71044ce2edde949dbd81b8b2ffbaf |
| Tall/Pressed | bd4e77fa2a00fca608172fd42fa5caf9f3c2a950c6e1b5189104a39366fee737 |
| Tall/Shadow | 5dca7a79d67fad6bc4a1925b4aa5eb6cd632ff82affd4b872ae3a5be33d3bc36 |

### Phase 18.5 — Primary Play button (Main Menu)

Generate with `python Docs/Art/GenerateHudSprites.py --buttons --tier regular --palette primary`.
This writes `Assets/Art/Hud/Buttons/Primary/`, the violet-magenta face from the approved
Concept Revision B. The four states use the Regular geometry, slicing and press shift, and
the same state rules; only the colours change. The Main Menu buttons have no Shadow child,
so there is no Primary shadow.

| State | Face stops (0% / 60% / 100%) | Stroke | Highlight |
| --- | --- | --- | --- |
| Normal | `#D65CFF / #A242EC / #8030E0` | `#F6C8FF` at 34% | white 16% |
| Highlighted | Normal brightened by 10% in sRGB, clamped | `#FCDEFF` at 55% | white 16% |
| Pressed | Normal, with the face moved down by the 12 u lip | as Normal | as Normal |
| Disabled | `#543A7A / #48306A / #3E2A5E` (provisional; Play is never disabled in use) | `#F6C8FF` at 16% | white 5% |

The lip is the deep violet `#200A4E`. In the concept the dark navy lip stayed under the
recoloured face. A violet lip keeps that depth and matches the face.

The importer settings were duplicated from the Regular sprites, so they match exactly.
`GameplayButtonSpriteImportTests` covers the four Primary sprites, which add 0.70 MiB of
RGBA32. The `--palette` option left all 15 existing button PNGs byte-identical.

| Button sprite | SHA-256 (PNG file) |
| --- | --- |
| Primary/Disabled | bc56fc92a7bc739142e217c905941af6151124857cc0053e1a81afa9d399aa33 |
| Primary/Highlighted | 2066b1a97a4c2e38f0004a8d0efe80365fafe3ecb182f27e04a18697db171c5a |
| Primary/Normal | d6e247a86de2c41338421c4e2eb0ce5462dd2555b8b0d4a68098ba490df77664 |
| Primary/Pressed | 9f9012e36941d3ab54464d23786ff2d27cf7c816014ff60e9030a80b53c3ef34 |

## Phase 18 — Tall HUD sprites

The eight sprites in `Assets/Art/Hud/Tall/` come from frame 1a of the approved
B4-A Final Polish v3 export, `Galaxplode B4-A Final Polish.dc.html` (SHA-256
`902ea9b617ab336b41e30319582dc05b3da6d24284de3083c450f3b5b0b1e9e6`), and
`handoff/B4A_Visual_Spec.md` §§1–4 (SHA-256
`22e6eb72f997b4f6ed9a7620fe4721c42183c775fa1e93ac5177e5f9ae60bc1c`).
Both sources are in the ignored `Builds/Validation/Phase18Step2/design_final/`.
Tall will use the existing `Regular/LevelRule.png` and original Prismatic Energy
gem sprites. The 224 u gem shadow uses a shared ellipse offset 10 u downward,
with a 16 u blur at 42% black. The fill uses Regular's baked 2 u inset highlight.

Generate with `python Docs/Art/GenerateHudSprites.py --tier tall`. Two independent
Python 3.12.10 runs produced identical PNGs. The generated Compact and Regular
files also matched all 14 existing PNGs and their recorded hashes. Use
`--out DIR` to regenerate outside Unity.

| File | Source and imported pixels | Slice border (left, bottom, right, top), px | Default / Android max | SHA-256 |
| --- | --- | --- | --- | --- |
| `HudShell.png` | 200×1400 | 96, 96, 96, 96 | 2048 | `2928d1f78ea9e884f46cb49f7222078fa6f8e5bf5b7251175b3ae08068a31c63` |
| `HudShellShadow.png` | 536×1736 | 264, 0, 264, 0 | 2048 | `c5610b6ca57d297135c45c7704a0064c42ead1a11f880a85be92b7b7d419e513` |
| `MissionWell.png` | 136×648 | 64, 64, 64, 64 | 1024 | `fd361cbbd853cb0bb534618757c840924da602d8f922b9cc90d96db47af2fb32` |
| `StatWell.png` | 136×352 | 64, 64, 64, 64 | 512 | `6787da4b6c3a3abc11d5e65019c8a05e2a67974960c251981ba458a8870cbd7f` |
| `GoalHalo.png` | 432×432 | 0, 0, 0, 0 | 512 | `702e2125573915a631548b305992c03c0d471adab1404b379788f7c356737623` |
| `GemShadow.png` | 448×448 | 0, 0, 0, 0 | 512 | `5bafc95e35ec0cf0fcc73daaf8b8101c061d45b21465b4077fd1c020f8bf75f7` |
| `GoalTrack.png` | 104×72 | 36, 0, 36, 0 | 128 | `8590fa115eae9c624d764a2574b334da311e4513f0b8f9dcbcc565cdaf2170b3` |
| `GoalFill.png` | 72×64 | 32, 0, 32, 0 | 128 | `efd2cc26def67f0f824b3fa1fef46d56b0c8a44969252eb99eee5b5defca52e1` |

**Import.** Sprite / Single, Full Rect, centered pivot, 200 PPU,
`NPOTScale.None`, input alpha with Alpha Is Transparency, sRGB, Bilinear,
Clamp, uncompressed, non-readable, mipmaps off and no fallback physics shape.
Android overrides each maximum from the table and uses uncompressed RGBA32.
Crunch is off. The live Android import preserves all eight source sizes and
slice borders. `TallHudSpriteImportTests` reuses the existing HUD importer
assertions to verify both the importer and the loaded sprite.

**Preview.** The ignored
`Builds/Validation/Phase18Step2/step7_1/tall-sprite-preview.png` shows the
1008 u shell with 60% fill above the 832 u shell with full fill. This is an
offline sRGB composition using the generated sprites, the Regular gold rules
and the original blue gem. Unity Linear-space blending, narrow fills and
runtime slicing are Step 7.4 checks.

## Phase 18 — Regular HUD sprites

The nine UI sprites in `Assets/Art/Hud/Regular/` come from the approved B4-A Final
Polish v3 [Phase 18 design record](../Phases/PHASE18_EXECUTION.md). The local
`RegularHUD.dc.html` component has SHA-256
`ec1ee301b1797523708db36b22efcb91ba3dd48bd86125eec80d28f80ce75287`.
`handoff/B4A_Visual_Spec.md` §9 has SHA-256
`22e6eb72f997b4f6ed9a7620fe4721c42183c775fa1e93ac5177e5f9ae60bc1c`.
The source uses original geometry, gradients and shadows. `GemShadow` is a shared
soft ellipse with an 8 u downward offset, 12 u blur and 42% black. The fill has
the baked 2 u inset highlight accepted in Step 6.4.

Generate with `python Docs/Art/GenerateHudSprites.py --tier regular`. Use
`--out DIR` for verification outside Unity. Two independent Python 3.12.10 runs
produced identical Regular files, which match the copies imported by Unity.
The default Compact tier also reproduced all five checked-in PNGs and their
recorded SHA-256 hashes. Generation remains standard-library only.

| File | Source and imported pixels | Slice border (left, bottom, right, top), px | Default / Android max | SHA-256 |
| --- | --- | --- | --- | --- |
| `HudShell.png` | 200×880 | 96, 96, 96, 96 | 1024 | `8553b8a4207c3d349bebb041a0b3d6fc59af9436a09f99a7ae9bc207cc683442` |
| `HudShellShadow.png` | 536×1216 | 264, 0, 264, 0 | 2048 | `f639401f45d37ae04b328edfc097ef3c50dfe4a4feb40640ebec016e2867910a` |
| `MissionWell.png` | 136×432 | 64, 64, 64, 64 | 512 | `61cd101b36170b0d6db2c3262ba024131ca422f0c4469046cb7e99f5257a8bfb` |
| `StatWell.png` | 136×192 | 64, 64, 64, 64 | 256 | `eb65fa046d82eac62e04a62abd4685fdc9d363f2530b350d9b5b4e287ca4cb2a` |
| `GoalHalo.png` | 320×320 | 0, 0, 0, 0 | 512 | `8aa8d22cd5bb6e00ee9cb1af907733a34c9d6d7b3f96c7d7fb53ca9696798613` |
| `GemShadow.png` | 352×352 | 0, 0, 0, 0 | 512 | `f170fd8ee29dc3e594108b2373a23e07f7a088835bdaf8b270e39d1e186de954` |
| `LevelRule.png` | 340×4 | 0, 0, 0, 0 | 512 | `d442d56293d303ba874a33f9bceb7607210bda3dea8231c02e307a064f7216a8` |
| `GoalTrack.png` | 88×56 | 28, 0, 28, 0 | 128 | `fe3b14e716dce6bbf2961b81cb5827ce0b03ffeb6835943fd718164d7bc95e62` |
| `GoalFill.png` | 56×48 | 24, 0, 24, 0 | 64 | `2cea2c7f36370f0aaf548ae97e992579815b21d5e12232bc5afada9d35e2d150` |

**Import.** Sprite / Single, Full Rect, centered pivot, 200 PPU,
`NPOTScale.None`, input alpha with Alpha Is Transparency, sRGB, no mipmaps,
non-readable, Bilinear, Clamp, and uncompressed. Android explicitly overrides
to uncompressed RGBA32. Crunch and fallback physics shapes are disabled.
`RegularHudSpriteImportTests` checks the PNG dimensions through the importer,
the loaded sprite and texture dimensions, and the shared UI importer settings.

**Placement and preview.** The shell shadow extends 84 u on each side, 56 u above
and 112 u below the shell. Center the 176 u gem shadow on the gem rect because the
8 u offset is baked in. Mirror the rule for the right side, with both bright ends
toward the level label. The track extends 2 u around the 24 u fill rect. Use a
PPU multiplier of 1 with the 100 reference PPU Canvas. The local sprite-only
`Builds/Validation/Phase18Step2/step6_1/regular-sprite-preview.png` previews
1008 u and 792 u shells with 60% and 100% fills. It uses offline sRGB compositing.
Unity Linear-space blending, sliced rendering and tiny fills are Step 6.4 checks.

## Phase 18 — Compact HUD sprites

The five UI sprites in `Assets/Art/Hud/Compact/` are generated by
[GenerateHudSprites.py](GenerateHudSprites.py), using only the Python standard library.
Their constants come from the human-approved B4-A Final Polish v3 Compact CSS in the
local design export `Builds/Validation/Phase18Step2/design_final/Galaxplode B4-A Final Polish.dc.html`
(ignored evidence; SHA-256 `902ea9b617ab336b41e30319582dc05b3da6d24284de3083c450f3b5b0b1e9e6`).
The frozen decisions and export corrections are in [the Phase 18 plan](../Phases/PHASE18_EXECUTION.md).
No preview gem crops, external art, fonts or new packages are used by this generator.

Run `python Docs/Art/GenerateHudSprites.py` from the repository root, or use `--out DIR`
for a comparison outside `Assets/`. Generation uses 2 pixels per Canvas unit and 4×4
anti-aliasing samples per pixel. Layers are composited in premultiplied sRGB, then
exported as straight-alpha RGBA PNGs. Blur uses a three-box approximation to a Gaussian;
this does not promise browser-identical rendering. The fill glow is omitted as approved.

| File | Source pixels | Slice border (left, bottom, right, top), pixels | SHA-256 |
| --- | --- | --- | --- |
| `HudShell.png` | 144×224 | 68, 68, 68, 68 | `e357d83190c1022afb9d8e8fe2c60d24c88f483d7f7f3f85659894b27ef94000` |
| `HudShellShadow.png` | 384×464 | 188, 0, 188, 0 | `d1ca991e7ea91f644f12c39f598905b83c3ca73d5e90b7e77d7bbd75c4f4a8b2` |
| `GoalHalo.png` | 160×160 | 0, 0, 0, 0 | `c0eebb399e63813e7059e45dadc71b3d61546a256d26273cd2d765985746c4d6` |
| `GoalTrack.png` | 68×36 | 18, 0, 18, 0 | `d7a3a32e6c246ad11a219301940990204a5de7c6f665394d1c3a7dc66ca2b5e1` |
| `GoalFill.png` | 36×28 | 14, 0, 14, 0 | `61010ea3c770a5fca367f4a4fc178c295b1347c4f6d1abdc1ee97b279577f7fc` |

**Reproducibility:** on 2026-11-27, generation into `Assets/` with Python 3.12.10
matched every PNG in both prior `run1/` and `run2/` evidence sets byte for byte. The
`run1/` hash comparison was performed before requesting Unity import. These are PNG
file hashes, independent of Unity's generated `.meta` GUIDs.

**Import:** Sprite / Single, Full Rect, centered pivot, 200 PPU, `NPOTScale.None`,
input alpha with Alpha Is Transparency, sRGB, no mipmaps, non-readable, Bilinear,
Clamp, uncompressed, maximum 512. Android explicitly overrides to RGBA32, maximum
512, uncompressed. Crunch and fallback physics shapes are disabled. At the Canvas's
reference PPU of 100 this preserves 2 source pixels per Canvas unit. The folder and
PNG `.meta` files retain the imported settings; `CompactHudSpriteImportTests` checks
both settings and the actual imported dimensions, pivot, borders and physics shape count.

**Placement and visual gate (5.5):** the shadow rect extends the shell by 60 u on
each side, 42 u above and 78 u below; the track extends the 14 u bar by 2 u on every
side, and the fill sits inside that bar. Shadow, track and fill are for fixed-height
Compact use. Unity's Linear-space blending can differ from the sRGB previews;
stretched seams, edge appearance and very small fill fractions still need the 5.5
visual review. Import alone does not bind these sprites to the scene.

**Compact consumer (18.2 Step 5.5):** `Assets/Prefabs/CompactHud.prefab` uses the shell,
shadow, track and fill as sliced Images with `pixelsPerUnitMultiplier = 1`, preserving
the source-to-Canvas border sizes above. The halo is a simple 80 u Image around the
original 72 u goal gem. All decorative Images and TMP texts have raycast targets off.
The shell stays 112 u tall; only its contents scale below the 722 u layout minimum.
Actual-resolution Linear-space captures, short-screen shadow overlap and zero / 1/30 /
half / complete fills were inspected in `Builds/Validation/Phase18Step2/step5_5/`;
the base appearance and geometry have human approval. The approved MOVES-only
character-spacing refinement (10 to 5) and settled-button recaptures are recorded in
`step5_5/review-corrections/`, independently reviewed and approved by Claude.
No source sprites or font assets were changed by the consumer step.

## Phase 18 — Fredoka font (gameplay HUDs and controls, Main Menu, Confirmation and Outcome screens)

**Fredoka** by Milena Brandão and Hafontia, "Copyright 2016 The Fredoka Project Authors (https://github.com/hafontia/Fredoka-One)", licensed under the **SIL Open Font License 1.1** with no Reserved Font Name. The licence is kept beside the fonts as `Assets/Fonts/Fredoka/OFL.txt`.

| Item | Value |
| --- | --- |
| Official source | [google/fonts](https://github.com/google/fonts) `ofl/fredoka/`, commit `a60a77e14f28abd4ef243a1b5dfc48df0cec5205` |
| Variable source `Fredoka[wdth,wght].ttf` | SHA-256 `2ba02e68b152868aef9ba28e24b3648c7d457fe6f25c761f2c2c53fb61a73fc8` (not stored in the repository) |
| `OFL.txt` | SHA-256 `5c9e7eee5c6b25f4b05b8d53b2e470ea4962f9ced742d044a98f7d95d1375bab` (the LF file as published and as committed; a Windows checkout with `core.autocrlf` may write it with CRLF) |
| Tool | fontTools 4.68.0 (pure-Python wheel, hash-pinned in [requirements-fonts.txt](requirements-fonts.txt)), installed in a virtual environment outside the repository |
| `Fredoka-Medium.ttf` | wght 500, wdth 100 (the font's own Medium instance); SHA-256 `b35d81b4161a69d875971fbf9367bdc73ce0368cd3446fce476dd5ee4a522f81` |
| `Fredoka-SemiBold.ttf` | wght 600, wdth 100 (the font's own SemiBold instance); SHA-256 `2663f28819e41dab4dc7c62dd7526982a024ba443dd3fc87535d955cf44e4cce` |

TextMeshPro reads only a variable font's default instance, which for Fredoka is Light (300), so [GenerateFredokaStatic.py](GenerateFredokaStatic.py) cuts the two static weights. It downloads the pinned files, checks their hashes and keeps the source's timestamps, so every run is byte-identical (verified three times, once in a fresh hash-checked environment). The static cuts are Modified Versions under the OFL: they keep the copyright and licence fields in their name table and stay under the OFL. Their outlines still overlap where the variable font's do; the font assets use SDFAA, which renders from an anti-aliased bitmap, so overlaps do not create artefacts.

**TextMeshPro font assets** (`Assets/Fonts/Fredoka/Fredoka-Medium SDF.asset`, `Fredoka-SemiBold SDF.asset`): Static atlas, SDFAA (the unhinted variant, the usual choice for text drawn at many sizes; LiberationSans uses the hinted one), sampling 90, padding 9, 1024 × 1024, one non-readable Alpha8 atlas texture like LiberationSans SDF, and the same `TextMeshPro/Mobile/Distance Field` shader. Characters: ASCII 32–126 plus U+00B7 "·", added to each asset before it was switched to Static. Fallback: the existing LiberationSans SDF, which is also Static; no further fallback or localisation is planned. (LiberationSans SDF's own fallback list continues to TextMeshPro's pre-existing Dynamic `LiberationSans SDF - Fallback`, committed empty; HUD text never reaches it because every HUD character is in the Fredoka assets' own tables, which `FredokaFontAssetTests` checks without fallbacks.) The underlay material for the goal count is added in the HUD step that uses it.

**Main Menu title material (Phase 18.5).** `Fredoka-SemiBold Title.mat` is a material
preset copied from the SemiBold font material, so it keeps the same shader and atlas. It
adds:
- a `#221668` outline of width 0.5, with Face Dilate 0.5 so the outline sits fully outside
  the glyph;
- a centred soft underlay halo, `#8296FF` at 75%, with dilate 1 and softness 1.

TMP rescales these values to fit the atlas's 9 px distance range (padding 8.83). The
concept's wide glow cannot be reproduced with this atlas. The halo is therefore tighter,
which is the softening the human asked for.

The Title component adds a vertex gradient from white to `#D6C4FF`, multiplied by its
existing colour, and 10 u side margins. The margins keep the padded glyph quads inside the
title box. At the 700 u SafeArea the title auto-sizes to 89.1 u instead of 92.15 u, and it
stays at 96 u elsewhere.

**Distribution notice (release gate, 18.5):** whether the TTF files or only the generated atlases end up in the Android package is checked on the real AAB, not assumed. If font data is packaged, the copyright notice and OFL must accompany the distribution before shipping; an optional README acknowledgement can wait for Phase 23.

## Phase 17 — Galaxplode app icon and store graphics

Design **A**, chosen by the human on 2026-11-20 from three rendered candidates: the **Spectrum Core** special gem with a soft warm glow on a navy space background. It is composed only from project-owned inputs:

- `Assets/Art/Tiles/PrismaticEnergy/Specials/SpectrumCore.png` (Phase 11 Prismatic Energy art, provenance below), resized only;
- the background colours sampled from the game itself: Main Menu navy RGB (22, 34, 61) and gameplay blue RGB (49, 76, 120);
- a procedural star field with fixed seeds;
- the title text in `Assets/TextMesh Pro/Fonts/LiberationSans.ttf` (SIL Open Font License; licence file beside the font).

No image-generation service, stock asset or other game's listing was used. Source of truth: [GenerateAppIcon.py](GenerateAppIcon.py), run from the repository root with **Pillow 11.3.0** installed outside the repository; running it twice gives byte-identical files.

| Output | Spec | Where |
| --- | --- | --- |
| Play Store icon | 512 × 512, fully opaque 32-bit PNG, full square (Google applies the mask) | `Docs/Art/Store/PlayStoreIcon-512.png` |
| Feature graphic | 1024 × 500, 24-bit PNG without alpha | `Docs/Art/Store/FeatureGraphic-1024x500.png` |
| Android adaptive background / foreground | 432 × 432 (108 dp at xxxhdpi); artwork inside the 66 dp (264 px) safe zone | generated into `Assets/Art/AppIcon/` in Release C step C3 |

The store graphics live outside `Assets/` so Unity does not import them. The listing icon and the launcher icon are separate exports of the same design, as Google treats them as separate assets. No legacy or round launcher PNGs are exported: the minimum Android version is 8.0 (API 26), where launchers use the adaptive icon, and Unity 6 marks the Legacy and Round Android icon kinds obsolete.

### Play Store screenshots (Phase 17 Step 14)

Four real captures of Release C `0.1.0 (4)`, installed from Play on the owner's Samsung Galaxy S23 (1080 × 2340) on 2026-11-21, taken with `adb exec-out screencap`. Gameplay was played on the device (guarded one-move-at-a-time input; every special gem shown was created by real matches). Nothing was drawn, composited or retouched.

[PadStoreScreenshot.py](PadStoreScreenshot.py) turns each capture into **1350 × 2400 (exactly 9:16)**: the capture is pasted unchanged at (135, 30) and only a border is added by extending its own edge pixels. As a heuristic it refuses an image whose edges contain short colour runs; this cannot guarantee that no UI touches an edge, so each output was also inspected visually. No scaling or cropping, so every game pixel is identical to the capture (verified for all four).

| Order | File | Shows | Raw capture SHA-256 (prefix) |
| --- | --- | --- | --- |
| 1 | `Store/Screenshots/01-SpecialGems.png` | Level 6 mid-play, 29/30: Beam Crystals and Wisps on the board | `44e5a281ad2d1750` |
| 2 | `Store/Screenshots/02-LevelStart.png` | Level 6 at the start, 0/30 | `00b054d5ab3b642f` |
| 3 | `Store/Screenshots/03-AllLevelsComplete.png` | Final result card after Level 6 (known undimmed top strip, `Docs/KnownIssues/OutcomeDimSafeArea.md`) | `5a0e20fa726597c7` |
| 4 | `Store/Screenshots/04-MainMenu.png` | Main Menu with the GALAXPLODE title | `91fd2a85ca1d7ddd` |

Raw captures stay ignored under `Builds/Validation/Phase17ReleaseC/`.

Play AI asset declaration (human, 2026-11-21): the Play icon, the feature graphic and all four screenshots are labelled AI-generated in the listing, because they show or are built from the AI-assisted Phase 11 tile art. The composition and captures themselves involve no image generation.

## Phase 18.2 — Board panel

`Assets/Art/Board/BoardPanel.png` is the approved Step 10.1 sRGB revision of the shared panel. The generator blends the shell, checker, underlays, border, shadow and halo internally in sRGB and writes a straight-alpha PNG. Unity decodes the sRGB texture and blends the completed panel over the scene in Linear color space.

The 1368×1368 canvas is centered at (684, 684). At 120 pixels per unit, the 960×960 px checker covers eight cells and the 1008×1008 px shell covers 8.4 cells. Each shell edge adds 24 px beyond the checker. The post-bake transparent guard is 94 px on the left, top and right and 85 px on the bottom. The original linear bake and both frozen-style preview references remain in the ignored `Builds/Validation/Phase18Step2/step10_1/` folder.

Run `python -I Docs/Art/GenerateBoardPanel.py Builds/Validation/Phase18Step2/step10_2/regenerated.png` from the repository root. Step 10.2 reproduced and imported the approved file byte for byte using CPython 3.12.10 x64 and zlib 1.3.1.

| File | SHA-256 |
| --- | --- |
| Imported BoardPanel.png | `8e8cbedbd139c9b59c83dd5497627f185cc9570fbcbb63194acec8a7cbdc8f2f` |
| [GenerateBoardPanel.py](GenerateBoardPanel.py) | `43545d690211f2ce1ab5d4b212e395e80e343d44581627cbf61058db3efaeec2` |
| [GenerateHudSprites.py](GenerateHudSprites.py), shared blur | `03f811e5801da5a689f3d863f89f65424d8efb87b44d37b255bcfc2fbc51f171` |
| Frozen B4-A Final Polish v3 HTML | `902ea9b617ab336b41e30319582dc05b3da6d24284de3083c450f3b5b0b1e9e6` |
| Frozen RegularScreen HTML | `0c79a31ffe3d5a869bde972b2ace31e586ede4d792a7a6b46054e5cb30db900b` |
| Frozen B4-A visual spec | `22e6eb72f997b4f6ed9a7620fe4721c42183c775fa1e93ac5177e5f9ae60bc1c` |

Unity imports it as a Single Sprite with a Full Rect mesh, centered pivot, 120 PPU, sRGB, NPOT None, Clamp and Bilinear. Android overrides the format to uncompressed RGBA32 with a 2048 px maximum. The Android-target Editor readback reported 1368×1368, RGBA32 (`R8G8B8A8_SRGB`), one mip level, no CPU readback and zero fallback physics shapes. The raw texture payload is 7,485,696 bytes (7.14 MiB).

## Phase 15 — Selection highlight

`Assets/Art/Tiles/PrismaticEnergy/SelectionHighlight.png` is original geometric artwork made for this project. It uses no reference images, external artwork or third-party assets. Its reproducible source is [GenerateSelectionHighlight.py](GenerateSelectionHighlight.py), using only Python's standard library; run `python Docs/Art/GenerateSelectionHighlight.py` from the repository root.

The 512×512 RGBA canvas is transparent except for four mirrored L-shaped corner brackets. Each arm is 90 px long with a 22 px overall stroke (4.30% of a cell), comprising a 14 px white core and a 4 px dark border on each side (RGB 24, 29, 39). The 10 px outer inset gives a 492×492 px visible extent: 0.9609375 world units at 512 PPU. The generator writes lossless PNG data directly; no image generation service or reference sheet is involved.

Import: Sprite / Single, centred pivot, Full Rect mesh, 512 PPU, alpha transparency on, bilinear filtering, mipmaps on, no default compression. Android explicitly uses uncompressed RGBA32 at a maximum size of 512. `Tile.prefab` displays it through an inactive-by-default child SpriteRenderer on the tile's sorting layer at order 1; the normal renderer stays at order 0. It has no collider or script and selection never changes the tile root's scale or colour.

Visual acceptance remains provisional: Editor review covers production tiles at 32, 48, 64 and 120 px per cell; physical S23 readability and touch approval belong to the later device steps. This asset does not establish final device approval.

Step 8 review noted that Nova Gem's permanent gold corner brackets resemble the selection cue. Keep the approved artwork for now; explicitly compare selected and unselected Nova Gems during the Step 10 human S23 review, checking whether an unselected Nova reads as selected and whether the two bracket sets are confusing. Reconsider the cue shape only if that review identifies a readability problem.

## Phase 18.3.3 — Selection underlay

[GenerateSelectionUnderlay.py](GenerateSelectionUnderlay.py) reuses the rounded
mask, 4×4 coverage sampling and PNG writer in [GenerateHudSprites.py](GenerateHudSprites.py).
The geometry comes from the tint-only Phase 18.3.1 study. No external artwork is needed.
Run from the repository root with Python's standard library.

```text
python -B Docs/Art/GenerateSelectionUnderlay.py Assets/Art/Tiles/PrismaticEnergy/SelectionUnderlay.png
```

The 120×120 px transparent canvas represents one cell. A 4 px inset on each
side leaves a 112×112 px rounded rectangle with a 22 px radius. Its straight
sRGB color is `#C8D7FF`, with 13% opacity quantized to 33/255 before edge
coverage. Two independent runs on Windows with Python 3.12.10 and zlib 1.3.1
produced identical bytes.

| SHA-256 input or output | Digest |
|---|---|
| GenerateSelectionUnderlay.py (LF) | `46177a8797f0476598ced237ac12189dd0aab066699241a8c426532aa70d1c05` |
| GenerateHudSprites.py (CRLF checkout) | `03f811e5801da5a689f3d863f89f65424d8efb87b44d37b255bcfc2fbc51f171` |
| GenerateHudSprites.py (LF) | `297bf356b7cfae48a1e9d8b7695876fa4aae0c44d15405b0738844f0d033111f` |
| SelectionUnderlay.png | `f4da2fa90f83c9c3e1c1f864332f84aa9b6c727feb4878c4983f0d33ea24f155` |

Unity imports a centered Single sprite, Full Rect at 120 PPU, with sRGB,
Alpha Is Transparency, Clamp, Bilinear and NPOT None. Mipmaps, CPU readback
and fallback physics shapes are off. Android uses uncompressed RGBA32 with
a 128 px maximum. The single shared texture holds 56.25 KiB of raw pixels.

In `Tile.prefab`, the existing inactive `SelectionHighlight` controls its
`SelectionUnderlay` child. The underlay reuses the panel's Sprite-Unlit-Default
material at order −1, between the panel (−10) and gem (0). The white
brackets remain at +1. Only the selected cell shows the tint. Every tile
still adds one GameObject, Transform and SpriteRenderer. Phase 19 should
measure refill creation and destruction, inactive component memory and
selected-state rendering cost.

## Phase 11 — Prismatic Energy tile art

Custom AI-assisted artwork created specifically for this project from an original visual direction ("Prismatic Energy"). It is not copied from Royal Match or any other game.

Imported in Phase 11 Step 1 (2026-10-21) from an asset package prepared outside the repository. Files were copied byte-for-byte (verified by SHA-256); no edits were made during import.

Post-import cleanup (Phase 11, after Step 2): two crops contained visible fragments of neighbouring icons from the source sheet, which showed on the board. Those detached islands were erased (made fully transparent); every other pixel is unchanged, verified by comparison:

- `Normal/Green.png` — one 1,332 px fragment at the bottom-left removed;
- `Specials/BeamCrystal_V.png` — two fragments (841 px and 72 px) along the top edge removed.

These two files therefore differ from the external staging package; the repository copies are now the source of truth.

Step 3 readability fix: `Normal/Green.png` was visibly smaller and off-center on the board. Its visible body (alpha ≥ 128) measured 383 × 379 px centered at (275, 241), while the other five gems have a median of 421 × 420 px centered at (255, 254.5). The green shape was uniformly scaled by about 1.10 (bicubic on premultiplied alpha, so edges get no fringes) and re-centered; it now measures 422 × 418 px at (255.5, 254.5). The canvas stays 512 × 512 and the `.meta` file is unchanged. Invisible alpha-1 specks around the shape were dropped in the same pass.

Beam Crystal thickness fix (after Step 7b): both Beam Crystals read as a thin sliver at board size. Their opaque area (alpha ≥ 128) covered about 20% of the canvas (H 426 × 209 px, V 160 × 409 px), against about 60% for the gems. Each body was stretched 1.45× across its beam only, around the canvas centre (bilinear on premultiplied alpha), so its length is unchanged; `BeamCrystal_V.png` was also moved by whole pixels (−3, −8) to sit centred. They now measure H 426 × 303 px and V 232 × 409 px, centred at (255.5, 255–256), and cover about 29% each, close to the Wisp (28%) and still clearly directional. The outline is about 1.45× thicker across the beam, which is invisible at board size. The canvas, `.meta` files, import settings, prefab, collider and code are unchanged. Checked beside all gems and specials at 32, 48 and 64 px cells, and with the row/column effect feedback at 60 fps.

Purple spot cleanup (2026-10-25): a targeted image edit removed the round white blotches in the upper-left facet and cleaned stray edge debris while retaining the purple gem's faceted appearance and bright edge highlights. The built-in image generation tool produced the edit; its output was downsampled to the existing 512 × 512 transparent RGBA canvas. The existing `.meta`, sprite references, PPU, prefab, collider and gameplay code are unchanged.

### Runtime sprites

`Assets/Art/Tiles/PrismaticEnergy/`

| File | Used for (Presentation only) |
| --- | --- |
| `Normal/Red.png` | `TileType.Red` |
| `Normal/Green.png` | `TileType.Green` |
| `Normal/Blue.png` | `TileType.Blue` |
| `Normal/Yellow.png` | `TileType.Yellow` |
| `Normal/Purple.png` | `TileType.Purple` |
| `Normal/Orange.png` | `TileType.Orange` |
| `Specials/BeamCrystal_H.png` | `TileType.HorizontalRocket` (Beam Crystal) |
| `Specials/BeamCrystal_V.png` | `TileType.VerticalRocket` (Beam Crystal) |
| `Specials/Wisp.png` | `TileType.Propeller` (Wisp) |
| `Specials/NovaGem.png` | `TileType.TNT` (Nova Gem) |
| `Specials/SpectrumCore.png` | `TileType.LightBall` (Spectrum Core) |

The player-facing names are design vocabulary only; Core `TileType` names are unchanged.

Source facts (checked at import):

- 512 × 512 RGBA PNG, fully transparent corners;
- content fills about 84% of the canvas (roughly 41 px margin), consistently across files;
- gem bodies use alpha 250–253 rather than 255 (a background-removal residue, not visible at runtime);
- `Wisp.png` has a few near-invisible (alpha 1) pixels around the shape.

Unity import settings:

```text
Texture Type: Sprite (2D and UI)
Sprite Mode: Single
Pixels Per Unit: 512   (one sprite = one 1×1 board tile)
Alpha Is Transparency: on
Generate Mip Maps: on   (changed in Step 3; see below)
Filter Mode: Bilinear
Compression: None (no platform overrides)
```

Step 1 started with mip maps off. Step 3 measured a concrete reason to enable them: sliding a tile by 1/8 of a screen pixel at 32 px cells made single screen pixels jump by 35–46% of full brightness on normal gems and 66–85% on specials (shimmer). With mip maps on, the worst jump is 12–21%, close to the ideal ~12.5% for smooth sub-pixel motion. Trade-off: still images look slightly softer at 32 px cells, while the default board size (about 57 px cells) stays sharp; memory grows by a third (about 11 MB → 15 MB for all 11 uncompressed sprites). Mip Map Bias was tried as a sharpness compromise but has no effect in this project's Direct3D 12 + URP setup, so it stays at 0.

Note on the `.meta` files: Unity first imported the PNGs in its default `Multiple` sprite mode and auto-sliced some of them (for example `Green_0`…`Green_3`, `BeamCrystal_V_0`…`_2`). Those slice entries remain in the `.meta` files but are ignored in `Single` mode: each file produces exactly one full 512 × 512 sprite. They were left in place rather than churning the main sprite's internal ID with an importer rewrite.

### Concept / reference

`Docs/Art/Concepts/Phase11-Prismatic-Energy-Concept.png` — the source asset sheet (2172 × 724) the runtime sprites were cropped from. Kept under `Docs` so Unity does not import it as a game texture.
