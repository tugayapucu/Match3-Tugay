# Galaxplode release ledger

**Current status (recorded 2026-12-24):** Release E **0.2.0 (6)** has passed Google Play review and is published to **Closed testing**, as confirmed by the owner. It is not in Production. What was confirmed, inspected and left open is in the [last section](#release-e---published-to-closed-testing-recorded-2026-12-24). The paragraph below is the history up to the Release E build.

Release B **0.1.0 (3)** is available to owner-only Internal testers (rolled out 2026-11-19), replacing code 2. The S23 updated in place through Play with app data retained; Privacy link, offline behavior and gameplay verified (Step 12). Automatic protection detail page: telemetry control not shown (2026-11-19). Step 13 App content saved (10 of 11 setup tasks; store listing is Step 14) and Closed countries set; nothing sent for review. Release C **0.1.0 (4)** (Galaxplode icon and menu title) was delivered by Play to the owner's S23 on 2026-11-21 as an in-place update and passed the icon, title, progression, swap and Privacy checks (S23 result approved in review); Console shows `4 (0.1.0)` **Available to internal testers** (last updated Nov 21 5:27 PM, not reviewed, 13,293 devices). Code-4 readbacks complete (Supports 16 KB; Automatic protection unchanged, telemetry control not shown). Step 14 en-US listing and graphics saved (AI label declared); Google Play Games on PC opted out (2026-11-21); Step 16: Closed release `4 (0.1.0)` **submitted while recruiting and published** (Submission 1, 15 changes; submitted Nov 22 12:14 PM, published 12:22 PM); 1 tester invited and opted in; app name now Galaxplode; Phase 17 clock **not started** (needs 12). Phase 18.4.4 (2026-12-17): privacy policy revised for the persisted sound setting and **published live, effective 2026-12-17** (website `4bb226a`, verified 7,466 bytes); Data safety change not expected, provisional until the code-5 artifact checks (section at the end). Release D **0.1.1 (5)** (2026-12-19): code 5 confirmed unused by the human in Play Console; version commit `7a7ad9c` on the pushed, regression-tested baseline. The first signed AAB (`f9233dec...`) is **superseded and NOT FOR UPLOAD** because the Fredoka licence was not packaged; licence commit `6779779` fixed that, and **Revision 2** (`85319464...`) passed all local checks and was the sole upload candidate (dated sections below). **Play state before Release E was published (human Console readback, recorded 2026-12-24):** Release D **0.1.1 (5)** is active on **Internal testing** at full rollout, and Release C **0.1.0 (4)** is active on **Closed testing - Alpha**. Codes 1-5 are consumed. Release E **0.2.0 (6)** (2026-12-24) is **built, signed, locally verified and accepted by the human**; it had not been uploaded when this was written. The privacy policy covering its separate Music setting is **live, effective 2026-12-24** (sections at the end).

## Approved identity and open Console checks

- Galaxplode / **Atik Gameworks** (public Play developer identity); package `com.tugaykapucu.match3`; English (United States); free, no ads initially.
- From Step 12: Claude implements; ChatGPT reviews and advises; Codex is an optional reviewer for critical issues; the human owns secrets, irreversible operations and Play Console decisions. (Steps 3-11: Codex implemented, Claude reviewed.)
- Step 9 evidence reviewed; installer checks on, anti-tamper/telemetry controls not shown. Step 10 contact approved; see live policy; human chose **tugaykapucu.com** hosting. PC absent from Form factors at Step 8; found opted-in and opted out in Step 14; trader readback **Non-trader**.

## Upload certificate — human-verified Step 3

- PKCS12, alias `upload`, RSA 4096, SHA256withRSA, certificate `CN=Atik Games`.
- Created November 13, 2026; **valid until March 31, 2054, 20:37:52 TRT**.
- Public upload-certificate SHA-256: `50:85:36:9B:8C:ED:D8:6F:33:53:01:B6:2F:E5:28:E2:02:FD:C8:13:CD:C0:F9:C2:C3:F2:5E:E5:6A:8F:54:17`.
- Human verified the primary outside the repository/synced folders, a USB backup with matching file hashes that opened successfully, and separate password-manager storage. This is the upload certificate, not the later Play app-signing certificate.

## Step 4 — reviewed 2026-11-14

Commit: `df773ab9cd5e7b2c98cef4cf0b899ac1e00e192f` — Configure Galaxplode Android test release.

- Applied Galaxplode / Atik Games, version `0.1.0`, target API 36 and Diagnostics off. Package, code 1 and minimum API 26 were preserved. Tracked settings changed only the four approved PlayerSettings values and the Diagnostics flag.
- Android active; IL2CPP Release, ARM64, portrait, Minimal stripping, Vulkan/OpenGLES3, quality, Internet Access Auto, Back opt-out and the 60 FPS policy unchanged. Local profile: AAB, Public symbols `IncludeInBundle`, Development/Script Debugging/Export Project off.
- Android Diagnostics default/effective getters returned false; override `ProjectSettings (2)` inherited the disabled default. **Settings-only evidence**, without an artifact marker or claim about uploads.
- Validation: 11 invariant checks, 29 focused EditMode tests and 16 real-scene PlayMode tests passed. The initial 1086×607 landscape run had five failures; all passed at 1080×1920 portrait. See [the Game view dependency](../KnownIssues/SceneTestsGameViewDependency.md).
- Nine known URP `TraceVirtualOffset` precision import warnings were recorded. Final scene-test Console contained the declared camera warning and framework messages, with no unexpected project errors. SampleScene was clean; Play Mode stopped; signing fields were off/empty. No build occurred in Step 4.

## Step 5 — reviewed 2026-11-14

| Check | Result |
| --- | --- |
| Clean source | Exact `df773ab` commit above; no copied Library or embedded MCP package; Android import succeeded |
| Unity / target / test view | 6000.5.10f1 / Android / **1080×1920 portrait**, verified before real-scene tests |
| MCP resolution | Git v10.0.0 at `d49ae2953580f3481beb1e084a1da2682f0b5610` |
| MCP comparison | **699 files each, byte-identical**, including `package.json`; no missing/extra files, excluding VCS/build/cache directories |
| MCP normalized tree SHA-256 | `09d5b4fbf2699b97106f5fadc91380305537942d58eb8f4aa9b0b9e9c77b4d70` in both copies |
| Full EditMode | **632 passed, 0 failed, 0 skipped**, 7.13 s |
| Full PlayMode | **344 passed, 0 failed, 3 explicit skips**, 102.89 s |
| APK build | **Succeeded**, 0 errors, 249.36 s; non-development IL2CPP Release / ARM64 |
| APK | `Builds/Android/Phase17Step5/Galaxplode-Phase17-Step5-df773ab.apk`; **39,881,181 bytes** (38.03 MiB) |
| APK SHA-256 | `7636003303b343118007fd81fb16052ad2dbc8e135ca82f8d18ef14fdcfc0acf` |
| Public symbols ZIP | `Builds/Android/Phase17Step5/Galaxplode-Phase17-Step5-df773ab-0.1.0-v1-IL2CPP.symbols.zip`; 21,209,486 bytes |
| Symbols SHA-256 | `d4670ee7eeeb761d8d15600494c80a31c7bd058b76dc5edae4119e371702073d` |
| Signature | `apksigner verify` passed; `CN=Android Debug`, not the upload key; certificate SHA-256 `c96823360f47a45217a2e94a30c7a206c4b3a2dd4930704edfb5efdf74b93dd1` |
| APK manifest / native code | Galaxplode, `com.tugaykapucu.match3`, `0.1.0 (1)`, SDK 26/36/36, portrait, seven arm64-v8a libraries, not marked debuggable, effective Back opt-out false |
| APK permissions | `INTERNET` and the app's dynamic-receiver permission present; `ACCESS_LOCAL_NETWORK` absent |
| Reopened-Editor check | Approved release settings intact; AAB/Public embedded symbols restored; Diagnostics off with inherited override 2; signing off/empty; preloaded assets empty; 1080×1920; clean SampleScene; Editor idle; zero Console errors/warnings |

- The three PlayMode skips were only `FrameRateTimingTests.Animations_AtReal30Fps`, `Animations_AtReal60Fps` and `Animations_AtReal120Fps` (`Skipped:Explicit`). Both full suites passed before any AAB; no test code changed.
- This APK used AAB off and Public symbols ZIP; Development, Script Debugging and Export Project stayed off. The upload key was untouched. APK/symbol copies were hash-verified in ignored `Builds/` folders. The BuildReport's 891,218,762-byte aggregate includes generated/support files and is not the APK size.
- The build's **1,527 warnings** comprise 1,108 obsolete PVRTC, 414 shader, one disabled-runtime-Pipeline, one splash-logo compression fallback and three TextMeshPro C++-file messages. No C# compiler warnings occurred. The nine distinct known `TraceVirtualOffset` D3D11 messages appeared twice (18 log lines); other warnings were classified separately. No settings were changed to silence them.
- The reviewed four build-noise files and clone-only `.mcp.json` rewrite were restored with the clone Editor closed; reopening verified the result. Only the expected MCP lockfile delta remained: embedded source became Git plus its hash, with unchanged dependencies and other package entries. The developer workspace's embedded copy and lockfile were left unchanged; normalization remains a separate decision.
- The APK includes `MCPForUnity.Runtime.dll` and `Unity.Pipeline.Attributes.dll`, without the runtime Pipeline server or startup records for those packages. **Step 9 finding:** Diagnostics was configured off and `INTERNET` remained; disabling it did not remove the permission. No direct networking API uses were found in the project's C# scripts or MCP's eight Runtime C# files. Engine modules and packages are the next investigation focus. These observations do not settle runtime collection, and the unbuilt release AAB's permissions remain unverified.
- The main workspace retained its release configuration and clean SampleScene. No gameplay, architecture, graphics, quality, stripping, frame-rate or package-version changes, device installation/uninstallation, release AAB, Play Console action or push occurred. Step 6 has not started.
- Detailed comparison, tests, build report, tracked diffs and post-cleanup readback are in ignored `Builds/Validation/Phase17Step5/`. The [execution plan](../Phases/PHASE17_EXECUTION.md) owns procedures and remaining release gates, including the AAB's own warning/permission review.

## Step 6 — reviewed 2026-11-14

| Check | Result |
| --- | --- |
| Source / Unity | `a569a9e0d9f6d21865777e10ee16e31aee8a1c87` / 6000.5.10f1; developer workspace |
| Full-suite gate | Reused Step 5's **632 EditMode passed; 344 PlayMode passed, 3 approved explicit timing skips, 0 failures** at `df773ab`; no `Assets/`, `Packages/` or `ProjectSettings/` changes between that tested commit and this build's source commit |
| Build | **Succeeded**, 0 errors, **418 warnings**, 289.72 s; non-development IL2CPP Release / ARM64; Minimal stripping; approved graphics and frame-rate settings unchanged |
| AAB | `Builds/Android/Phase17Step6/Galaxplode-InternalA-0.1.0-v1.aab`; **60,945,047 bytes** (58.12 MiB) |
| AAB SHA-256 | `d93d9cea594220222e8bfcd1d70ec8580080842fa4267df3bef4f1f5361b7e81` |
| Identity / SDKs | Galaxplode; `com.tugaykapucu.match3`; `0.1.0 (1)`; minimum 26, target/compile 36; portrait; game category; not debuggable |
| Upload signature | `jarsigner -verify` exited 0, `jar verified`; public certificate matches Step 3's SHA-256 above; all **449 payload entries** separately read and digest/signature-verified against that certificate; no duplicate ZIP entries |
| Public native symbols | Seven `.so.sym` entries embedded under `BUNDLE-METADATA/com.android.tools.build.debugsymbols/arm64-v8a/`, including `libmain`, `libunity` and `libil2cpp`; all have `.symtab`, none have `.debug_info`; artifact remains ignored with its exact AAB |
| 16 KB ELF / RELRO | All seven shipped ARM64 `.so` files pass `LOAD` alignment ≥ `0x4000` and the applicable RELRO rule; generated APK native bytes match the AAB |
| Generated APK packaging | Bundle config: `PAGE_ALIGNMENT_16K`; both locally generated API-36 ARM64 APKs pass `zipalign -c -P 16 -v 4`; all native entries are **compressed**, with `extractNativeLibs=true`, so native ZIP alignment is not applicable |
| Predictive Back | Application declares `enableOnBackInvokedCallback=false`; launcher `com.unity3d.player.UnityPlayerGameActivity` has no override; configuration verified, not device behavior |
| Permissions / components | `INTERNET` and the app's signature-level dynamic-receiver permission only; **no `ACCESS_LOCAL_NETWORK`**. Unity launcher and non-exported AndroidX Startup provider (EmojiCompat/Lifecycle initializers); no services or receivers |
| Runtime package records | `MCPForUnity.Runtime.dll` and `Unity.Pipeline.Attributes.dll` present; runtime Pipeline server absent; neither package has a runtime-initialize record |
| Diagnostics | Android effective setting false, inherited project override `2`; no reliable Diagnostics marker found in `boot.config`/manifest: **settings-only verification**, not proof of absent uploads |
| Cleanup / reopened Editor | Signing flag off, path/alias empty, preloaded assets empty; the four reviewed build-noise files restored only after Editor exit; reopened Android release settings intact, clean SampleScene, idle, **0 Console errors / warnings** and four MCP connection logs |

- AAB producer: bundletool **1.18.3**, recorded in its `BundleConfig`. Local validation and APK generation used Unity's bundled **1.17.2** (`validate` passed), Build-Tools **36.0.0** (`aapt2`, `zipalign`), bundled OpenJDK and NDK `llvm-readelf`. Generated APKs use local debug signing solely for package inspection; they were not installed. Their layout is not claimed identical to Play's APKs: **App Bundle Explorer confirmation remains required for Play-generated packaging**.
- Signature warnings retained: self-signed/untrusted upload certificate, no timestamp, unsigned ZIP permission attributes, and `JarFile`/`JarInputStream` inconsistency because `META-INF/MANIFEST.MF` is the last entry. The explicit `JarFile` payload check passed; streaming-manifest placement is not silently repaired. [Java documents this ordering requirement](https://docs.oracle.com/en/java/javase/25/docs/api/java.base/java/util/jar/JarInputStream.html). Play acceptance remains unverified.
- Approved fallback, only if Play rejects the signature layout: preserve the original and re-sign the same built AAB into a separate output using `jarsigner` and the same upload key, with the human entering the password interactively. No Unity rebuild is needed. Verify the replacement's signature and upload-certificate fingerprint, rerun bundle validation, and record its new SHA-256 before any upload; the original hash above must not identify the replacement.
- Build warnings: **414 shader** (including the same nine distinct `TraceVirtualOffset` precision warnings repeated twice), one disabled-runtime-Pipeline warning and three TextMeshPro large-C++-file notices. No new warning category or C# compiler warning identified versus Step 5. Native Unity Console counts after the build: **0 errors, 13 warnings, 5 logs**; MCP mislabels some warning entries as errors/exceptions, so the native counts and BuildReport were checked directly. The BuildReport's 882,693,464-byte aggregate is not the AAB file size.
- The **1,527 → 418** warning drop is exactly **1,108 PVRTC import notices plus one splash-logo compression fallback**. Those warnings arise during asset import; this developer workspace had already imported the assets, unlike Step 5's clean clone. The lower count reflects cached import work, with no importer, graphics or quality setting changed to suppress warnings.
- The matching `Galaxplode-InternalA-0.1.0-v1_BackUpThisFolder_ButDontShipItWithYourGame/` IL2CPP folder is retained beside this AAB under ignored `Builds/Android/Phase17Step6/` (523 files). It is associated with this build and excluded from source control and player distribution.
- Human reports no previous Play upload for this package; code 1 is a candidate based on that history, **not Console-verified availability**. `INTERNET` investigation remains Step 9. App Bundle Explorer confirmation and Play acceptance are pending; **not runtime-tested on 16 KB**. No upload, Play app creation or S23 operation occurred.
- Detailed reports, certificate-only output, per-library headers, symbol hashes, generated-APK inspection, signature checks, build-noise diff and final Editor readback are in ignored `Builds/Validation/Phase17Step6/`. Only this ledger changed in tracked files; no gameplay, scene, prefab, package or settings change remains. Step 6 implementation and local validation are complete and reviewed by Claude; the human's Step 7 Console-app creation has not started. Internal upload/rollout is the separate Step 8 gate.

## Step 7 — completed and reviewed 2026-11-15

| Check | Result |
| --- | --- |
| Evidence | Human readback from Console's Switch apps screen on November 15; no direct agent access |
| Account | Personal; 12-testers/14-continuous-days Closed-test requirement applies before applying for production access |
| App | **Galaxplode / `com.tugaykapucu.match3` / Draft**; last updated November 14, 2026; original package retained |
| Creation approval / form | Explicit human approval preceded submission; **en-US / Game / Free** confirmed |
| Declarations | Human personally accepted Developer Program Policies, Play App Signing terms and US export/encryption-compliance certification |
| Dashboard | Internal available but not started; store setup incomplete; **0 opted-in testers**; production access unavailable; Closed clock not started |
| Artifact acceptance | At Step 7 closure, no AAB was uploaded; subsequent upload/processing evidence is in Step 8 |
| Missing controls | Support email and PC settings absent from creation form and not located afterward; actual settings unverified, no distribution change made |

- **Trader status:** at Step 7, outstanding with a **February 1, 2027** deadline and no declaration reported. Step 8's current human readback shows **Non-trader**, superseding that pending-status label; submission timing and any remaining restriction message were not reported. [Google's guidance](https://support.google.com/googleplay/android-developer/answer/17594752?hl=en-GB) lists paid apps, IAP and ads as profit signals. A hobby/non-commercial activity is "unlikely to be a trader"; no revenue alone settles nothing. A personal-account trader's phone number and address are publicly displayed (announced from March 1, 2027). Adding ads later requires rechecking the declaration. Classification remains the human's; no agent selected or submitted it.
- **Deferrals:** support email to **Step 13**, subject to any earlier Console requirement; PC distribution to **Step 8 before rollout approval**. Read-only route: select Galaxplode → **Test and release → Advanced settings → Form factors → Google Play Games on PC → Manage**, if present. [Console Help](https://support.google.com/googleplay/android-developer/answer/13295490) uses “Test and release”; [Google's PC guide](https://developer.android.com/games/playgames/development-submit) labels the parent “Release.” If absent, resolve the actual state before rollout; do not add/remove a form factor or save changes without human approval. The AAB is **ARM64-only, portrait/touch**; PC compatibility and opt-out are unverified.
- **Step 14:** human approved adding a Turkish (`tr-TR`) store listing later, retaining en-US as the default; no translation implemented here.

## Step 8 - complete and reviewed 2026-11-16

Console evidence is human-reported; artifact, device and log checks were performed locally. Detailed chronology and raw evidence remain ignored under `Builds/Validation/Phase17Step8/`, including the pre-condensation ledger snapshot.

### Original upload and compatibility correction

| Check | Result |
| --- | --- |
| Code 1 | Step 6 AAB accepted as draft; **never rolled out**, replaced by code 2; original AAB/IL2CPP backup retained |
| Play signing | Upload certificate matches Step 3; Google-managed in-use SHA-256 **`66:25:7F:76:FA:79:1B:62:6D:B6:B7:D2:B5:77:82:C0:DC:DF:C4:F2:17:C1:A2:F3:B7:0D:9B:B9:96:26:DC:B0`** |
| Defect / cause | **PVRTC**, only **3,151 supported devices**; MCP `ResolveSubtarget` supplied desktop **Player (2)** to Android, where **2 = PVRTC**, in Step 5/6 builds |
| Safeguard | Tracked Android **ETC2**, profile **Generic (0)**, explicit Android subtarget; MCP unchanged; [known issue](../KnownIssues/McpAndroidBuildSubtarget.md) |
| Warning correction | Step 5's **1,108 PVRTC warnings were a defect signal**, not acceptable noise; same trap appeared in Phase 12 |
| Version plan | Replacement A **0.1.0 (2)**; update B planned **0.1.0 (3)**, subject to unused-code confirmation |

### Replacement A - local validation

| Check | Result |
| --- | --- |
| Source / settings | **`90f35ad4e5313384e931368cecb93634e9efe928`**; tracked settings changed only Android ETC2 and code **1 to 2** |
| Test environment | Unity **6000.5.10f1**, Android, **1080x1920 portrait**; SampleScene clean; `runInBackground=false` |
| Full suites | **632 EditMode passed; 344 PlayMode passed, 0 failed, 3 approved explicit hardware-timing skips** |
| Test Console | Expected camera negative-test warning and runner/tooling messages; no project errors or unexpected warnings |
| AAB | `Builds/Android/Phase17Step8/Galaxplode-InternalA-0.1.0-v2.aab`; **60,939,391 bytes** |
| SHA-256 | **`41c68a46b59a8ca8eded9421e3144e6f79ba470ae1b4b69f0042398542477b66`** |
| Build | Explicit Generic subtarget bypassed resolver; **59.79 s, 0 errors, 1 known Pipeline warning**; subtarget read back **0** |
| Manifest | **No `supports-gl-texture`**; screen/feature/GLES filters match Phase 16; SDK **26/36**, ARM64, portrait, non-debuggable, Back callback **false** |
| Permissions / Diagnostics | `INTERNET` and app dynamic-receiver permission; **no `ACCESS_LOCAL_NETWORK`**; Diagnostics off/inherited, settings-only evidence |
| Signature | `jarsigner` passed; **449 payload entries** verified against upload certificate; no duplicate entries; Play accepted without re-signing |
| Static 16 KB | **7 libraries** pass LOAD/RELRO; **PAGE_ALIGNMENT_16K**; 2 generated APKs pass `zipalign`; compressed libraries, `extractNativeLibs=true` |
| Symbols / tools | **7 Public symbol files**, no full DWARF; producer bundletool **1.18.3**, local validator/APK generator **1.17.2** |
| Artifacts / cleanup | IL2CPP backup **522 files**; signing cleared, four noise files restored with Unity closed; reopened settings/scene clean, **0 Console errors/warnings** |

### Replacement A - Play acceptance and installation

| Check | Result |
| --- | --- |
| Release / cohort | **Internal A - 0.1.0 (2)**, Available to internal testers, **Not reviewed**, owner-only; **Nov 16, 9:48 PM**, timezone unspecified; Closed clock not started |
| Preview | Only code **2**; **0 errors**, only Java mapping warning; R8 minification off, native symbols recognized (**21.2 MB**) |
| Notes, en-US | "Initial internal test build of Galaxplode with touch gameplay, menus and saved level progression." |
| Device coverage | Draft **13,323**, published **13,286**; 37-model decrease unexplained; Supported export **3,080 Adreno / 6,809 Mali** |
| Representative devices | Supported export: **dm1q / S23 / Adreno 740**, **a34x / A34 / Mali G68**; code-2 Downloads lists **dm1q / Android 17 / 38.7 MB** |
| Catalog discrepancy | Unscoped SM-S911B detail said Unsupported; cause unproven, but actual Play installation succeeded |
| Play 16 KB | Code 2 **Supports 16 KB**, with standard caveat; **not runtime-tested on 16 KB** |
| PC / trader | PC **not listed** on Form factors; account **Non-trader**; no PC-compatibility claim or agent classification |
| Debug removal | Approved human uninstall erased normal-profile progression; package absence verified; managed profile 10 had no copy and was unchanged |
| Device | **SM-S911B / dm1q / Android 17 (SDK 37) / 4,096-byte pages**, normal user 0 |
| Verified Play install | **Galaxplode / com.tugaykapucu.match3 / 0.1.0 (2)**, non-debuggable, 2 APKs; installer/initiator **`com.android.vending`**, signer matches full in-use certificate above |
| Delivered SDK | S23 base min **32**, target **36**; AAB min **26**; consistent with SDK-specific generation, not global API-32-only support |
| Protection / network lead | Installer checks **on**, Play adds code; delivered `CHECK_LICENSE` and LicenseClient service request observed; not packet/data-field evidence; carry to Step 9 |

SDK-specific generation is a qualified inference from [bundletool 1.18.3](https://github.com/google/bundletool/releases/tag/1.18.3) and its [variant configuration](https://github.com/google/bundletool/blob/1.18.3/src/main/proto/config.proto). [Automatic protection](https://support.google.com/googleplay/android-developer/answer/10183279) changes delivered code; the exact permission-injection path is not independently proven.

### Play-installed S23 smoke

Automated input was **screenshot-gated by the machine, not inspected by a person**; agent visual review and machine reference comparisons supplied result evidence.

| Check | Result |
| --- | --- |
| Launch / permissions | Human opened from Play; portrait **MATCH 3 / Play** visible; human confirmed **no permission prompt** |
| First tap / selection | First injected tap showed cue; same-tile tap cancelled; **20 / Red 0/25 / 0**, exact starting image restored |
| Two-tap / swipe / Loss | **20** settled board/HUD images match Phase 16 references (**1,021,200 pixels each**); loss **0 moves / Red 23/25 / 9,400 points** |
| Restart / Retry | Restart Confirm and Loss Retry each restored exact fresh Level 1, without stale cue/outcome |
| Win / specials | Four-move win **16 moves / Red 25/25 / 8,400 points**; settled states match references; flying Wisp captured; Next displayed, not pressed |
| Back: Playing / Confirmation | Playing opens Leave; Back cancels and restores selection exactly; Cancel button preserves settled state |
| Back: busy | Resolving-board/disabled-button witness before Back; finishes **19 / 9/25 / 3,500**, no prompt; fresh settled Back opens Leave |
| Back: Outcome / Menu | Won Back returns to Continue without exiting; Main Menu Back leaves game; reopening retains Continue |
| Persistence / Leave | Force-stop/relaunch retains Continue; fresh Level 2 **22 / Green 0/22 / 0**, first injected tap works; Menu Leave returns to Continue |
| Visuals | ETC2 gems/specials/cue and controls clear in captures; known outcome-dimmer strips remain; no smoothness/all-tile/all-device claim |
| Human real-finger check | **One-minute gameplay check on the Play build not done**; human opened the app, board smoke used ADB injection |
| Log triage | 990 app-UID lines: **2 AssetPackManager exceptions, 2 dex-finalizer assertions; 0 fatal-exception/fatal-signal/ANR-text matches**; game alive |

- Known startup exceptions remain unexplained, **not declared harmless**; no observed crash, frozen input or gameplay failure. AssetPackManager closure remains Phase 20; app-UID logs cannot exclude all system ANRs. Exit history records the intentional force-stop.
- Pre-launch-report findings requested but not supplied: **pending Step 18**, without blocking Step 8. No full six-level run or 16 KB runtime test.
- Raw screenshots, action journal, image comparisons, manifests and logs remain ignored under `Builds/Validation/Phase17Step8/`; incidental notification captures discarded.
- Step 8 approved by Claude; validated production/settings unchanged. Step 9's separately authorized evidence review follows below.

## Step 9 - evidence gathered 2026-11-16; reviewed by Claude 2026-11-17

Scope: unchanged release **0.1.0 (2)**, AAB SHA-256 **`41c68a46b59a8ca8eded9421e3144e6f79ba470ae1b4b69f0042398542477b66`**, and the retained, certificate-verified Play-installed base APK from Step 8. This step reuses Step 8's runtime observations; it does **not** add a packet capture or prove absence of traffic.

### Why INTERNET is present

Unity's actual **`IntermediateLibraryManifestDiag.txt`** attributes `INTERNET` to `UnityEngine.Networking` in **Unity.InputSystem** and **Unity.RenderPipelines.Core.Runtime**. Feature files and retained assembly references identify **PlayerConnection** tooling, rather than game HTTP calls. The installed Editor's manifest-builder IL confirms the Auto rule; Gradle's merger traces the permission to Unity's generated library manifest, before Play processing. This is stronger evidence than inferring the cause from package names or Diagnostics settings.

The release's retained **InputSystem.InitializeInPlayer** has no remoting setup call, and **DebugUpdater.RuntimeInit** contains only `ret`; package source gates automatic remoting/debug initialization to development builds. These checks explain the permission without establishing that every engine/native path is incapable of networking. **Internet Access remains Auto; no setting was changed.**

### Data surface and provisional dispositions

| Surface | Permission | Module / SDK evidence | Configuration | Runtime evidence | Proposed answer / limit |
| --- | --- | --- | --- | --- | --- |
| Progression | No special permission | GameFlow + ProgressionStore; one integer `Match3.Progression.v1` in PlayerPrefs | Save on accepted win; no app sync/server code | Step 8 cold-relaunch Continue starts fresh Level 2 | No app-implemented upload identified; local-only processing is outside Play's collection definition, subject to the platform-backup caveat below |
| Engine networking | `INTERNET` in AAB and delivered APK | PlayerConnection references trigger Unity's manifest rule | Auto, non-development; automatic remoting/debug startup absent in inspected IL | No new packet observation | Permission alone is not a collection declaration or proof of traffic |
| Unity services | No service-specific permission distinguishes collection | Engine **UnityAnalyticsCommonModule** support types retained; UGS Analytics SDK not identified | Build input: Unity Connect, Analytics, Performance Reporting, Crash Reporting, Insights **all false**; project unlinked; Android Diagnostics disabled/inherited | No upload established by retained logs; logs are not exhaustive network evidence | No configured Unity collection identified; no blanket no-collection claim from settings alone |
| MCP / Pipeline | No additional permission attributed to their runtime code | Names in registry, but **no retained MCPForUnity.Runtime or Unity.Pipeline.Attributes image**; runtime Pipeline server absent | No corresponding runtime initializer | No runtime collector identified in inspected artifacts | Registry names do not prove shipped executable SDK code |
| Ads / IAP / auth / sensitive APIs | No AD_ID, location, camera, microphone, contacts or external-storage permission in inspected manifests | No matching game API calls, custom Android plugins, Firebase SDK or ads SDK definitions identified | Ads/Purchasing disabled; no authentication implementation | No permission dialog reported in Step 8 | No implemented feature basis for these collection categories; does not rule out normal-permission/native identifiers |
| Play installer protection | Delivered APK adds `CHECK_LICENSE` | **38 additional DEX classes**, including `com.pairip.licensecheck` | Installer checks on; no change proposed | LicenseClient request observed; inspected report writes package name and a zero flag to a Binder parcel | Reviewed interpretation: package-only installer IPC and the Store's own processing are not app collection/sharing; Google does not explicitly confirm this classification |
| Optional Play telemetry | Permission alone cannot establish it | Google describes anonymized environment/performance telemetry for anti-tamper protection | Human readback **2026-11-17: control not shown**, anti-tamper also not shown; installer checks on | No telemetry payload captured | **Not shown is not verified off**; no toggle available in reported UI; recheck Release B |

### Artifact checks and qualifications

- **Registry versus compiled code:** `ScriptingAssemblies.json` lists **121 names**, while actual IL2CPP metadata has **68 images / 8,843 types** (67 stripped assemblies plus `__Generated`). Uploaded and delivered metadata are byte-identical, SHA-256 **`a32bcb5d3a3757b9c32006065cc6e7c4745307e66277aabef2920fab0b59cb3a`**. All 67 backup assemblies match current stripped output. No retained UnityWebRequest, UnityAnalytics service-module, MCP Runtime or Pipeline Attributes image; engine common analytics types remain. Earlier Steps 5/6 package-presence statements used the registry and must not be read as proof of retained executable code.
- **Firebase helper is not Firebase SDK evidence:** Unity's Java compatibility helper reflectively looks for `com.google.firebase.analytics.FirebaseAnalytics`; no `com.google.firebase.*` class definition exists in either inspected DEX. No game identifier/analytics calls were found in the retained Match3 assemblies.
- **Build flags versus labels:** `submitAnalytics: 1` remains serialized; do not treat it as proof of enabled runtime collection. The actual release build input records all five service switches above as false; `m_EngineDiagnosticsEnabled: 0`, unlinked Cloud settings and inherited Android override support the configuration finding. No reliable built Diagnostics marker was found.
- **Play boundary:** local DEX **4,719 classes**, delivered **4,757**; added licensing code binds to `com.android.vending` services, consistent with Step 8 logs. No direct HTTP/socket invocation was found in those inspected added classes; this does not exclude Store-mediated network use or prove no collection/sharing. Do not substitute the separate Play Integrity API's data list for this installer-check implementation.
- **Platform backup:** neither inspected manifest explicitly sets `allowBackup` or backup-exclusion rules. Android system backup/transfer may include preferences depending on OS/user settings; not tested here. Privacy wording can say the game stores progression in app preferences, not that data can never leave the phone. No backup operation or configuration change performed.

### Policy basis and review gate

Unity/Android sources checked **2026-11-16**; Google protection/Data Safety guidance rechecked **2026-11-17**:

- [Unity Android Player settings](https://docs.unity.com/en-us/engine/6000.5/manual/platform-specific/android/getting-started/class-player-settings): Auto adds permission for detected networking APIs; the build diagnostic supplies this artifact's concrete reason.
- [Unity Diagnostics settings](https://docs.unity.com/en-us/engine/6000.5/manual/unity-editor/editor-settings-reference/comp-manager-group/diagnostics-settings): collection can be disabled, profiles can override defaults, and unlinked projects have Diagnostics disabled.
- [Google Automatic protection](https://support.google.com/googleplay/android-developer/answer/10183279?hl=en): Play injects code; installer checks can periodically require connectivity; optional anti-tamper telemetry controls require a separate status check.
- [Google Data Safety guidance](https://support.google.com/googleplay/android-developer/answer/10787469?hl=en): permissions alone do not require declaring collection; local-only processing is excluded; third-party collection must be assessed, including on-device sharing. No automatic exemption inferred for Play-added code.
- [Android application settings](https://developer.android.com/guide/topics/manifest/application-element) and [Auto Backup](https://developer.android.com/identity/data/autobackup): platform backup is distinct from app-implemented synchronization.

### Reviewed Play boundary and outstanding human decision

- **Installer check:** the inspected report passes the package name to the Play Store over on-device IPC. Codex and Claude assess that this installer check and the Store's own onward processing do not constitute collection/sharing by this app. This is a **reasoned interpretation, not an explicit Google exemption**, and is not extended to optional telemetry or arbitrary SDK transfers. Play developer support is optional for additional certainty.
- **Human readback, 2026-11-17:** **Prevent unauthorized access / Installer checks on** is the entire reported list; the human explicitly confirms **Anti-tamper protection** and **Share app telemetry with Google** are **not shown**. This completes the requested readback, not verification that telemetry is off. No setting changed; installer protection stays on. If the telemetry control becomes available/enabled later, recommend disabling only telemetry after separate human approval.
- **With telemetry verified off:** propose **No collection / No sharing** on the inspected evidence and installer/platform interpretation above, subject to human approval of the declaration. Neither silence in logs nor the permission alone supplies that conclusion.
- **If telemetry stays on:** do not propose No collection. Conservative starting proposal: **App info and performance → Diagnostics**, purpose **Fraud prevention, security and compliance**, and **not shared** only if a relevant sharing exception is established. Confirm exact fields/purposes before submission; collection has no blanket anonymization exemption, while fully anonymized sharing has a separate exception in Google's guidance.
- **Release B (planned code 3):** recheck control availability and status, retaining **not shown** if still absent; inspect/test the delivered release before claiming a verified off configuration. Google's page does not state whether a toggle changes already-live **code 2**; no retrospective effect is claimed. Reconcile the declaration with applicable distributed versions; record any remaining code-2 uncertainty rather than silently carrying a code-3 result backward.

### Step 10 privacy wording to carry forward

Progress is stored on the device in app preferences and may be included in Android's own backup/transfer. Include a separate line that **Google Play performs licensing and installer checks under [Google's privacy policy](https://policies.google.com/privacy)**; do not claim Google itself collects nothing. If optional telemetry remains enabled, revise the policy to describe its assessed data/purposes instead of using blanket no-collection wording. These are handoff requirements, not a published privacy policy or a hosting decision.

Raw build diagnostics, Cecil IL inspection, stripped-assembly inventory, DEX comparison and version-107 metadata inspection stay ignored under `Builds/Validation/Phase17Step9/`. This update changes only the ledger; no production, package, settings or Editor-state change, rebuild, install, Console change or push. Full suites were not repeated for this evidence/documentation step; no Data Safety form submitted or Step 10 implementation started.

## Step 10 - approved publication and verification 2026-11-17

| Check | Result |
| --- | --- |
| Source | `Docs/Release/PrivacyPolicy/index.html`; HTML/CSS template with **PUBLIC_CONTACT_EMAIL** placeholder; actual public-contact copy belongs in the website repository |
| Reviewed content | Galaxplode / **Atik Gameworks** / package; device progression, Android backup/transfer, Google Play checks, deletion, proposed support-correspondence retention and contact sections |
| Public contact | Contact approved; see live policy; personal address excluded from game Git files; dedicated support address/alias offered; no email sent |
| Proposed audience | **13–15, 16–17, 18+ targeted; 5 and under, 6–8, 9–12 not targeted**; human's final clarification supersedes the earlier under-13 answer |
| Policy status | Step 10 approved; website content reviewed and published as **Atik Gameworks**, effective **2026-11-17**; no draft banner or contact placeholder in deployed copy; game-repo source remains a placeholder template; no blanket no-collection claim |
| Local validation | Template/content and local HTTP checks passed; isolated previews at **320, 390 and 1080 px** fit without horizontal overflow; no local Next.js production build run |
| Website publication | Human-authorized single-file commit **[`d6d7b1f`](https://github.com/tugayapucu/tugaykapucu.com/commit/d6d7b1f3b59f936286aa3edbf09deef554b3731b)** pushed to website `main`; only `public/galaxplode/privacy.html` added; website tree clean and synced |
| Live URL | **[Galaxplode Privacy Policy](https://tugaykapucu.com/galaxplode/privacy.html)**; checked **2026-11-17 17:25 UTC** |
| Live response | **HTTP 200**, valid HTTPS, no redirects/login wall; **7,108 bytes**, byte-identical to local website file |
| SHA-256 | **`fafb48742a3e7d30ed9d97620f8f27f67830826fae3b71ef66bb0957bbec489f`** for both local file and served response |
| Live browser | Fresh isolated logged-out Chrome; **320/390/1080 px** fit; zero scripts/forms/iframes; mobile capture inspected; no injected content |
| Contact check | Automated target/click checks passed; human confirmed **page and email link work on the phone** on **2026-11-17**; no test email sent |
| Step 14 follow-up | Human rechecked on **2026-11-17**: developer name **still absent** from the listing; account rename human-confirmed, display unverified; recheck during Step 14 |
| Console privacy URL | **Human confirmed saved on 2026-11-17** in App content > Privacy policy: `https://tugaykapucu.com/galaxplode/privacy.html`; confirmation is human-reported, not independently inspected by the agent |

**Human hosting decision, 2026-11-17:** the human chose the existing **tugaykapucu.com** site on **Vercel**, replacing the proposed separate GitHub Pages site, and confirmed connected repository **`tugayapucu/tugaykapucu.com`** with Production branch **`main`**. The Next.js repository serves the single added public HTML file at the URL above; portfolio code, dependencies, DNS and deployment configuration were unchanged.

The standalone source avoids the portfolio's scripts/forms/layout. It discloses potential Vercel technical-request processing separately from game storage; [Vercel's Privacy Notice](https://vercel.com/legal/privacy-notice) distinguishes its own processing from processing for customers. The published response/body passed the exact-content check above; this does not establish that all hosting telemetry is disabled.

**Audience review, 2026-11-17:** the initial under-13 answer triggered the plan's read-only [Families review](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en). The human then clarified the actual design/marketing intent: teenagers and adults **13+**, not young children; colorful space art is for casual players. Record this as **proposed**, not submitted, and reassess if design, marketing or monetization changes. [Google's audience guidance](https://support.google.com/googleplay/android-developer/answer/9867159?hl=en) requires selections to reflect intended design and notes that local definitions of children vary. No blanket legal/Families-compliance claim or new age/consent framework was introduced. Existing Step 9 data/SDK limits remain; disabled Diagnostics is supported by [Unity's privacy documentation](https://docs.unity.com/en-us/cloud/developer-data/privacy-overview), not a universal privacy exemption.

**Unintended appeal to children:** Google may judge the actual listing/design as child-directed despite a proposed 13+ declaration. Mitigate in Step 14 with truthful teen/adult casual-puzzle copy and representative screenshots, avoiding contradictory child-directed claims; reassess the audience if design/marketing actually changes, rather than relying on age selections alone.

**Public identity update, 2026-11-17:** the human confirms successfully changing the public Google Play developer name to **Atik Gameworks** because **Atik Games** was unavailable. The policy template now uses Atik Gameworks throughout. Unity **`companyName: Atik Games`**, package **`com.tugaykapucu.match3`**, existing upload certificate **`CN=Atik Games`** and built artifacts stay unchanged; no rebuild or key change is needed or authorized. Earlier certificate/build records retain their historical names.

**Publication approval and execution, 2026-11-17:** Claude approved the exact template-to-website differences: draft removal, effective date, hosted wording and approved contact. The human then explicitly authorized one website commit and push to `main`, triggering Vercel production publication. No game-repository commit/push, Play Console action or Step 11 implementation was included.

**Live-check limits and human readback:** automated checks used a new isolated browser profile without login, cookies or authorization and emulated mobile viewports. The only extra request was the browser's same-origin `/favicon.ico`; no scripts, remote assets or injected resources appeared. The automated mailto click was intercepted; separately, the human confirmed the page and email link work on the phone. Email delivery was not tested. The human also confirmed that the Play listing still has **no developer name displayed**; the cause is unverified, and listing-name display is deferred to **Step 14**, rather than remaining a Step 10 gate. The human confirmed on **2026-11-17** that the verified URL was saved in **App content > Privacy policy**. The agent recorded that confirmation without operating the Console.

No target-audience Console declaration, Step 11 UI change, Unity operation or new build. Raw local/live response evidence, hashes and screenshots remain ignored under `Builds/Validation/Phase17Step10/`. Game-repo changes are the placeholder policy template, the execution-plan identity note and this ledger; no personal contact address or deployed policy copy is included. The preceding Step 9 readback was committed as **`ea80e3c`** and pushed with the six earlier reviewed commits; Step 10 documentation was approved for two scoped commits; its authorization did not include a game-repository push or Step 11 implementation. The human subsequently authorized Step 11 below.


## Step 11 - implementation and Editor validation, 2026-11-18

Status: approved by Claude on **2026-11-18**. The physical S23 browser/Back round trip and one offline Privacy tap remain pending for Release B in Step 12, preserving the installed Play update path. Step 12 awaits the human's go-ahead.

| Check | Result |
| --- | --- |
| UI | `Canvas/SafeArea/MenuControls/PrivacyPolicyButton`, below the existing primary action; **480 x 128** Canvas units, **40** font size, subdued blue; existing layout group and safe area reused |
| View | `MainMenuView.Initialize(Action, Action)` accepts Play and Privacy callbacks; Awake/OnDestroy add/remove each listener once; initialization validates the required button |
| Flow | `OpenPrivacyPolicy()` accepts only idle Main Menu requests; opens fixed `PrivacyPolicyUrl` via `Application.OpenURL`; does not change mode, selection, session, progression or input availability |
| Approved URL | `https://tugaykapucu.com/galaxplode/privacy.html` |
| Test seam | Optional `Action<string>` in `GameFlowController.Initialize` records URL requests; production defaults to the OS browser; automated tests never launch a real browser |
| Focused PlayMode | **15 passed, 0 failed**: view wiring/reinitialization, five stored-progression cases and native touchscreen clicks with ordinary/asymmetric safe areas |
| Full EditMode | **632 passed, 0 failed** |
| Full PlayMode | **353 passed, 0 failed, 3 skipped** out of 356; skips are the existing explicit real 30/60/120 FPS hardware tests |
| Final scene regression | **18/18 SceneTouchInputTests passed** after restoring unrelated cached GoalIcon/GoalText layout values; subsequent whitespace-only normalization preserved scene semantics |
| Preview | Android Game view fixed and verified at **1080 x 1920** before tests; menu screenshot inspected, board input disabled and no session created at launch |
| Console | Full PlayMode: runner housekeeping and the deliberately expected no-room camera warning; no unexpected project errors. Final stopped-Editor preview check: **0 entries** |
| Editor / settings | Unity **6000.5.10f1**, Android target; SampleScene active, clean, Play Mode stopped; no ProjectSettings, package, Core, prefab or build changes |
| Git | Implementation committed as **`236c892`**; this approved plan/ledger record is committed separately; no push. Existing human-confirmed Console URL save is preserved in the Step 10 record |

Changed files: `Assets/Scripts/Presentation/MainMenuView.cs`, `Assets/Scripts/Presentation/GameFlowController.cs`, `Assets/Scenes/SampleScene.unity`; tests `MainMenuViewTests.cs`, `GameFlowControllerTests.cs`, `SceneTouchInputTests.cs`, `TestMainMenu.cs`; this ledger and `Docs/Phases/PHASE17_EXECUTION.md`.

The scene's semantic diff contains only the new button/label plus the MenuControls child and MainMenuView reference. Unity-generated HUD layout-cache and whitespace noise were removed through an Editor API save/reload and whitespace-only normalization; no Git restore/reset was used. The Phase 16 single-action menu intentionally becomes a two-action menu in Phase 17; Play/Continue/Play Again labels and behavior remain covered.

`OpenPrivacyPolicy` returning true means the URL request was dispatched, not that a browser successfully opened. Release B's S23 smoke must still prove **menu -> correct HTTPS page -> Android Back -> same menu/label**, with the save unchanged, input gated, no stale gesture and no unexpected session. Also tap Privacy once while offline: a browser network error must leave the game unaffected, and Back must restore the same menu/save. Record a cached page honestly if the browser serves one, and restore connectivity afterward. Do these checks on the Play-installed Release B in Step 12; no APK/AAB, sideload, device uninstall or Play Console action was performed here. Step 12 has not started.

Raw test summaries/XML, the scene structural check, final Editor state and screenshot stay ignored under `Builds/Validation/Phase17Step11/`. No contact email or signing material was added to the game repository.

## Step 12 - Release B local build and validation, 2026-11-18

Status: local build and checks complete; upload, rollout and S23 update follow in the next section.

| Check | Result |
| --- | --- |
| Settings commit | **`60dc806`**: `AndroidBundleVersionCode` 2 -> **3**, the only tracked change; `versionName` stays `0.1.0`. Codes 1 and 2 are consumed |
| Tests (before commit) | Android active, Game view 1080 x 1920: EditMode **632 passed**; PlayMode **353 passed, 3 explicit timing skips, 0 failed** |
| Signing session | Human loaded the upload keystore in Publishing Settings; no password, keystore path or key material passed to the agent |
| Build | Guarded invocation with explicit `subtarget = Generic` (bypasses the MCP PVRTC default, see `Docs/KnownIssues/McpAndroidBuildSubtarget.md`); preflight asserted Android release AAB, ETC2/Generic, code 3, IL2CPP Release/ARM64, alias `upload`, Public symbols in bundle, Diagnostics off. **Succeeded, 0 errors, 4 warnings** (disabled runtime Pipeline notice, 3 TextMeshPro large-method notices; no PVRTC), 64 s |
| AAB | `Builds/Android/Phase17Step12/Galaxplode-InternalB-0.1.0-v3.aab`, **60,942,929 bytes**, SHA-256 **`a4f276a53d92761414919dac07e616a54fe470f36513983f113a1066222bc849`**; IL2CPP backup folder kept beside it |
| Bundle | `bundletool validate` passed; built by bundletool 1.18.3; config `PAGE_ALIGNMENT_16K` |
| Signature | `jarsigner -verify`: jar verified; signer `CN=Atik Games`, SHA-256 `50:85...54:17` (upload certificate). Same JarInputStream ordering warning as codes 1/2, which Play accepted |
| Manifest | **Identical to code 2 except `versionCode="3"`**: no `supports-gl-texture`; same permissions (`INTERNET`, dynamic-receiver), features, components; application `enableOnBackInvokedCallback="false"`, no activity override; `extractNativeLibs="true"` |
| Native / symbols | 7 arm64-v8a libraries; 7 `.so.sym` public symbol files under `BUNDLE-METADATA/.../debugsymbols/arm64-v8a/` |
| 16 KB static | All 7 libraries: every `LOAD` align >= `0x4000`; RELRO ends on a 16 KB boundary or at its `LOAD` end. Generated arm64/API-36 APKs pass `zipalign -c -P 16 -v 4`; native libraries compressed, so ZIP alignment is not applicable. Runtime 16 KB untested |
| Cleanup | Signing flag/path/alias and both in-memory passwords cleared through the Editor API (placeholder `'{inproject}: '` left by Unity). Human closed Unity; Editor exit confirmed; only the four known build-noise files restored from `60dc806`; human reopened. Readback: code 3, ETC2/Generic, AAB release, Public symbols, Diagnostics off, signing off/empty, no preloaded assets, SampleScene clean, Game view 1080 x 1920, **0 Console errors/warnings**, git clean |
| A -> B Data Safety delta | Runtime source diff `90f35ad`..`60dc806`: Step 11 only (`GameFlowController`, `MainMenuView`, SampleScene) plus the version code. **No package or lockfile change.** Manifest unchanged apart from the version code. New behavior: `Application.OpenURL` opens the fixed published policy URL in the browser; no game data is passed. **Step 9's conclusion still holds** for B |

**Next gates (human):** upload approval (Internal, code 3 only, release notes "Adds a Privacy Policy link to the main menu."); code-3 device catalog (SM-S911B supported, count similar to code 2) and a recheck of the Automatic protection telemetry control; separate rollout approval (owner-only Internal); then the S23 Play update without uninstalling, the Privacy browser/Back and offline checks, and the update smoke.

Raw evidence (build invocation and summary, redacted build-noise patch, manifest, config, signature output, generated APKs) is ignored under `Builds/Validation/Phase17Step12/`. The redacted patch replaces the local keystore path with a placeholder.

## Step 12 - Play upload, rollout and S23 update, 2026-11-19

Status: **functional result approved by ChatGPT review 2026-11-19, no rebuild**; Automatic protection detail-page telemetry readback completed the same day. The human performed all Console actions; the agent did read-only device checks and screenshot-gated ADB input.

### Play Console (human, readback)

| Check | Result |
| --- | --- |
| Release | New Internal release **`Internal B - 0.1.0 (3)`**, code **3 only**; code 2 shown **Not included**. Rolled out by the human: **Available to internal testers**, released 2026-11-19 15:43, "Not reviewed" (normal for Internal) |
| Preview | **0 errors, 1 warning**: no deobfuscation file (no R8/ProGuard; IL2CPP symbols are in the bundle) |
| Devices | Phone 8,426 / Tablet 4,797 / Car 10 / Chromebook 50 / XR 2 = **13,285**; **0 removed, 0 added** vs code 2. Release page later showed 13,286 (catalog drift) |
| Delivery size | 38.7 MB new install (-8.97 KB vs code 2); 18.7 MB update |
| App bundle explorer | Code 3: API 26+, target 36, arm64-v8a; **Supports 16 KB** |
| Protection overview | Installer checks **on**; Play Integrity API 0/7 and Billing protection 0/4 off; releases signed by Play. No telemetry-sharing control on the overview. **Detail page rechecked 2026-11-19** (App integrity now redirects to Protected with Play -> Automatic protection settings): lists only **Installer check** and **Manage store listing**; telemetry-sharing control **not shown** (not inferred disabled) |

### S23 update path (SM-S911B, Android 17 / API 37)

| Check | Before (code 2) | After (code 3) |
| --- | --- | --- |
| Version | 2 / 0.1.0 | **3 / 0.1.0**, updated 17:12:28 by **Play auto-update** (auto-update had not been disabled) |
| Installer / initiator | `com.android.vending` | **`com.android.vending`** |
| Signer | `66:25...DC:B0` + Play source stamp | **same Play app-signing certificate** + source stamp |
| First install time | 2026-11-16 22:22:21 | **unchanged** (update, not reinstall) |
| User 0 data inodes | CE 2185179 / DE 3086509 | **unchanged** (app data kept) |
| Declared permissions (`aapt2`) | `INTERNET`, `CHECK_LICENSE`, dynamic receiver | **identical** |
| User 10 (Work profile) | not installed | not installed |

`ACCESS_LOCAL_NETWORK` appears as granted in `dumpsys` but is **not declared** in either APK. On Android 17, apps targeting below API 37 receive implicit local-network access through `INTERNET` (split-permission flags); runtime enforcement changes at target 37. The grant does not establish actual LAN use.

### Update smoke (ADB input, screenshot-gated)

| Check | Result |
| --- | --- |
| Launch | Cold start, **no permission prompt**; Main Menu **MATCH 3 / Continue / Privacy Policy** |
| App data / save | Evidence supports an **in-place update with retained app data** (unchanged install time and data inodes) and **Level 5 available afterward**: Continue -> **Level 5, 24 / Purple 0/28 / 0** on code 3. The exact code-2 saved-level baseline is **unconfirmed** (the human's Level 5 sighting may have been after the auto-update); no repeat update required |
| Gameplay | One swipe -> **23 / Purple 3/28 / 300**; Menu -> Leave dialog -> Leave -> Continue still shown |
| Privacy online | Chrome opens `https://tugaykapucu.com/...` (logcat intent), live policy (Atik Gameworks, effective 2026-11-17); Android Back -> **same Main Menu with Continue** |
| Privacy offline | Airplane mode on (verified no network); tap -> Chrome `ERR_INTERNET_DISCONNECTED`; Back -> Main Menu; Continue -> fresh Level 5, swipe -> 23 / 3/28 / 300; Leave works. Airplane mode then **turned off and network confirmed** |
| Log triage | 632 app-PID lines: **1 AssetPackManager exception, 1 dex-finalizer assertion**, `libpenguin.so`, Swappy `libgame.so` lookup, 8 gralloc format `0x3b` probes: previously observed, **unexplained, with no functional impact observed during this smoke**. **No fatal-exception/fatal-signal/ANR matches in the captured logs**; app alive. AssetPackManager investigation stays open (Phase 20) |

- Chrome queued the offline page for "Load page later" (Chrome feature, not the game).
- Release B carry-overs met: Privacy -> browser -> Back -> Main Menu with save unchanged; offline Privacy tap does not affect the game; codes 1-3 consumed.
- Raw screenshots, logcat and both pulled base APKs are ignored under `Builds/Validation/Phase17Step12/s23-update/`.

## Step 13 - Play Console app setup for Closed testing, 2026-11-19/20

Status: **complete; approved by review 2026-11-20** (ledger-only, no blocking issue). The human entered and saved every answer in the Console; the agent proposed answers from recorded evidence and did not operate the Console. **Nothing was sent for review**; the saved changes wait in Publishing overview. Saved does not mean reviewed or published. The all-country setting does not activate Closed testing or start its clock.

| Item | Saved answer | Basis |
| --- | --- | --- |
| Privacy policy | Already set (Step 10), `https://tugaykapucu.com/galaxplode/privacy.html` | Step 10 |
| Sign in details (App access) | **No part of the app is restricted** | No accounts, payments, codes or other-device actions |
| Ads | **No ads** | No ads SDK; Ads/Purchasing disabled (Step 9) |
| Content rating | IARC questionnaire, category **Game**; every answer **No** (violence, fear, sexuality, gambling, language, substances, crude humor, digital purchases, user interaction, location sharing, miscellaneous). Result: ESRB Everyone, PEGI 3, USK All ages, IARC Generic 3+, no content descriptors | Abstract gem clearing; no characters, chat, purchases or location |
| Target audience | **13-15, 16-17, 18 and over**; no under-13 group, so the Families follow-up pages did not appear. This is **not a worldwide Families-policy exemption**: teenage groups may include children under local laws; the audience/listing review continues in Step 14 | Step 10 human audience decision |
| Government apps / Financial features / Health | **No / none / none** ("Rewards, points" and "Stress management, relaxation" deliberately not selected) | Not applicable to the game |
| Category and contact | **Game / Puzzle**; no tags; approved public contact email; no phone or website; external-marketing default unchanged | Plan: setup minimum; optimization is Phase 21 |
| Data safety | **No data collected; no data shared**; privacy URL as above; no badges | See assessment below |
| Closed countries | **All countries/regions** on track **Closed testing - Alpha** (track still inactive; no testers, release or review) | Human choice; only invited, opted-in testers can see a closed test |

### Data safety assessment

ChatGPT reviewed the proposal on 2026-11-19 and accepted **No collection / No sharing** as a **reasoned, evidence-based assessment of the inspected Release B**, with no code change or rebuild. The human then saved the form. Qualifications kept:

- **Installer check:** the inspected transfer of a constant package name to the Play Store over on-device IPC is assessed as not app collection/sharing. This is an **interpretation, not a Google exemption**; on-device transfers of user data to another app can count as sharing.
- **Telemetry:** **not shown; not verified disabled** (readbacks 2026-11-17 for A and 2026-11-19 for B, including the settings page). Its absence is not proof that telemetry is off.
- **Privacy button:** a fixed public URL with no player identifiers or game data, opened in the external browser (no WebView), is treated as browser navigation. This is not a general exemption for external-browser integrations; Vercel's website processing stays disclosed in the policy.
- **Android backup:** system-managed backup may include shared preferences; this is platform behavior, not app-implemented collection or synchronization. The policy's backup disclosure stays.
- **Version scope:** code 1 never rolled out; code 2 was the Step 9 artifact with the same practices; code 3 is the only version on Internal.
- **Reassess** if protection features, SDKs, browser parameters, hosting integration or synchronization change. Play developer support remains optional for the Play-protection interpretation.

### Observations

- The Closed testing page states that testers see the temporary name **`com.tugaykapucu.match3 (unreviewed)`** until app setup is complete and reviewed. This is a Play placeholder, not the build's `productName`; recheck its replacement after review (no particular date assumed) in Steps 14 and 16, because the plan requires that testers not see a technical placeholder.
- In-game title **MATCH 3** stays with Step 14.
- No repository code, settings, build or device change in this step.

## Release C - local build and validation, 2026-11-21

Scope approved by the human on 2026-11-20 (plan exception in `Docs/Phases/PHASE17_EXECUTION.md`): Galaxplode launcher icon, Main Menu title **GALAXPLODE**, next version code. Status: local build and checks complete; **awaiting review, the code-4-unused confirmation and the human's upload approval**. No upload, rollout or device action yet.

| Check | Result |
| --- | --- |
| Source commits | `038b862` plan exception; `1a6ae19` icon generator and Play Store graphics; `1265e8b` adaptive icon layers assigned; `2042c01` Unity's settled icon serialization; `07a379f` title **MATCH 3 -> GALAXPLODE** plus one-line/no-overflow test; **`ac41aee`** `AndroidBundleVersionCode` 3 -> **4**, the only change in that commit. `versionName` stays `0.1.0`; codes 1-3 are consumed |
| Human checks | Icon preview in Player Settings looked right; title checked in Play mode ("looks good") |
| Tests (after the title change) | Android active, Game view 1080 x 1920: EditMode **632 passed**; PlayMode **354 passed, 3 explicit timing skips, 0 failed**. The code-4 commit changes only the version code |
| Signing session | Human loaded the upload keystore in Publishing Settings; no password, keystore path or key material passed to the agent |
| Build | Step 12 guarded invocation with code 4 and **one added preflight: all 6 adaptive icon sizes use `Assets/Art/AppIcon` background and foreground**; explicit `subtarget = Generic`. **Succeeded, 0 errors, 1 warning** (disabled runtime Pipeline notice, as in B; B's 3 TextMeshPro notices did not recur; no PVRTC), 44 s |
| AAB | `Builds/Android/Phase17ReleaseC/Galaxplode-InternalC-0.1.0-v4.aab`, **61,428,529 bytes**, SHA-256 **`6d8708e5d23aea367d1e4193c9f95972c77b9aefdbb9c7249d3a8839ce553a7a`**; IL2CPP backup folder kept beside it |
| Bundle | `bundletool validate` passed; built by bundletool 1.18.3; config `PAGE_ALIGNMENT_16K` |
| Signature | `jarsigner -verify`: jar verified; signer `CN=Atik Games`, SHA-256 `50:85...54:17` (upload certificate). Same warning categories as B; the extra JarInputStream lines are the new icon density files |
| Manifest | **Identical to code 3 except `versionCode="4"`** |
| Icon resources | `aapt2`: application icon `mipmap-anydpi-v26/app_icon.xml` (and `app_icon_round.xml`) = adaptive icon with `ic_launcher_background` / `ic_launcher_foreground`, each in 6 densities (81-432 px; code 3 had only 108 px). xxxhdpi layers are **pixel-identical** to the source PNGs; rendered contact sheet shows the Spectrum Core gem on navy at every density |
| Legacy fallback | `mipmap-mdpi-v4/app_icon.png` (96 x 96, Unity logo) is **byte-identical to code 3's**. Android 8+ resolves the `anydpi-v26` adaptive icon first and minSdk is 26, so it is not expected to display; S23 check after the Play update confirms what users see |
| Native / symbols | 7 arm64-v8a libraries; 7 `.so.sym` public symbol files in the bundle |
| 16 KB static | All 7 libraries pass the LOAD-alignment and RELRO checks; generated arm64/API-36 APKs pass `zipalign -c -P 16 -v 4`. Runtime 16 KB untested |
| Cleanup | Signing flag/path/alias and both passwords cleared through the Editor API (placeholder `'{inproject}: '`, exact match with B). Build-noise diff has the same changed lines as B. Human closed Unity; Editor exit confirmed; only the four known build-noise files restored from `ac41aee`; human reopened. Readback: code 4, ETC2/Generic, AAB release, Public symbols, Diagnostics off, signing off/empty, no preloaded assets, 6/6 adaptive icons, SampleScene clean, **0 Console errors/warnings**, git clean |
| B -> C Data Safety delta | Runtime diff `60dc806`..`ac41aee`: icon textures, SampleScene title text, ProjectSettings (icons, version code), one PlayMode test. **No production script, package or lockfile change**; manifest unchanged apart from the version code. **Step 9 / Step 13 conclusions still hold** for C |

The Step 13 observation "in-game title MATCH 3 stays with Step 14" is superseded by this release.

**Next gates (human):** confirm code 4 is not listed in Play Console; upload approval (new Internal release, code 4 only); separate rollout approval; then the S23 Play update without uninstalling, with icon, title, Privacy and progression checks. Closed testing starts only after Release C passes Internal validation and is approved.

Raw evidence (build invocation and summary, redacted build-noise patch, manifest, config, signature output, generated APKs, `aapt2` badging and icon XML, extracted icon PNGs and contact sheet) is ignored under `Builds/Validation/Phase17ReleaseC/`.

## Release C - Play upload, rollout and S23 update, 2026-11-21

Status: **Internal validation complete; awaiting review and the human's decision on Closed testing.** Closed testing has not been started.

| Check | Result |
| --- | --- |
| Code 4 unused | Human confirmed in Play Console before upload. Uploading consumed code 4; any further build is code 5 or higher |
| Upload (human) | New Internal release with `Galaxplode-InternalC-0.1.0-v4.aab` only; notes "New Galaxplode app icon and main menu title." Preview: **1 warning**, no deobfuscation file (same as A/B; IL2CPP, no R8). Bundle row identical to B (Enhanced, 26+, target 36, arm64-v8a). Device changes **0 added / 0 removed** in every form factor (catalog total 13,292 vs 13,285 at B's preview: catalog drift). Size for new installs 39.2 MB (**+484 KB**, matching the added icon densities); **size for updates 993 KB**. Code 3 not carried into the release |
| Rollout (human) | Performed by the human. **Directly observed only on the device:** Play delivered code 4 to the S23 on 2026-11-21. Console readback by the human, 2026-11-21: Internal release **`4 (0.1.0)`, Available to internal testers**, 1 version code (4), last updated **Nov 21 5:27 PM** (Console display time), status **Not reviewed** (as shown for this release; not a claim that Internal releases are never reviewed), **13,293** supported devices. Consistent with the device's `lastUpdateTime` 17:32 |
| S23 install | `versionCode=4`, `versionName=0.1.0`, installer and initiator `com.android.vending`, `lastUpdateTime` 2026-11-21 17:32 (device time, UTC+3); **`firstInstallTime` unchanged (2026-11-16)**: in-place update, not reinstalled |
| Installed APK | Pulled `base.apk`: Play app-signing certificate SHA-256 `66257f76...26dcb0`, **same as code 3**; label Galaxplode; icon `mipmap-anydpi-v26/app_icon.xml`; permissions identical to code 3 (`INTERNET`, dynamic receiver, Play-added `CHECK_LICENSE`; Android 17 implicit `ACCESS_LOCAL_NETWORK`, shown by Settings as "Nearby devices") |
| Icon | Settings App info shows the **Spectrum Core gem on navy** in Samsung's mask, not the Unity logo. Samsung placed the launcher shortcut in Gaming Hub (Samsung behavior for apps listed as games) |
| Title | Main Menu shows **GALAXPLODE** on one line, unclipped, at launch and after leaving a level |
| Progression | Continue opened **Level 6** (orange 0/30, 26 moves, seed 314): the unlock persisted through the update. The exact pre-update state was not captured, so this shows retained data, not a specific baseline |
| Gameplay | One orange swap: moves 26 -> 25, goal 3/30, score 900. Menu -> "Leave level?" -> Leave returned to the menu |
| Privacy | Privacy Policy opened the published policy in Chrome (Atik Gameworks, effective 2026-11-17); Back returned to the game menu; the menu screenshots at launch, after leaving the level and after Back are byte-identical. Offline Privacy **not repeated for C**: the offline browser/Back result is **Release B's evidence (Step 12)**, carried forward because the C delta is cosmetic (no script, package or manifest change) |
| Logs | Cold launch 322 ms. **No observed failure and zero relevant matches** for fatal exception, fatal signal, tombstone or app ANR **during the captured window** (smoke start 17:48:38 device time to capture); this does not cover time outside that window. Every app warning/error signature (gralloc format 59, Swappy `libgame.so` lookup, AssetPackManager class lookup, dex finalizer, back-callback notice) was **previously observed in Step 12**; unexplained, with no functional impact observed during this smoke |

Raw evidence (8 screenshots, full and app logcat, pulled `base.apk`) is ignored under `Builds/Validation/Phase17ReleaseC/s23-update/`.

**Code-4 Console readbacks (human), 2026-11-21, required before Step 16:**

- App bundle explorer, code 4, Memory page size: **"Supports 16 KB"** (with Google's standard caveat about undetected libraries or code assuming a page size). Runtime 16 KB remains untested on a 16 KB device.
- Protected with Play overview: Automatic protection **1 of 1, Installer checks on**; Play Integrity API 0 of 7 ("not integrated"); Play Billing protection 0 of 4; releases signed by Play. **Automatic protection settings detail page** lists only **Installer check** and **Manage store listing**; anti-tamper and the telemetry-sharing control are **not shown** (same as code 3; not shown is not verified off). No setting changed. The Step 13 Data safety assessment therefore carries to code 4 for Closed.

**Next gates (human), in plan order:** Step 14 minimum truthful store listing (screenshots from C, Play icon, feature graphic); Step 15 Closed-test cohort preparation; Step 16 Closed launch, promoting the **verified code 4** (separate approval, Google review). Release B stays recorded as verified.

## Step 14 - minimum truthful store listing, 2026-11-21

Status: **listing saved by the human; nothing sent for review.** The agent prepared the text and graphics in the repository and the human entered and saved them in the Console. Saved is not reviewed or published.

| Item | Result |
| --- | --- |
| Listing text | en-US default listing saved from `Docs/Release/StoreListing-en-US.md` (`baa5f52`, approved in review): name **Galaxplode**, 78-character short description, 785-character full description. Every claim is mapped to Release C evidence in that file |
| Graphics | Play icon 512 x 512, feature graphic 1024 x 500, four 1350 x 2400 phone screenshots of Release C on the S23 in the approved order (gameplay first, Main Menu last); provenance in `Docs/Art/README.md` |
| AI asset declaration | Human ticked Play's AI-generated label for the icon, the feature graphic and all four screenshots, because they show or are built from the AI-assisted Phase 11 tile art. Self-declaration; can be changed later |
| PC form factor | Publishing overview listed the draft change "Form factor Google Play Games on PC set to opted-in" (Step 8 had recorded PC absent from Form factors; when the opt-in happened is unknown). Form factors showed it **Active**, with "Opt-in" and "Release ... to a testing track" ticked (code 4 counted). PC is out of scope for Phase 17 (plan: opt out where Play allows), so the human **opted out** on 2026-11-21. The dialog said the change is published immediately and only affects Google Play Games on PC. Readback: PC no longer Active, "Opt-in" unticked, 1 of 4 complete; **Remove** not clicked (opting back in stays possible) |
| Android XR | Form factors shows **Active**. It was not in the draft change list; Android XR's documentation describes this default availability for phone apps ([package and distribute](https://developer.android.com/develop/xr/package-and-distribute)). **Active does not mean tested: untested on XR**; no XR work for this launch; left unchanged |
| Publishing overview | Before the opt-out the full page read "Changes not yet submitted for review. To send changes for review, complete the required steps in the app dashboard", listing the Closed countries, the en-US listing, Step 13 App content, the PC opt-in and the Puzzle category. The Test and release summary briefly showed "You have no unpublished changes"; this contradicted the full page and is unexplained. The human does not remember any submit action, and the full page is taken as authoritative. After the opt-out the Publishing overview was **not read back**; the Form factors readback is the evidence for the opt-out. The "Phones, Tablets, Desktop (Googlebo..." selector on Test and release is a device-type view filter, not the PC opt-in |
| Dashboard | **Draft app**; testers still see the temporary name **`com.tugaykapucu.match3 (unreviewed)`**; Production inactive. Remaining tasks are Closed-test tasks: countries, testers, create and preview the release, **send it to Google for review**. Production access needs a Closed test with **at least 12 opted-in testers for at least 14 days** (0 opted in now) |

The pending listing and App content changes are expected to go to Google together with the Closed release in Step 16; the temporary name should be replaced only after that review.

**Next gates (human):** Step 15 Closed-test cohort preparation (15-20 testers, above the 12 minimum); Step 16 Closed launch of the verified code 4 (separate approval, Google review).

## Step 16 - Closed release submitted and published, 2026-11-22

Status: **submitted while recruiting; published.** Exception approved 2026-11-22 (human; ChatGPT and Codex reviews): submit before the cohort is complete, reusing the verified code 4. The human performed every Console action; the agent read back each screen and did not operate the Console. **The Phase 17 clock has not started** (0 qualifying opt-ins observed; it needs at least 12 eligible accounts opted in, none still in Internal), and the 14-day production-eligibility requirement is not met.

| Item | Result |
| --- | --- |
| Release | Closed testing - Alpha, **`4 (0.1.0)`**, added from the library (no upload, no rebuild), full rollout. AAB SHA-256 `6d8708e5d23aea367d1e4193c9f95972c77b9aefdbb9c7249d3a8839ce553a7a`, version commit `ac41aee`. Release notes (en-US): "First closed test of Galaxplode: six puzzle levels and four special gems." |
| Release preview | 0 errors; **1 warning**, no deobfuscation file (same as Internal); bundle row Enhanced, API 26+, target 36, 4 screen layouts, arm64-v8a, 5 required features; 39.2 MB for new installs (same as the Internal C preview) |
| Testers | Email list **Galaxplode closed testers**, **1 address** (invite count 1; not owner-controlled); **Galaxplode Internal - Owner not selected** on Closed, so the S23 stays on Internal only. Feedback channel set to the owner's chosen email (not recorded here) |
| Pre-submit quick checks | Two issues. (1) **Advertising ID declaration missing** (required for apps targeting Android 13+): human declared **No**. Evidence: code-4 manifest has no `AD_ID` permission (only `INTERNET` and Unity's dynamic-receiver permission; Play adds `CHECK_LICENSE`), no ads SDK, Ads/Purchasing disabled (Step 9). (2) **Required hardware feature** `android.hardware.screen.portrait` (implied by the portrait-locked activity; `aapt2` badging: "one or more activities have specified a portrait orientation"), listed under User experience as limiting Phone, Tablet, Desktop and Android XR availability. **No change**: the game is portrait by design and code 4 already supports 13,293 devices; making it optional needs a manifest change and a rebuild. After (1), the checks passed and this notice no longer blocked sending |
| Final Publishing overview (before sending) | "Your changes can now be sent for review." Closed release, countries (177 plus rest of world, unsync from production), Resume track, testers, feedback channel, en-US listing, App content (rating, audience 13+, privacy URL, ads, Data safety, Health), category Puzzle; declarations Sign-in, Advertising ID, Government apps, Financial features. **No PC change** and no Internal change |
| Submission (human) | **Submission 1, 15 changes**, source Play Console, submitted **Nov 22, 2026, 12:14 PM**; status **Published on Nov 22, 2026, 12:22 PM** (Console display times; timezone not shown). Target audience shown as "13 - 2147483647" (13 and over) |
| Post-publication readback (2026-11-22) | Closed testing - Alpha **Active**, 178 countries/regions; **`4 (0.1.0)` Available to selected testers**, 1 version code, released Nov 22 12:22 PM. Testers tab now offers the Join on Android / Join on the web links (not recorded). The app name now shows **Galaxplode**; the temporary `com.tugaykapucu.match3 (unreviewed)` name is gone. The track summary header lists "Phones, Tablets, Desktop, Google Play Games on PC, Android XR"; read as the track's form-factor scope, not a PC opt-in. Form factors recheck after publication (2026-11-22): Google Play Games on PC **not Active**, "Opt-in" unticked, 1 of 4 complete (unchanged from the opt-out); Android XR Active |
| Opt-ins | First observed opted-in count: **1** (Dashboard, 2026-11-22), the one invited non-owner tester, confirmed by the owner. Qualifying count toward the 12: **1** |

**Next (human):** keep recruiting; add each person to **Galaxplode closed testers** and send Message 2 from `Docs/Release/ClosedTestCohort.md` toward at least 12 non-owner testers. Step 17 uses the second phone with a separate account that never joined Internal.

## Phase 18.4.4 - privacy revision for the sound setting and provisional Data safety reassessment, 2026-12-17

Status: the game-repo template has been revised with the wording approved on 2026-12-17 (Codex review; ChatGPT approval relayed by the human). **Published 2026-12-17** after the human's explicit push authorization, effective **December 17, 2026**, and verified live (see Website publication below). No Play Console action was taken.

| Item | Record |
| --- | --- |
| Trigger | Phase 18.4 adds one persisted local preference, `Match3.SoundMuted.v1` (`SoundPreference`, integer 1 = off, 0 = on). It is written only when the player changes the sound setting. If absent, sound defaults to On. With `Match3.Progression.v1`, these are the only two `PlayerPrefs` values in production code |
| Source delta since code 4 (`ac41aee`) | `Packages/` and `ProjectSettings/` unchanged. No networking, identifier or vibration API added to production scripts. Audio uses built-in `AudioSource`/`AudioListener` with bundled original WAVs. The sound preference has no upload path |
| Live policy before revision | `https://tugaykapucu.com/galaxplode/privacy.html` checked 2026-12-17 10:28 UTC: HTTP 200, no redirects, 7,108 bytes, byte-identical to website source `public/galaxplode/privacy.html` (SHA-256 `fafb48742a3e7d30ed9d97620f8f27f67830826fae3b71ef66bb0957bbec489f`, unchanged since `d6d7b1f`). Template and website body text were identical apart from the publication differences |
| Approved wording | Heading **Saved progress, sound setting and Android backup**. New paragraph: "In versions that include a sound setting, Galaxplode saves your choice (sound on or off) in the app's preferences when you change it." The backup paragraph refers to "saved progression and any saved sound setting". Retention: "Clearing Galaxplode's app data resets local progression and restores the default sound setting (On) in versions that include it." The reset is no longer described as permanent, because Android backup or transfer may restore preferences. The wording is version-aware, so it stays accurate for code 4 |
| Preserved | No-account and analytics statements, Google Play licensing, Android backup/device-transfer and restore disclosures, correspondence retention, audience, webpage hosting, changes policy and contact |
| Website publication | **Published.** Single-file commit **[`4bb226a`](https://github.com/tugayapucu/tugaykapucu.com/commit/4bb226a72afa686aaf249cc055313d7989d06213)** in `tugayapucu/tugaykapucu.com` ("Update Galaxplode privacy policy for sound preference"): only `public/galaxplode/privacy.html`, +15/−10, effective date December 17, 2026. Normal fast-forward push `2181fdc..4bb226a` to `main` at **2026-12-17 11:48:45 UTC**, after the human's explicit authorization. This triggered the Vercel production deploy. The privacy URL is unchanged, so no Console URL change is needed |
| Live verification | `https://tugaykapucu.com/galaxplode/privacy.html` first served the new content at **11:49:37 UTC** (the previous version until 11:49:21). Verified at **2026-12-17 11:49:47 UTC**: **HTTP 200**, no redirects, `text/html; charset=utf-8`, **7,466 bytes**, SHA-256 **`1452e88ecfc71688cc88dd6316b72e6f65b6b9ed68bf7f35b53b51c6158553d8`**, byte-identical to the committed `4bb226a` file. Content checks passed: effective date, sound-setting heading, version-aware disclosure, "any saved sound setting" backup sentence, reset sentence without "permanently", uninstall/backup restore and platform-backup statements, contact section, no draft banner |
| Data safety | **No declaration change is currently expected** from the source changes. The current answer stays **No data collected; no data shared**. The sound setting is processed only on the device, and Android-managed backup is existing platform behavior already qualified above. **Provisional** until Phase 18.5 verifies the actual code-5 artifact: manifest and permissions against code 4, backup configuration and rules, included SDKs and service configuration, analytics and crash-reporting settings, and the Play protection/telemetry readback. Record any absent telemetry control as **not shown — state unverified**; an unavailable control is not proof it is disabled |
| Store listing | No sound-related claims in `StoreListing-en-US.md` or `ClosedTestCohort.md`. The store-listing accuracy gate before Closed Testing promotion remains |

## Release D - version and baseline, 2026-12-19

Status (updated 2026-12-19): **version set locally; two signed builds made and checked locally (see the next three sections); upload and rollout not started.** Each gate needs separate human approval. The Phase 18 feature freeze applies: the twenty-level campaign and balancing, progression v2, core mechanics, presentation, audio and Settings.

| Item | Record |
| --- | --- |
| Version code | The human checked Play Console on 2026-12-19: the highest uploaded version code is **4 (0.1.0)**, and **code 5 is unused**. Codes 1-4 are consumed |
| Intended release | **0.1.1 (5)**, package `com.tugaykapucu.match3`, same upload certificate (`CN=Atik Games`, SHA-256 `50:85...54:17`) |
| Regression-tested source | **`9e91bc8`**. The official Phase 18 baseline (18.5 Step 6, accepted 2026-12-19): **858 EditMode passes, 540 PlayMode passes, three expected Explicit frame-rate skips, zero failures (1,398 passes)**. Restart WatchList passed; no Input System or FMOD entries. Evidence: ignored `Builds/Validation/Phase18_5/step6_full_regression/` (`EditMode.xml` `9af0ea78...6870`, `PlayMode.xml` `96725887...adee`) |
| Baseline push | With explicit human authorization, `e9b2cf5..ee56e32` was pushed to GitHub `main` as a normal fast-forward on 2026-12-19 (six commits: `59e0910`, `c703e64`, `927b8c2`, `ef5017f`, `9e91bc8`, `ee56e32`). `git ls-remote` confirmed `ee56e32`. `ee56e32` changes only documentation, so `git diff 9e91bc8 ee56e32 -- Assets Packages ProjectSettings` is empty |
| Version commit | **`7a7ad9c`** "Set Android release version to 0.1.1 (5)": `bundleVersion` 0.1.0 -> **0.1.1** and `AndroidBundleVersionCode` 4 -> **5**, the only changes (2 lines in `ProjectSettings.asset`). Set through the Editor API and saved. Readback: 0.1.1 / 5; package, IL2CPP Release, ARM64, min API 26 / target 36, Portrait, Android AAB release (not development), ETC2/Generic, public symbols in the bundle and empty signing fields are all unchanged. Console: no errors or warnings. Local, not pushed |
| Signed build | **Done 2026-12-19; see the sections below.** Planned at the time: the Release C guarded invocation with code 5 / 0.1.1 and explicit `subtarget = Generic`. The planned output is `Builds/Android/Phase18ReleaseD/Galaxplode-InternalD-0.1.1-v5.aab` (must not already exist); evidence goes in ignored `Builds/Validation/Phase18ReleaseD/` |
| Artifact checks | **Done 2026-12-19; see the sections below.** Planned checks: bundletool validation; signature and upload certificate; manifest and permissions against code 4 (`INTERNET`, `ACCESS_LOCAL_NETWORK` evidence); backup configuration and rules; SDKs and service settings; analytics and crash reporting; Diagnostics (settings only unless an artifact marker is found); native libraries, symbols and 16 KB static alignment (runtime 16 KB untested); adaptive icons; the Fredoka font distribution gate |
| Data safety | **Provisional; no declaration change is expected.** The answer stays **No data collected; no data shared** until the actual code-5 AAB is inspected and the human reads back Play protection/telemetry. The 18.4.4 row above names `Match3.Progression.v1`. Code 5 stores progression under **`Match3.Progression.v2`** (one-time reset, 18.5 Step 3) alongside `Match3.SoundMuted.v1`, and an unused v1 value remains on updated devices. All values stay on the device. The privacy policy's description (one local progression number, a sound setting, Android backup) was reviewed in 18.5 Step 3 and remains accurate |

## Release D - original artifact (superseded, NOT FOR UPLOAD), 2026-12-19

Status: **superseded; read-only; NOT FOR UPLOAD.** The human treated Fredoka licence packaging as a release gate. This AAB packages the generated Fredoka font data but not its copyright notice or licence. It was never uploaded, so code 5 was not consumed.

| Check | Result |
| --- | --- |
| Source | `6f5ed4b` (build source = `7a7ad9c` = regression-tested `9e91bc8` plus the two version fields) |
| Signing session | The human loaded the upload keystore in Publishing Settings; no password, keystore path or key material passed to the agent |
| Build | Guarded invocation with explicit `subtarget = Generic`. 14:48:52Z-14:50:26Z (**93.4 s**). **Succeeded, 0 errors, 4 warnings**: Pipeline disabled (no RuntimePipelineConfig asset; as B and C) and 3 TextMeshPro large-method notices (as B). Console info only: Default Volume Profile notice, "1 URP assets included in build" |
| AAB | `Builds/Android/Phase18ReleaseD/Galaxplode-InternalD-0.1.1-v5.aab`, **64,803,306 bytes**, SHA-256 **`f9233dec36c2fcdd71709db19ae3c7d10723fc45f5c9c49f67d130324e88d0f0`** (+3,374,777 bytes / +5.5% over code 4) |
| Checks passed | `bundletool validate`; jar verified; upload certificate `CN=Atik Games` `50:85...54:17`; manifest identical to code 4 except `versionCode="5"` / `versionName="0.1.1"`; `INTERNET` and the dynamic-receiver permission only (`ACCESS_LOCAL_NETWORK` not declared); no backup attributes (platform default, as code 4); `classes.dex` byte-identical to code 4, with no Firebase, analytics, ads, Unity Services, crash-reporting or Integrity classes; services and Diagnostics off in settings; the same 7 arm64 libraries as C with 7 public symbol files; 16 KB static checks passed; 15 icon resources byte-identical to C |
| Versus code 4 | 497 vs 462 entries (+37, -2). The growth is Phase 18 scene data (`sharedassets0` splits) and a new 829 KB `sharedassets0.resource` (the sound effects); `libil2cpp` +66,720 and `libunity` +84,288 bytes |
| Licence gap | The Fredoka `.ttf` files are **not** packaged. The generated Fredoka SDF font assets and atlases **are** packaged. The Fredoka copyright notice and OFL text were **absent** (the only OFL text belongs to Unity's Liberation Sans/Arimo, also in code 4) |
| Signing cleanup | Cleared through the Editor API at 14:51:03Z. At 14:54:31Z the in-memory keystore name was non-empty again (a 44-character value, never read or printed); the custom flag, alias and passwords stayed off and empty, and the file on disk kept only the placeholder `'{inproject}: '`. The probable source was the Project Settings window left open on Publishing Settings. The agent closed it and re-cleared at 14:55:14Z; all fields stayed empty |
| Build noise | Only the four known files changed: a subset of Release C's noise. After the human closed Unity, only those files were restored from `7a7ad9c` and matched the pre-build snapshot |
| Preservation | Marked read-only beside `SUPERSEDED-NOT-FOR-UPLOAD.txt`. Evidence in ignored `Builds/Validation/Phase18ReleaseD/` (`SHA256SUMS.txt`: 22 entries, all verified) |

## Release D - Fredoka licence correction, 2026-12-19

| Item | Record |
| --- | --- |
| Commit | **`6779779`** "Package Fredoka copyright and OFL licence". Exactly four added files: `Assets/StreamingAssets.meta`, `Assets/StreamingAssets/Licenses.meta`, `Assets/StreamingAssets/Licenses/Fredoka-OFL.txt` and its `.meta` (GUIDs `768def24...`, `ad5f73fa...`, `fd3d3632...`) |
| Provenance | Byte copy of the existing `Assets/Fonts/Fredoka/OFL.txt` (`d874b8c`). That is the file from google/fonts `ofl/fredoka/` at pinned commit `a60a77e14f28abd4ef243a1b5dfc48df0cec5205`, which `GenerateFredokaStatic.py` hash-checks. It was re-fetched from that pinned URL on 2026-12-19 and is byte-identical |
| Content | "Copyright 2016 The Fredoka Project Authors (https://github.com/hafontia/Fredoka-One)" followed by the complete SIL Open Font License 1.1. **4,388 bytes**, 93 lines, LF, SHA-256 **`5c9e7eee5c6b25f4b05b8d53b2e470ea4962f9ced742d044a98f7d95d1375bab`**, unmodified |
| Impact | No production C#, scene, prefab, font asset, atlas, material, setting or gameplay change. No credits screen. Unity copies `StreamingAssets` into the package unchanged, and nothing reads the file at runtime. A forced reimport left the `.meta` unchanged |

## Release D - Revision 2 artifact (sole upload candidate), 2026-12-19

Status: **all local checks passed; the sole Release D upload candidate, pending separate upload approval.** Data safety remains provisional.

| Check | Result |
| --- | --- |
| Source | **`6779779`** (= `6f5ed4b` plus the licence files only). Version **0.1.1 (5)** |
| Signing session | The human loaded the upload keystore and closed Project Settings before the build. The preflight refuses to build if a Project Settings window is open |
| Build | Guarded invocation with explicit `subtarget = Generic`. The preflight also checked the licence hash, that the superseded AAB is present, and no overwrite. 16:38:08Z-16:38:47Z (**39.2 s**, incremental). **Succeeded, 0 errors, 1 warning** (Pipeline disabled). The TextMeshPro notices did not recur because the IL2CPP output was reused |
| AAB | `Builds/Android/Phase18ReleaseD-r2/Galaxplode-InternalD-0.1.1-v5-r2.aab`, **64,805,533 bytes**, SHA-256 **`853194645de132331a6070ba1b0231d5325d0158ee019196b01e7cff2d5f8557`** |
| Bundle and signature | `bundletool validate` passed (bundletool 1.18.3, `PAGE_ALIGNMENT_16K`); jar verified (496 JarInputStream ordering lines, +1 for the licence entry); upload certificate `CN=Atik Games`, SHA-256 `50:85...54:17`, same as Release C |
| Manifest | **Byte-identical to the original D manifest**, i.e. code 4's apart from `versionCode="5"` / `versionName="0.1.1"`. Min API 26, target 36, portrait, label Galaxplode. Permissions `INTERNET` and the dynamic-receiver permission only. No backup attributes (platform default). Only the androidx startup provider |
| SDKs and services | `classes.dex` byte-identical to the original D (and code 4). No analytics, ads, crash-reporting, Unity Services or Integrity SDK. Unity Analytics, Cloud Diagnostics, engine diagnostics, Performance Reporting, Ads and Purchasing are off (settings only). No network API in the production scripts |
| Native and symbols | `libil2cpp`, `libunity`, `libgame`, `lib_burst_generated`, `libc++_shared` and `libmain` byte-identical to the original D. 7 public symbol files in `BUNDLE-METADATA` |
| 16 KB (static) | All 7 libraries pass the LOAD-alignment and RELRO checks; the generated arm64/API-36 APKs pass `zipalign -c -P 16`. Runtime 16 KB compatibility is **untested** |
| Icons | All icon resources byte-identical to the original D and code 4 |
| Licence | `base/assets/Licenses/Fredoka-OFL.txt` in the AAB, and `assets/Licenses/Fredoka-OFL.txt` in the generated `base-master.apk`. Each is 4,388 bytes with SHA-256 `5c9e7eee...1375bab`, byte-identical to the pinned source: the copyright line and the complete OFL 1.1 through its closing clause |
| Versus original D | 498 vs 497 entries. Added: the licence file. Two hash-named data files renamed with identical content. `BundleConfig.pb` and `base/assets.pb` add `**.txt` to the uncompressed globs. `boot.config` (`build-guid`), `globalgamemanagers` (60 bytes) and `unity_app_guid` hold per-build IDs. Signature metadata changed. **`libswappywrapper.so` and its `.sym` differ** (same size and section table; new build ID and code bytes). This library has differed in every AAB (B, C, D, r2), so it is rebuilt each time rather than a content change. All scene data, the dex, the manifest and the other native libraries are byte-identical |
| Size | +2,227 bytes over the original D |
| Signing cleanup | Cleared at 16:40:00Z with no Project Settings window open. The delayed readback at 16:40:27Z found the custom flag off and the path, alias and both passwords empty. The file on disk held only the placeholder |
| Build noise and Editor | Build noise byte-identical to the original D. The human closed Unity; only the four known files were restored from `6779779` and matched the snapshot. After reopening: 0.1.1 (5), all Android release settings unchanged, signing empty, licence GUID retained, SampleScene clean, Console with MCP startup entries only, git clean |
| Evidence | Ignored `Builds/Validation/Phase18ReleaseD-r2/` (`SHA256SUMS.txt`: 18 entries, all verified), including the invocation, build summary, redacted build-noise patch and Editor log slice, manifest, signature, certificate, 16 KB, APK set and the entry and licence comparison |

**Remaining Release D gates (each human-approved):**
1. Push to GitHub.
2. Explicit approval of the r2 AAB for upload.
3. Internal testing upload (consumes code 5), then a separate rollout approval.
4. Manual Play protection and telemetry readback.
5. Final Data safety assessment. It stays provisional until then.
6. S23 progression record before the update, then the in-place update checks: reset into `Match3.Progression.v2`, the menu on OLED, audio, touch and Settings.
7. Store listing and screenshot updates: twenty levels, `04-MainMenu` recaptured.
8. Closed testing promotion.
9. LG G7 validation and the Phase 18 closeout.

The official 1,398-pass baseline, the feature freeze and the Restart recurrence trigger against `ba282de` remain in force.

## Release E - signed build and local validation, 2026-12-24

Status at build time: **built, signed, locally verified and accepted by the human on 2026-12-24. Not uploaded or deployed.** Code 6 was confirmed unused by the human in Play Console and was not yet consumed. Later publication: see the last section.

| Check | Verified result |
| --- | --- |
| Identity | **0.2.0 (6)**, package `com.tugaykapucu.match3` |
| Source | **`44dbbf33b9d1e57dd29b69df6085a8d374bc18e8`**: under `Assets`, `Packages` and `ProjectSettings` this is the regression-tested `ef12ca4` plus the two version lines in `ProjectSettings.asset` |
| AAB | `Builds/Android/Phase18ReleaseE/Galaxplode-InternalE-0.2.0-v6.aab`, **67,134,996 bytes**, read-only, SHA-256 **`34e89b9c11f79bbd57e256ecccef2a4432fa2d9160eecb6e26c67dd89e158743`** |
| Build | 10:27:40Z-10:29:16Z (**95.3 s**), explicit `subtarget = Generic`. **Succeeded, 0 errors, 4 warnings**, all known and non-blocking: Pipeline disabled (no RuntimePipelineConfig asset) and 3 TextMeshPro large-method notices. The original Release D build had the same four |
| Bundle and signature | `bundletool validate` passed (tool 1.17.2; bundle built with 1.18.3, `PAGE_ALIGNMENT_16K`); jar verified; upload certificate identical to Release D (`CN=Atik Games`, SHA-256 `50:85...54:17`) |
| Manifest and permissions | Identical to Release D Revision 2 except `versionCode="6"` / `versionName="0.2.0"`. Permissions: `INTERNET` and the dynamic-receiver permission only |
| Java code and resources | `classes.dex` and all 344 Android resources (icons included) byte-identical to Release D |
| Native and symbols | The same 7 arm64-v8a libraries, with 7 public symbol files. `libgame`, `libmain` and `libc++_shared` are byte-identical to Release D; `libil2cpp`, `libunity`, `lib_burst_generated` and `libswappywrapper` differ. A symbol-name comparison found no added analytics, ad, crash-reporting or web-request symbols |
| 16 KB (static) | All 7 libraries pass the LOAD-alignment and RELRO checks; both generated arm64/API-36 APKs pass `zipalign -c -P 16` |
| Fredoka licence | `base/assets/Licenses/Fredoka-OFL.txt`, 4,388 bytes, SHA-256 `5c9e7eee...1375bab`, byte-identical to the pinned source |
| Music | Cosmic Cruise is packaged. `sharedassets0.resource` grew by **1,467,328 bytes**, exactly the track's import size (**+1,449,715 bytes** compressed in the bundle) |
| Unused audition tracks | Excluded: neither track name appears in the package, and Cosmic Cruise alone accounts for all the added streamed audio |
| Size against Release D | 64,805,533 -> 67,134,996 bytes: **+2,329,463 (+3.6%)**. Main measured parts, compressed: music +1,449,715 and `libunity` +624,052 |
| Signing cleanup | The human loaded the keystore; no password, keystore path or key material passed to the agent. Cleared at 10:29:41Z; the 10:30:30Z readback was empty |
| Editor cleanup | Only the four known build-noise files changed. With Unity closed, they were restored from `44dbbf3` and matched the pre-build snapshot. After reopening: 0.2.0 (6), signing empty, Run In Background off, SampleScene clean, no Console errors or warnings, git clean |
| Evidence | Ignored `Builds/Validation/Phase18ReleaseE/`: 23 entries, all verified; `SHA256SUMS.txt` SHA-256 `41a61a292bb74ae9b5ed4b84d8e91fe29d637b638fb4ac89cfd401f17c211e86` |

**Assessment, not a measured split:** the `libunity` growth (+1,478,848 bytes uncompressed) appears to be mostly particle, sprite-mask, trail and line renderer engine code, judging by the added symbol names.

**Not verified:**
- **Physical 16 KB runtime compatibility remains untested.** The 16 KB results above are static only.
- Release E has not run on any device. The in-place update, touch, audio, hint and performance checks are pending.
- Data safety and Play's own processing of code 6 (protection and telemetry readbacks) are open.

**Baseline and standing rules:**
- The official regression baseline is **1,556 passes** at `ef12ca4` (950 EditMode, 606 PlayMode, three expected Explicit skips, zero failures). No tests were rerun for this build.
- The final feature freeze stays active; new requests go to the post-release backlog.
- Progress stays in `Match3.Progression.v2`, without another progression reset.
- The mandatory Restart recurrence trigger against `ba282de` and all WatchList entries remain in force.

## Release E - artifact acceptance and privacy policy publication, 2026-12-24

Status: **artifact accepted; policy published and verified live.** No Play Console action was taken, and no Data safety answer was changed.

| Item | Record |
| --- | --- |
| Artifact acceptance | The human accepted the Release E AAB (SHA-256 `34e89b9c...8743`) as the upload candidate |
| Repository sync | With human authorization, `d95d2ad..33f5217` was pushed to GitHub `main` as a normal fast-forward: version commit `44dbbf3` and ledger commit `33f5217`. `git ls-remote` confirmed `33f5217` |
| Policy source | The approved draft `Docs/Release/PrivacyPolicy/index.html` (`61988c4`). The "Saved progress" and "Retention" sections match it exactly. The other sections match the previous live page, including the public contact address; only the effective date changed there. The repository copy stays a marked draft template |
| Wording | Separate, locally stored Sound and Music settings; Music first saved automatically from Sound unless a valid choice exists; independent afterwards; backup, restore, retention and deletion of both; older versions have only Sound; clearing app data returns to Sound On and Music On. Checked against `SoundPreference.InitializeFrom` |
| Website commit | **`2d45a476718f27e304093f44aefb9488fda7038b`** in `tugayapucu/tugaykapucu.com` ("Update Galaxplode privacy policy for independent music settings"): only `public/galaxplode/privacy.html`, +22/-12. Normal fast-forward push `4bb226a..2d45a47` to `main`, completed 2026-12-24 12:18:55 UTC |
| Live verification | `https://tugaykapucu.com/galaxplode/privacy.html` served the new page by 12:19:49 UTC. Checked at **2026-12-24 12:19:57 UTC**: **HTTP 200**, no redirects, `text/html; charset=utf-8`, **8,157 bytes**, SHA-256 **`5274d0327bd10f465e1267cee220870730abd6c73af74f6cef276330c26c3cc4`**, byte-identical to the committed file. Effective date **December 24, 2026**; Music wording and contact address present; no draft text or placeholders. The URL is unchanged |

**Remaining Release E gates (each human-approved), as listed before publication; the last section has the current list:**
1. Data safety decision.
2. Internal testing upload (consumes code 6), then rollout.
3. Play protection and telemetry readbacks.
4. In-place S23 update and physical validation, including all outstanding physical-device checks. Physical 16 KB runtime compatibility remains untested.
5. Updated store listing and screenshots.
6. Closed testing promotion of the same verified artifact.
7. Phase 19 profiling.

## Release E - published to Closed testing (recorded 2026-12-24)

Status: **published to Closed testing, as confirmed by the owner.** The agent did not operate or read Play Console for this entry. 2026-12-24 is the date of this record; the submission, review and publication times were not given.

**Confirmed by the owner**

| Item | Record |
| --- | --- |
| Review and release | Release E **0.2.0 (6)** passed Google Play review and is published to **Closed testing** |
| Dashboard requirement | The closed-testing-release requirement is shown as completed |
| Testers | **5 opted in**, of the 12 required |
| Production access | Not yet available |
| Data safety | "No data collected; no data shared" approved **provisionally** for Release E |

**Follows from the above**

- Version code 6 is consumed and must not be reused.
- The 14-day requirement is not met: it needs at least 12 testers opted in continuously.

**Inspected locally on 2026-12-24**

- The accepted AAB is unchanged: 67,134,996 bytes, SHA-256 `34e89b9c11f79bbd57e256ecccef2a4432fa2d9160eecb6e26c67dd89e158743`.

**Not recorded or not verified**

- Whether code 6 also went through Internal testing, and which countries and tester lists the release uses.
- A comparison of the published bundle with the accepted AAB. The accepted AAB is the only code 6 build in this ledger.
- Which Data safety answer is live in Play Console.
- Automatic protection and telemetry settings for code 6. A control that is not shown must be recorded as "not shown - state unverified", not as disabled.
- Any result from a phone running Release E.
- Whether the live store text and screenshots were updated.
- How many of the five testers meet the project rule that owner-controlled accounts do not count (`ClosedTestCohort.md`).

**Open Release E work (each human-approved):**
1. Play protection and telemetry readbacks for code 6, then the final Data safety confirmation.
2. In-place S23 update and all outstanding physical-device checks. Physical 16 KB runtime compatibility remains untested.
3. Store text and screenshots checked against 0.2.0.
4. Tester recruitment to at least 12, handled by the owner.
5. Phase 19 profiling.

The 1,556-pass baseline, the feature freeze, `Match3.Progression.v2`, all WatchList entries and the Restart recurrence trigger against `ba282de` remain in force.
