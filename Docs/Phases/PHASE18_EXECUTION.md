# Phase 18 — Presentation & Accessibility Polish

**Status:** APPROVED for execution 2026-11-22 (human; ChatGPT and Codex reviews). Each step still stops for review; no build, upload, install or push without separate approval  
**Project:** Galaxplode · Unity 6000.5.10f1 · Android portrait · six-level Match-3  
**Date:** 2026-11-22  
**Primary developer:** Codex · **Planning/architecture/coordination:** ChatGPT · **Independent review:** Claude (human role change, 2026-11-27)
**Human approval:** visual direction, scene edits, physical-device actions, build/signing, push, Play Console operations and release

> **Planning basis:** The Phase 18 roadmap in `PLAN.md` §24, the Phase 17 handoff, the earlier Phase 18 draft, and Claude's 2026-11-22 repository inspection. Repo-specific statements below reflect **Claude's inspection report** and must be reconfirmed during Step 18.0. This document is a proposed execution plan, not authorization to implement or release anything.

## 1. Goal, scope and completion gates

Make the existing small game feel deliberate, visually coherent, accessible and comfortable on supported portrait phones, without enlarging the product or changing game rules. Address evidence-backed defects from the Phase 13 audit and known-issue files; preserve the **Prismatic Energy** art family.

**Scope:** Outcome overlay presentation; final HUD and level indicator **if approved**; short/tall-screen composition; non-color cues for normal gems; decision and, if approved, minimal original audio; regression and controlled device validation. Minor selection-cue styling may be considered only with demonstrated benefit.

**Out of scope:** New levels, match or special-gem rule changes, progression changes, economy/shop/coins/ads/IAP, daily rewards, accounts/backend/live-ops, localization, major VFX/animation architecture, landscape/tablet/XR support, telemetry/profiling (Phase 19), final Android production build (Phase 20), routine store listing/policy work (Phase 21), production submission (Phase 22), and README/portfolio story (Phase 23). `MissingReadme.md` remains open for Phase 23. `MobileLayoutAndPicking.md` is triaged in 18.0, not a standing implementation step.

**Baseline and invariants**

- Current Play-delivered release on both Internal and Closed is **0.1.0 (versionCode 4)**. Codes 1–4 are consumed. Keep code 4 available to testers while Phase 18 is developed.
- The existing menu, gameplay HUD, outcome and confirmation interfaces live in **one scene**, `Assets/Scenes/SampleScene.unity` (per Claude's inspection).
- Phase 16 already provides Retry, Next Level / Play Again, Menu, confirmation and relevant flow tests. Phase 18 may **restyle**, but must not rebuild their logic or alter control semantics.
- Core/Presentation boundary, saved-level progression, level catalog, special-gem effects, board input gating, portrait lock, and safe-area-protected interactive UI remain unchanged.
- The S23 runs a **Play-installed, Google app-signing-key-signed** build. A differently signed local APK cannot update it in place; do **not** uninstall, replace, clear app data or switch testing track for development. The LG G7 may similarly be Play-installed through Closed.
- Each numbered step ends in a review checkpoint. Before a meaningful Unity Editor change: explain **what / how / why / how it will be verified**. Make small single-purpose commits, no AI attribution trailers, no push without approval. No keystore passwords or tester identifiers in repo.

**Phase exit requires:** approved audit/scope, reviewed visual decisions, verified fixes and deliberately accepted deferrals, full regression results, the simulated device matrix, human-reviewed physical device batch if a build is authorized, accurate known-issue dispositions, and `Docs/Validation/PHASE18_SUMMARY.md`. Phase 18 completion **does not** itself authorize Internal/Closed uploads.

## 2. Device validation strategy (applies to every step)

**During iteration:** use Unity Editor/Game view and scene-based tests, **not a local APK installed over the S23 Play version**. Keep existing S23 captures as the physical *before* baseline: Release C code 4 (`Builds/Validation/Phase17ReleaseC/`: menu, starting board, mid-game board, final outcome) and Phase 16 Step 15 (`Builds/Validation/Phase16Step15/`: Won and Lost, from a pre-Play build; its outcome and gameplay UI layout matches code 4 (level values may differ after the Phase 16 tuning), while its menu predates the Privacy link and the GALAXPLODE title). These folders are ignored local evidence. Do not capture new physical baseline screenshots solely for the audit.

**Before the test baseline:** set Android as the active build target and Game view to **1080×1920**, as required by `SceneTestsGameViewDependency.md`. Record actual EditMode/PlayMode counts; the **expected current baseline** from Claude's inspection is **632 EditMode passes; 354 PlayMode passes and 3 approved skips**, to be verified rather than assumed. Additional tests may increase counts.

**Mandatory Editor visual matrix:**

| Simulation | Purpose |
| --- | --- |
| 1080×1920 | Reference portrait and test fixture baseline |
| 1080×2340 | Galaxy S23 tall portrait |
| 1080×2400 | Common 20:9 tall portrait (the LG G7 is 19.5:9, the same shape as the S23; its notch is covered by the inset cases and its real-device check stays in 18.5) |
| 720×1280 | Smaller portrait |
| 1080×1200 | Short portrait, known-issue edge case |
| Asymmetric SafeArea insets | Use the pattern/case already exercised by `SafeAreaLayoutTests` |

At each relevant step compare **board visibility/geometry, HUD and title legibility, touch targets, SafeArea boundaries, clipping/overlap, decorative edge coverage and screen balance**. Capture actual screenshots and list resolution/insets. UI must not silently require a device-specific camera offset.

**Physical validation is a separate batch at the end (18.5), on two independent routes:**

- **S23 (Internal):** after explicit build and Internal-upload approval, a **guarded in-place Play update to code 5** (or higher): app foreground check, one deliberate action at a time, screenshot after each; persisted progression verified through the update.
- **LG G7 (Closed):** its account is deliberately not on Internal (Phase 17 Step 17), so it cannot receive the Internal code 5. It may establish a **code 4 Closed baseline** now through Phase 17 Step 17, and validates code 5 only **after** a separately approved Closed promotion.

Never replace a Play-installed build with a differently signed local artifact.

**Default release strategy:** one Internal code 5 at the end of Phase 18. An earlier update requires separate human approval for a critical issue (for example a tester-reported blocking defect).

**Accepted risk:** visual approvals in 18.1–18.4 are Editor-only; the final S23 batch may reveal device-specific issues. A fix after code 5 has been uploaded uses **code 6 or higher**. Version codes are never reused; one build is not promised regardless of findings.

## 3. Work priority and review rules

| Item | Default disposition | Gate |
| --- | --- | --- |
| Outcome dimmer undimmed strip | **MUST** fix if reproduced | Existing full-screen confirmation pattern; tests and visual review |
| HUD level indicator | **RECOMMEND** implementing, subject to design approval | Show `Level X / N` or equivalent, with N taken from the level catalog count; no new flow logic |
| HUD + composition | **SHOULD** improve based on evidence | One combined design gate, then independent small implementation commits |
| Normal-gem secondary cues | **MUST evaluate**, implement approved minimal solution if feasible | Human approves art approach before any asset/scene edits |
| Residual picking/touch comfort | **DEFER unless reproduced** | Reopen only with evidence or tester report |
| Audio feedback | **DECIDE**; optional minimal implementation | Human approves events, sounds, mute behavior before changes |
| Haptics | **DEFER by default** | Requires a new, explicit decision and Android-specific validation |
| README / portfolio | **DEFER to Phase 23** | No duplicate Phase 18 work |

**Provisional product decisions (human, 2026-11-22; each still passes its step's design gate):**

- **Level indicator:** `Level X / N` (N from the catalog) is the intended direction, confirmed or adjusted at the 18.2 mockup gate.
- **Gem cues:** explore **option A, the reversible overlay**, first; B or C only if A fails the readability gate.
- **Audio:** minimal **AUDIO ONLY with a persistent mute**, subject to the 18.4 sound previews and the privacy-policy update.
- **Haptics:** deferred.

No implicit scope expansion. Each step report must state (1) changes and rationale, (2) tests and evidence, (3) commits/tree state, (4) risks and rollback, (5) human decisions required.

## 4. Numbered execution

### 18.0 — Repository audit, scope decisions and baseline

**Goal:** Convert the roadmap/known issues into a verified, bounded implementation scope.

**Inspect:** `PLAN.md` §24 and §29, Phase 13 audit, Phase 16 implementation, `SampleScene.unity`, current UI hierarchy/scripts, `Docs/KnownIssues/OutcomeDimSafeArea.md`, `TallScreenComposition.md`, `ColourOnlyGems.md`, `MobileLayoutAndPicking.md`, `MissingReadme.md`, `SceneTestsGameViewDependency.md`, relevant EditMode/PlayMode/scene-touch/SafeArea tests, asset provenance and current branch state.

**Deliverables:**

1. Audit matrix: each candidate labeled `MUST / SHOULD / DEFER / NOT REPRODUCED`, with repo evidence, minimal approach, test coverage, rollback and owner.
2. Verify **one-scene setup** and existing Outcome control behavior; confirm exactly which screens lack a level number. Present level indicator as an **explicit human choice**; recommend a compact `Level X / N` treatment (current level and catalog count from the existing flow), not a new progression system.
3. Review `MobileLayoutAndPicking.md`: touch/picking were previously approved on S23 and full-cell collider tests exist; set `NOT REPRODUCED / DEFER` absent fresh evidence. Keep profiling for Phase 19.
4. Record whether normal gem source consists of AI-assisted imported PNGs with no reproducible original-generation pipeline; identify options for cue overlays versus source-PNG edits.
5. Confirm audio state: enabled setting, one listener, no AudioSource/clips/feedback hooks/haptic calls (per Claude), and flag any discrepancy.
6. Set Android/1080×1920, run baseline suites and record actual pass/skip counts. Establish the specified Editor screenshot matrix and link the **existing** S23 baseline captures listed in section 2.
7. Confirm LG G7 Android version, physical resolution/insets, availability and Closed-track account/device constraints *before* any device action.

**No code, art or scene edits. No push.**  
**Stop:** Human/ChatGPT review of audit and explicit scope choices before 18.1.

### 18.1 — Full-screen outcome dimmer

**Goal:** Remove the undimmed top/outside-safe-area strip for **Won, Lost and All Levels Complete** without changing the outcome flow.

**Approach:** Reuse the existing Phase 16 `ConfirmationDimmer` geometry: decorative dimming fills the entire root Canvas/screen; the outcome card and buttons remain inside SafeArea. Inspect actual anchors, hierarchy and raycast configuration. No new generic overlay architecture.

**Acceptance criteria:**

- For all three outcomes, the dim rect matches the full canvas/screen bounds in the relevant coordinate space, even with asymmetric safe-area insets.
- Outcome cards and their interactive controls remain within SafeArea; no top/bottom undimmed band, clipped buttons or accidental click-through.
- Existing Retry / Next Level / Play Again / Menu behavior, Back behavior and board-input gating are unchanged.

**Validation:** Follow the `SceneTouchInputTests` confirmation geometry pattern with targeted assertions for each outcome; confirm existing scene-touch and flow tests still pass. Compare outcome screenshots across reference, tall, short and asymmetric simulations. S23 comparison occurs in the later physical batch, not via local APK installation now.

**Changes:** Small scene/presentation commit(s) only. **Rollback:** revert those focused changes and re-open known issue.  
**Stop:** Review test report and before/after screenshots before 18.2.

### 18.2 — HUD, level indicator and portrait composition (one design gate)

**Status (2026-12-12):** Technical implementation and Editor validation
complete. See the [Step 12 closeout](#182-step-12-result--phase-182-closeout-2026-12-12).
Physical-device validation remains pending in 18.5. The plan below
records the original design gate and acceptance criteria.

**Goal:** Complete readable HUD/outcome styling and better tall-screen balance in one coordinated pass, avoiding two successive HUD redesigns.

**Existing state:** HUD shows **Moves, Score and Goal**, not the level number. Menu shows Play/Continue/Play Again. Outcome controls and titles (`Level Complete!`, `Out of Moves`, `All Levels Complete`) already exist; their flow is not being recreated.

**First: present design choices without edits.** Mockups (screenshots annotated or disposable visual previews) must cover level label, goal text/icon, HUD height, board-area backdrop/framing, safe margins, visual hierarchy, outcome styling and optional selection-cue restyle. Compare the original centered composition with lightweight framing/art changes; do not resurrect the rejected vertical-bias camera hack. Keep Restart accessible in the thumb zone *with its existing confirmation*, correcting the historical note in `TallScreenComposition.md`.

**Recommended choice:** Add a compact visible `Level X / N` indicator, N being the level catalog count (not a hardcoded 6), while keeping moves, score, goal and the catalog unchanged. Human may accept/defer it after previews. **Optional proposal only, not approved:** a menu label such as "Continue — Level X".

**Acceptance criteria:**

- No HUD/goal/level/outcome text clipping or overlap across the full Editor matrix; all controls within SafeArea and legible on short screens.
- Board remains fully visible, centered/appropriately framed and pickable; normal/special gems and selection cue stay readable; no camera geometry modifications without a documented reproducible defect.
- Level number, if approved, reflects the actual current level and the catalog count without off-by-one errors (tests derive the expected total from the catalog); progression, Retry, Play Again, Next Level and Menu semantics do not change.
- Decorative areas can fill the whole display; interactive areas remain safe-area aware. Visual balance is acceptable to the human, not merely technically non-clipping.

**Tests:** Existing scene-flow/touch/SafeArea tests; focused UI binding/level-number assertions if implemented; simulation screenshot matrix. Group related visual decisions in **one approval**, but implement in **separate small commits** (e.g., level label, HUD hierarchy, board framing, outcome styling) with checks after each.

**Out of scope:** New level logic, per-device offsets, gameplay animation/VFX redesign and performance profiling. **Rollback:** each focused styling commit independently reversible.  
**Stops:** Human approves mockup direction **before** Unity scene edits; review final screenshot set before 18.3.

### 18.3 — Non-color visual cues for normal gems

**Goal:** Make normal gem colors more distinguishable without relying on color alone while preserving the Prismatic Energy identity and keeping special effects legible.

**Mandatory design gate:** Show 2–3 subtle alternatives with *real art at in-game scale*, including the **HUD goal icon**, because it uses the normal gem sprites. Candidate methods:

- **A — reversible overlay sprite** generated by a committed reproducible script (like `GenerateSelectionHighlight.py`), attached consistently to board gem and HUD goal icon; original PNGs untouched, but both presentation paths need wiring and tests.
- **B — minimal direct edits to imported normal-gem PNGs**: both board and HUD inherit changes, but provenance/history of manual asset edits expands.
- **C — another demonstrably smaller option** only if supported by actual asset/layout constraints (e.g., restrained facet/material variation), not speculative rearchitecture.

Avoid confusion with the existing selection brackets and **Nova Gem corner
brackets**. Preserve the gem's silhouette and clear color. Check cues in the
board cells and at the actual rendered goal-icon sizes in all three HUD
tiers, including the smaller Compact icon. Define stable mappings from gem
identity to cues without modifying TileType or match logic. Review selection
tint and special-gem glow with the cue design. Assess physical touch targets,
including the 128 u Privacy Policy layout floor and current 136 u menu
buttons, with device verification in 18.5.

**Acceptance criteria:**

- Readability is judged at the **actual rendered size** of the cue on every screen in the Editor matrix (measured in pixels on the captured screenshots, after Canvas scaling and camera framing), not inferred from Canvas units or sprite size.
- Real screenshot previews at game size remain distinguishable in **grayscale, protan, deutan and tritan** simulations (a practical design check, not a medical certification).
- Board and HUD goal display the same mapping; cues remain readable during selection, animation and cascades without visually imitating special gems.
- No matching, scoring, spawn, palette or progression behavior changes; asset provenance and generator/hand-edit steps are documented.
- Identify whether Phase 21 store screenshots need refresh; if shipped visuals would materially contradict the current listing, **do not publish those visuals without updating the listing**.

**Tests:** Focused sprite/cue mapping and scene binding tests where meaningful, unchanged Core tests, Editor screenshot matrix including special-gem states.  
**Rollback:** isolated overlay removal or PNG restoration, not Core changes.  
**Stops:** Human chooses an art option **before implementation** and approves actual board/HUD screenshots afterward.

### 18.4 — Audio decision; minimal approved feedback only

**Goal:** Determine whether a small sound layer materially improves the game's feel. There are currently no audio clips, AudioSources, or haptic calls according to the repository review; do not create a reusable audio framework in anticipation of future games.

**Audit:** Identify existing game/presentation events for selection/swap, match clear, special activation, win/loss and button navigation. Flag events that can repeat and require one-shot guarding. Check current Android audio behavior and lifecycle.

**Present human choices:** `NONE / AUDIO ONLY / HAPTICS ONLY / SMALL BOTH`, with **HAPTICS DEFERRED as the default**. Recommend a small `AUDIO ONLY` option *only if* original previews demonstrate value and can be implemented without breaking the flow.

**If sound is approved:**

- Prefer short, original sound clips from a **reproducible generator script** under version control; document provenance. No unverified third-party sound licensing, no procedural audio engine or multi-layer mixer architecture.
- Use only justified cues, fired **once per actual event** and never required for gameplay logic or board progression.
- Include an accessible **Mute** toggle (location to be visually approved), persist one preference via a focused `PlayerPrefs` key; verify state survives relaunch. Do not create a general settings system.
- **Privacy policy before shipping a persistent mute preference:** the live policy says the game stores "a progression number in the app's preferences". Review and update that wording in both the game-repo template (`Docs/Release/PrivacyPolicy/index.html`) and the live website, keeping them consistent, with human approval of the text and of the website commit. This is a disclosure-accuracy update, not data collection; recheck Data safety at the same time.
- Do not assume device silent mode reliably mutes the Unity media stream; human listening/mute tests are required on the later Internal build.

**Haptics:** Default `DEFER`. Unity `Handheld.Vibrate` is a fixed vibration and normally adds `android.permission.VIBRATE` to Android manifest. Android `View.performHapticFeedback` can avoid that permission but adds Android-specific integration and must be validated on actual devices; do not implement either without a new explicit approval and review of manifest/privacy impact. A new permission alone is **not proof of data collection**, but manifest/runtime changes require checking Data safety truthfulness.

**Acceptance if implemented:** No duplicate cues or noticeable audio spam; mute works throughout menus and gameplay and persists; no effect on Core state, transitions, pause/Back, or privacy declarations without review. 

**Tests:** Focused event/mute/persistence tests; Editor preview as feasible; guarded physical sound/haptics check in 18.5.  
**Rollback:** remove focused Presentation hooks, audio assets, stored setting and manifest changes, if any.  
**Stops:** Human approves exact design before modifications; human approves behavior after physical listening or chooses defer.

### 18.5 — Full regression, physical-device batch and phase summary

**Goal:** Establish a verified Phase 18 candidate while keeping Phase 17 testers and code 4 undisturbed until explicit release approval.

**Before any new build:**

1. Run complete EditMode and PlayMode suite with Android/1080×1920 Game view; report exact results and compare with the verified 18.0 baseline.
2. Run focused scene-geometry, SafeArea, level indicator, gem cue, audio and interaction tests applicable to the chosen scope.
3. Capture and independently review the full Editor simulation matrix, including Won/Lost/All Levels Complete, HUD/goal icon, selection, special effects, menus, confirmation and privacy-link affordance.
4. Check Core/Presentation boundaries and unchanged gameplay/progression; inspect commits, tree, known issues and any screenshots that may now misrepresent the release.

**Release candidate / physical batch — *separate human decisions*, not automatic Phase 18 steps:**

1. Approve candidate versionName and the next unused **versionCode >= 5** (ordinarily `0.1.1 (5)`); the **human confirms in Play Console that the code is unused** before upload.
2. Build and validate with the **complete Release C procedure recorded in `Docs/Release/RELEASE_LEDGER.md`**:
   - the human loads the upload keystore in the Editor; no password, keystore path or key material passes to the agent;
   - guarded build with explicit `BuildPlayerOptions` **`subtarget = Generic`** (never the MCP default that previously selected PVRTC) and the preflight asserts: release AAB, ETC2, version code/name, package, IL2CPP Release ARM64, alias, symbols, Diagnostics off, no overwrite, all 6 adaptive icon sizes;
   - AAB validation: bundletool, signature and upload certificate, manifest and permission diff against code 4, native libraries and 16 KB static alignment (no claim of 16 KB device validation without such a device);
   - **font distribution gate:** inspect the actual AAB for Fredoka data (the TTF files or the generated TMP atlases); if font data is packaged, make sure the required copyright notice and OFL accompany the distribution before shipping (`Docs/Art/README.md`, Phase 18 Fredoka section). Do not assume the TTFs are absent;
   - signing fields cleared afterwards; the **human closes Unity before** the four known build-noise files are restored; readback after reopening.
3. **Immediately before the Internal rollout**, record the S23's current saved progression as seen in the app (menu label Play / Continue / Play Again and, where shown, the level), with a screenshot, so the in-place update can be checked against it.
4. **Human-approved Internal upload and rollout**, then an **in-place Google Play update** on the S23. Verify installer/signature, save persistence, launch, menu, board input, confirm/Back, outcomes, level flow, privacy link, and any new cues or sounds. Use the guarded foreground/one-action/screenshot procedure.
   - Inspect the space background on the S23 OLED for gradient banding, star
     sampling and gem contrast. Check board-panel and small-screen readability,
     live button transitions during play and cascades, and physical touch targets.
     In settled gameplay, perform at least ten deliberate Restart–Cancel cycles,
     including after a move has settled. Verify one Confirmation per Restart tap
     and record any missed or delayed responses.
5. **Internal validation of code 5 takes priority over a pre-launch report.** Do not upload straight to Closed to obtain one; record whether the Internal upload produces a report.
6. If fixes are necessary after code 5 is uploaded, assign a **new** versionCode (6+) and repeat verification; never reuse a consumed code.
7. Only after Internal approval, the human may separately authorize promoting the **same verified AAB** to Closed from the library; expect another review. Existing tester opt-ins normally persist across updates. Reevaluate Data safety, the privacy policy and store listing accuracy whenever runtime, stored data, assets, SDKs or manifest meaningfully change.
8. After the Closed promotion, and with separate approval, validate code 5 on the **LG G7** through its Closed enrollment (layout, notch/SafeArea, touch), compared with its code 4 baseline. Report if the device or route is unavailable.

**Documentation/exit:** Update known issues with evidence, note Phase 19 profiling / Phase 21 asset refresh / Phase 23 README deferrals, then write `Docs/Validation/PHASE18_SUMMARY.md` with decisions, commit hashes, test results, screenshot references, physical observations, permissions, risks and next steps. Close Phase 18 only after explicit human summary review.

**Stop:** Human approval before build, Internal update, Closed update and each push. A code-complete phase is not automatically deployed.

## 18.0 result — audit and baseline (2026-11-22)

No code, scene, asset or setting changes. Evidence (screenshots and JSON layout records) is ignored local evidence under `Builds/Validation/Phase18Step0/`.

**Baseline:** Android active, Game view 1080×1920, `SampleScene` clean, `0.1.0 (4)`, Generic subtarget. EditMode **632 passed**; PlayMode **354 passed, 3 explicit timing skips, 0 failed** (matches the expected baseline). Console 0 errors/warnings afterwards.

**Capture method (repeatable):** temporary fixed Game view presets for 1080×2340, 1080×2400 and 1080×1200 (720×1280 and 1080×1920 are built-in); Play Mode paused and advanced with `EditorApplication.Step()`, because Play Mode frames do not run while the Editor is unfocused (an early unstepped reading was stale and discarded). Asymmetric insets as in the tests: `SafeAreaLayout` disabled, then `ApplyLayout(60, 70, 940×2170)` at 1080×2340. Afterwards presets removed, 1080×1920 reselected, Play Mode stopped, scene clean, Run In Background unchanged (off).

**Measured layout (Level 1, actual rendered pixels):**

| Screen | Canvas scale | Cell | Board | HUD bar | Gap HUD→board / board→buttons | Goal icon | Clipped text / off-screen controls |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1080×1920 | 1.00 | 120 px | 960 px | 96 px | 332 / 332 | 44 px | none |
| 1080×2340 (S23) | 1.00 | 120 px | 960 px | 96 px | **542 / 542** | 44 px | none |
| 1080×2400 (20:9) | 1.00 | 120 px | 960 px | 96 px | **572 / 572** | 44 px | none |
| 720×1280 | 0.67 | 80 px | 640 px | 64 px | 221 / 221 | **29 px** | none |
| 1080×1200 (short) | 1.00 | 102 px | 820 px | 96 px | **42 / 42** (height-limited) | 44 px | none |
| 1080×2340 asymmetric | 1.00 | 103 px | 823 px | 96 px | 525 / 525; HUD, buttons and board inside SafeArea | 44 px | none |

The Main Menu (title, Play, Privacy Policy) fits inside the screen with no clipped text at all five sizes.

**Classification:**

| Item | Class | Evidence and consequence |
| --- | --- | --- |
| Outcome dimmer strip (`OutcomeDimSafeArea.md`) | **MUST** | Reproduced on the S23 (Phase 12/16 captures, store screenshot 03); cause unchanged in the scene. Editor "before" captures of Won/Lost/All Levels Complete are taken in 18.1 |
| Level indicator | **SHOULD (recommended)** | No screen shows the level number (HUD: Moves, Goal, Score; menu: Play/Continue/Play Again) |
| Tall-screen composition (`TallScreenComposition.md`) | **SHOULD** | 542 px (S23) and 572 px (20:9) empty bands above and below the board; the HUD is a 96 px strip. Constraint for 18.2: the short screen is already height-limited (42 px gaps, 102 px cells), so a taller HUD shrinks the board there unless the design accounts for it |
| Normal-gem colour reliance (`ColourOnlyGems.md`) | **MUST evaluate** | Simulation of the S23 board: under protan/deutan, red, green, orange and yellow collapse into olive/yellow tones and blue/purple into blue; in grayscale only yellow and orange stand out. Cue sizes to design for: **80–120 px cells** and a **29–44 px goal icon** |
| Picking / touch comfort (`MobileLayoutAndPicking.md`) | **NOT REPRODUCED / DEFER** | Full-cell colliders and touch tests pass; S23 finger review approved in Phase 15; profiling is Phase 19 |
| README (`MissingReadme.md`) | **DEFER to Phase 23** | `PLAN.md` §29 |
| Audio | **DECIDE in 18.4** | Audio enabled, one AudioListener, no clips, AudioSources or vibration calls |
| `SceneTestsGameViewDependency.md` | Unchanged | Baseline run with the required Game view; no action |
| `FrameRatePolicy.md`, `LockedAfterException.md` | Phase 19 | Not Phase 18 work |
| `RefillSeedReuse.md`, `WatchList.md` | Unchanged | Low priority / monitor only |
| `McpAndroidBuildSubtarget.md` | Release gate | Covered by the 18.5 build procedure |

**Product decisions** remain as recorded in section 3 (level indicator, overlay cues first, audio only with mute, haptics deferred). **Open fact:** the LG G7's Android version and display mode are not yet known; they are needed only for Phase 17 Step 17 and 18.5, not for 18.1.

## 18.1 result — full-screen outcome dimmer (2026-11-22)

**Changed:** `SampleScene.unity` (new root-level `OutcomeDimmer`; `OutcomePanel` Image removed; `Card` gets an override-sorting Canvas and GraphicRaycaster, copied from `ConfirmationCard`), `LevelHudView.cs` (`outcomeDimmer` field and startup check; panel and dimmer active only while the level is over and the HUD is visible), `TestHud.cs`, and tests. Commits `3beca88` (scene + code) and `e69add5` (tests).

**Finding during implementation:** with only the dimmer gated, the hidden card's buttons still received UI raycasts on the menu (`Graphic.Raycast` stops consulting parent CanvasGroups at an override-sorting Canvas), overlapping the lower part of the Privacy button. The approved fix deactivates the panel together with the dimmer. No exception or input lock was introduced.

**Tests:** EditMode **632 passed**; PlayMode **365 passed, 3 explicit timing skips, 0 failed** (baseline 354 + 11 new: both Show/SetVisible call orders, the missing-reference case, Won / Lost / All Levels Complete × normal / asymmetric geometry with real UI raycasts on the card buttons, and EventSystem touches on Privacy and Play after outcome → Menu with a raycast check at the hidden card's button positions).

**Editor evidence** (`Builds/Validation/Phase18Step1/`, ignored): before, a 100 / 70 / 60 / 80 px undimmed strip with asymmetric insets for all three outcomes; after, full-screen dimming, card and buttons inside SafeArea and no text overflow for all three outcomes at all five sizes plus asymmetric insets (18 captures), and an undimmed menu after an outcome. Temporary presets and the temporary progression key were removed; the Editor's real progression key was never written.

**Notes for later steps:** "All Levels Complete" nearly fills the card width (no overflow); consider it in the 18.2 outcome styling. Physical S23 check in 18.5.

## 18.2 design approval and specification corrections (2026-11-24)

**Approved and frozen (human, after ChatGPT review):** B4-A "Top mission HUD", Claude Design **Final Polish v3** export in ignored `Builds/Validation/Phase18Step2/design_final/`: `Galaxplode B4-A Final Polish.dc.html` (1a Tall 1080×2340, 1b Compact 1080×1200, 1f–1i Regular 1080×1920 / 720×1280 / 808 u stress test / goal states), `RegularHUD.dc.html`, `RegularScreen.dc.html` and `handoff/B4A_Visual_Spec.md` (§9 Regular internals). The archived v1/v2 files are not used; some titles inside the export still say "v2". `gems/*.png` are preview crops and are never imported; Unity keeps the original Prismatic Energy sprites.

**Decisions:** three responsive tiers chosen by SafeArea height (Tall: HUD 700 u, controls 2 × 360×144 at 120 u; Regular: 440 u, 2 × 340×136 at 72 u; Compact: 112 u, 2 × 340×112 at 48 u), each keeping today's cell size on every screen; 36 u side margin for the HUD only, `BoardCameraFitter` keeps 48 u; board panel padding 0.2 cell on every tier; Fredoka Medium / SemiBold for the HUD and gameplay controls only (menu, outcome and confirmation need a separate visual checkpoint); selection tint and special-gem glow deferred to 18.3; Core, gameplay, board fitting and the 18.1 outcome dimmer unchanged.

**Corrections to the export (these override it):**

1. **Compact bottom spacing.** The `BottomControls` anchor offset stays **48 u**: the distance from the SafeArea bottom to the bottom of the button rect, lip included. The actual gap to the physical screen edge is 48 u plus any bottom inset (for example a gesture bar). The buttons' soft drop shadow is decorative and counts toward neither. The export's "53" (table) and "29 u" (notes) are superseded; at 1080×1200 the board-to-controls gap becomes about 42 u, the same as the HUD-to-board gap, and cells stay 102.44 px.
2. **No tabular figures.** Fredoka has no `tnum` feature and proportional digits, and TextMeshPro does not apply OpenType number features. Every changing number sits in a fixed-width box with stable alignment (§9 table for Regular; Tall and Compact boxes are sized by the same rule in their steps). The widest digit is "2" (about 0.59 em Medium), slightly wider than "0"; box widths are checked against "22" / "222222" worst cases.
3. **Pressed buttons.** The pressed sprite moves only the button face down by the lip height; the label stays stationary and is not a child of the moving face. The export's §9 sentence and the Regular HTML, which move the label with the face, are preview discrepancies. The button rect and hit area never move.
4. **Font fallback.** The export's "dynamic fallback asset for localisation" is not used: the Fredoka assets fall back to the existing LiberationSans SDF, which is Static. No further fallback font or localisation work is in scope. (LiberationSans SDF itself still lists TextMeshPro's pre-existing Dynamic `LiberationSans SDF - Fallback`; HUD text must never need it, which the Fredoka font-asset tests check.)

## 18.2 Step 1 result — Fredoka fonts and TextMeshPro assets (2026-11-24)

**Changed:** `Docs/Art/GenerateFredokaStatic.py` + `requirements-fonts.txt` (pinned google/fonts commit `a60a77e`, fontTools 4.68.0 by hash, run outside the repository; byte-identical output) and the Fredoka provenance in `Docs/Art/README.md` (`edc6c80`); `Assets/Fonts/Fredoka/` Medium and SemiBold TTFs with `OFL.txt` (`d874b8c`); `Fredoka-Medium SDF` / `Fredoka-SemiBold SDF` font assets, `FredokaFontAssetTests` and the TextMeshPro reference in the Presentation EditMode test assembly (`fcef9a4`). Scene, HUD, TMP Settings, project and Android settings unchanged.

**Font assets:** each was filled with ASCII 32–126 plus "·" (96 characters, every visible one with atlas pixels) while Dynamic, then switched to Static; Static SDFAA, sampling 90, padding 9, one 1024² non-readable Alpha8 atlas, `TextMeshPro/Mobile/Distance Field` like LiberationSans SDF, fallback LiberationSans SDF only. The runtime source-font field is empty (editor reference only); whether the TTFs are packaged is still checked on the real AAB (18.5 font distribution gate).

**Visual check** (`Builds/Validation/Phase18Step2/step1/`, ignored): temporary unsaved scene, production CanvasScaler (1080×1920 reference, match width) on a camera canvas, default TMP settings; rendered at 720×1280 (scale 0.6667, canvas 1080×1920 u), 1080×1920 and 2× zoom. The QA string at 32 u, every tier's roles and worst cases, and the glyphs whose outlines overlap (`% + 1 A H R X b d f g p q t x y`; HUD text uses 1, A, R, t, g) render without seams, also with underlay and outline. Regular §9 value boxes with worst-case "2" digits (preferred width / box, u): level 55.4/60, "/ 22" 69.5/74, goal count 110.8/120, "/ 22" 92.6/100, "Goal complete!" 218.3/228, moves 60.0/64, score "222222" 180.1/188; "COLLECT · ORANGE"/"YELLOW" 350 u in a 520 u column at the 808 u HUD. Tall and Compact boxes are sized in their steps from the same measurements.

**Found and reverted:** a fallback probe in the temporary scene ("é ü ñ → ✓") made TextMeshPro add glyphs to the pre-existing Dynamic `LiberationSans SDF - Fallback`, and the change was saved; the file was restored to its committed (empty) state and reimported. Production HUD text cannot reach that asset (tested).

**Tests:** EditMode **641 passed** (632 + 9 new); PlayMode **365 passed, 3 explicit timing skips, 0 failed** (unchanged from 18.1). Android target, 1080×1920 Game view; SampleScene reopened and clean afterwards.

## 18.2 Step 2 result — HUD tier selection (2026-11-24)

**Changed:** new `HudTierLayout.cs` (Presentation, pure static math: `HudTier`, per-tier `HudTierMetrics`, `Select(safeSizeInCanvasUnits, boardSideMargin)`, `HudWidth`, `HudSideMargin = 36`) (`a74eb8e`) and `HudTierLayoutTests` (`4f077f8`). Nothing uses it yet; SampleScene, `SafeAreaLayout`, `BoardCameraFitter`, `BoardCameraFraming`, HUD bindings, art and settings are unchanged.

**Rule:** the largest of Tall / Regular whose reserved height (HUD + offsets + buttons + 2 × 32 u fitter gap) still leaves the board region at least as tall as it is wide (safe width − 2 × the fitter's 48 u margin); otherwise Compact. The cell is min(region width, height) / 8.2 and the width does not depend on the HUD, so the cell never changes; Compact reserves exactly today's 360 u (24 + 112 + 48 + 112 + 64 = 24 + 96 + 48 + 128 + 64). Reserved heights: Tall 1052 u, Regular 736 u, so Tall from safe height ≥ width + 956 and Regular from ≥ width + 640 (1080 wide: 2036 / 1720; 940: 1896 / 1580; 880: 1836 / 1520).

**Tests (42 new):** the approved matrix (1080×2340 / 2400 / 2160, 1440×2960, 1080×1920 and 720×1280, both 1920 inset cases, 1080×1440 / 1200, S23 insets, both test-suite inset cases) with expected tier and cell from the real `BoardCameraFraming.ContentRegion`; exact boundaries and ±0.1 u at three widths; the threshold at every whole width 700–1080; a sweep of 26 000 safe sizes (9 widths × heights 300–3200) proving the cell equals today's or both layouts have no room; metrics, HUD-width independence from the 48 u board margin, no-room and invalid input. EditMode **683 passed** (641 + 42); PlayMode **365 passed, 3 explicit skips, 0 failed**.

**Review outcome (human, ChatGPT, Codex):** approved. Carried into layout integration: (1) keeping the cell size does not prove the controls fit horizontally (for example a 700 u wide SafeArea selects Tall, whose 760 u button row is wider than the SafeArea); before tiers are activated, every control must fit inside the SafeArea, with horizontal-fit tests at narrow widths and tier boundaries and, if needed, a stated minimum width plus an explicit fallback or adaptive button-size policy (falling back to Compact alone is not enough); (2) the Compact HUD width is calculated from the actual board panel (8 cells + 0.2 cell padding per side) and centred on the board, respecting asymmetric insets, not hardcoded.

## 18.2 Step 3 result — HudStatsView wrapper (2026-11-24)

**Changed:** new `HudStatsView` (writes moves, score, goal count and goal icon only) on the existing `TopBar`; `LevelHudView` replaces its `movesText` / `scoreText` / `goalText` / `goalIcon` fields with one `stats` reference, checks it at startup and delegates `Show` to it after resolving the goal sprite. Outcome visibility, confirmation, buttons and actions stay in `LevelHudView` / `GameFlowController`. `HudTierLayout` is still unused; no level or progress bindings yet (`b99fc39` code and scene, `64772cc` tests).

**Scene:** `HudStatsView` references the same four objects (same fileIDs) the old fields did; every other reference is unchanged. The scene file also now stores the live values of the two rects `GoalRow`'s HorizontalLayoutGroup drives (GoalIcon 33.47 × 44, GoalText 258.53 × 56), previously saved as 0; the Editor showed these values before the change too.

**Evidence** (`Builds/Validation/Phase18Step2/step3/`, ignored): reference and RectTransform dumps before and after; Play mode at 1080×1920 from Level 2's start, stepped 240 frames — **before and after captures are pixel-identical** (0 differing pixels).

**Tests:** fixture builds the stats view like the scene; missing `stats` and each missing stats reference fail at `Initialize`; null arguments leave the display unchanged; a scene test checks `stats` is the TopBar's and shows the session's values. EditMode **683 passed**; PlayMode **370 passed** (365 − 2 replaced cases + 7 new), **3 explicit skips, 0 failed**.

## 18.2 Steps 5.1–5.2 result — HUD formatting and Compact geometry (2026-11-26)

**Changed (pure Presentation code, no scene):** `HudFormat` (`708d581`, tests `e26d9ac`): invariant-culture counts, `"/ N"` totals and a goal fill clamped to 0–1; negative values are caller bugs and throw. `HudTierLayout` gains `CompactHud` and `FitControls` (`4ac9d8e`, tests `585b4e8`).

**Compact width contract** (SafeArea W × H in Canvas units): cell c = min(W − 96, H − 360) / 8.2 only when both are positive, otherwise 0 (arithmetic only, never `ContentRegion` on unusable sizes); board panel P = 8.4c; widest HUD Wh = max(0, W − 72); minimum content width 722 u. **Aligned** when P ≥ 722 (W ≥ 800.8095… and H ≥ 1064.8095…): width P. **Expanded** when P < 722 and W ≥ 794: 722 u, wider than the panel (1080×1000, and the 200/220 u no-room cases). **Scaled** when W < 794: content laid out at 722 u and scaled by Wh / 722. The HUD height never changes. **Controls:** design size while it fits Wh (Compact / Regular / Tall from W 784 / 792 / 832); otherwise two equal buttons (Wh − gap) / 2 with gap and height kept; the 220 u minimum holds down to W 544 (Compact) / 552 (Regular, Tall); the row fits only while Wh ≥ gap, which is all it claims.

**Tests (52 new):** boundaries derived from the constants, each below / at / above (the exact point asserts the 722 u width, not the mode); the approved matrix; ~433 000 SafeArea sizes; button thresholds, the floor and the narrower-than-gap case. EditMode **735 passed**; PlayMode **370 passed, 3 explicit skips, 0 failed**. Approved by Codex and ChatGPT with one correction: **rollback reverts each test commit before its code** (`585b4e8` before `4ac9d8e`, `e26d9ac` before `708d581`); the 5.1 and 5.2 pairs are independent.

## 18.2 Step 5.3 result — Compact geometry in the scene (2026-11-27)

**Changed:** `SafeAreaLayout` sizes the HUD from the Compact tier on every screen (tier selection still inactive): `TopBar` width from `CompactHud`, height 112 and offset −24, `BottomControls` from `FitControls` at offset +48, and both buttons' size; the 900 u rule is gone. New `menuButton` / `restartButton` references must be children of `BottomControls` or `Awake` throws. Content scale is not applied yet: there is no Compact content until 5.5, so **the finished Scaled layout is not validated**. `BoardCameraFitter`, Core, gameplay, progression, confirmation and outcome code are unchanged (`016ff92` code, scene and fixture; `5c747ee` tests).

**Scene (the six approved operations only):** TopBar 900×96 → 1008×112; BottomControls 640×128 → 712×112; Menu anchored and pivoted bottom-left (0,0) and Restart bottom-right (1,0), both at position (0,0) and 340×112 (gap 32 u between them); both labels auto-size 24–32 u with NoWrap (font size 32, colour, sprite and ColorTint transition unchanged); the two layout references. Verified by a component dump before and after and by the scene diff. **Correction:** the committed scene also resets the two rects `GoalRow`'s HorizontalLayoutGroup drives (GoalIcon and GoalText anchors, positions and widths back to the zero values saved before Step 3). Unity re-saved the scene after the diff review; these values are recalculated by the layout group at runtime, and the after captures show the goal row unchanged.

**Visible change:** the bar spans the board panel (1008 u at 1080 wide) and the buttons grow and move to the row edges. Cell sizes are unchanged in every case; **the board sits 16 u lower** (bar bottom 120 → 136, button top 176 → 160). The shift and the Expanded geometry are accepted in principle; final human visual acceptance is pending. The old Moves / Goal / Score groups stretch into the bar until 5.5.

**Labels:** checked by their drawn glyph quads, not `textBounds`. At the 220 u minimum both stay 32 u on one line, inside their buttons. Below it there is no fit guarantee: at 98 u buttons "Restart" auto-sizes to 26.8 u and its **padded SDF glyph quads** end 0.86 u past the button edge. The quads include transparent SDF padding, so this does not establish visible lettering outside the button. Kept as a documented below-minimum limitation; no further scene edit (decided after review).

**Evidence** (`Builds/Validation/Phase18Step2/step5_3/`, ignored): before/after captures of Level 2's start in Play mode stepped frame by frame. These are **geometry simulations** (SafeAreas applied inside a 1080×1920 Game view: full, 880×1730 inset, 1080×1200, 1080×1000 Expanded, 700 wide), not actual-resolution renders; the actual-resolution matrix stays planned for 5.6. Measured cells 120 / 95.61 / 102.44 / 78.05 / 73.66 px before and after; board centre 16 px lower in each.

**Tests:** fixture updated in the same commit (bar 1008 / 864.59 × 112, row 712 × 112, HUD margin 36 u). New: Expanded, 700 and 500 wide bar and row sizes, edge alignment and gap, recovery to the full layout, missing or misplaced button references; in the scene, cell sizes of the previous layout, bar width during no-room (722 u) and after recovery (Aligned), button wiring and kept style, and label quads at 220 u and 98 u. EditMode **735 passed**; PlayMode **383 passed** (370 + 13), **3 explicit skips, 0 failed**.

**Rollback:** revert `5c747ee` before `016ff92`; close Unity before reverting `016ff92` (it contains the open scene).

## 18.2 Step 5.4 result — Compact HUD sprite import (2026-11-27)

**Changed (independently reviewed by Claude; approved, no blocking findings):** generated the five PNGs into `Assets/Art/Hud/Compact/` using the already-committed `GenerateHudSprites.py` (`571b4c2`). Before requesting import, every PNG's SHA-256 matched `step5_4/run1/`; `run1/` and `run2/` also match. Unity created both folder metas (`Hud.meta`, `Hud/Compact.meta`) and five PNG metas. Exact dimensions, borders, hashes and the design-export SHA-256 are recorded in `Docs/Art/README.md`. This plan's role line now reflects the human's switch to Codex developer / Claude reviewer / ChatGPT planning.

**Import and readback:** Sprite / Single, centered pivot, Full Rect, 200 PPU, `NPOTScale.None`, input alpha with Alpha Is Transparency, sRGB, no mipmaps, non-readable, Bilinear / Clamp, uncompressed, maximum 512; Android RGBA32 override at 512, uncompressed. Crunch and fallback physics shapes are off. Actual imported texture and sprite sizes equal the source sizes for all five; borders and pivots match. No scene, prefab, runtime, Core, ProjectSettings or TMP/font asset changes.

**Tests:** `CompactHudSpriteImportTests` adds five parameterized EditMode cases covering the imported result and every setting above, including the absence of physics shapes. Focused **5/5 passed**. Full EditMode **740 passed** (735 + 5), **0 failed**, 8.93 s. Full PlayMode **383 passed, 3 explicit hardware-timing skips, 0 failed**, 104.67 s (unchanged). Android active and actual Game view **1080×1920** verified before the full suites and afterwards. No compilation errors. The final PlayMode Console contains four expected missing/misplaced-button exceptions declared by `SafeAreaLayoutTests`, the expected no-room camera warning declared by `SceneTouchInputTests.CameraFit_NoRoom_WarnsOnceKeepsCamera_AndRecoversWhenLayoutChanges`, and MCP / test-framework messages; no unexpected project errors. An MCP WebSocket warning appeared during the earlier EditMode runs.

**Evidence:** importer readback, full-suite XML and job results, final Console and Editor state in `Builds/Validation/Phase18Step2/step5_4/` (ignored). Unity ended on clean `SampleScene`, Play Mode stopped, not compiling/updating, still `0.1.0 (4)`. No settings were restored through Git. No Android build or device/Console actions were performed. After Claude's approval, the human separately authorized three local commits (sprites/metas, import tests, documentation) and a push; check the exact staged diff immediately before each commit. Step 5.5 remains separately gated.

**Risks / next gate:** these assets are not bound to the HUD until 5.5. Linear-space appearance, stretched seams and small fill fractions still require that visual gate; the shadow/track/fill are fixed-height Compact sprites. The 5.3 board shift and Expanded HUD still await final human visual acceptance. **Rollback before any consumer exists:** remove only this step's new sprites/metas and test/metafile, and revert its documentation changes; stop Unity before removing imported assets. Stop for separate 5.5 approval.

## 18.2 Step 5.5 result — Compact prefab and bindings (2026-11-27)

**Status:** base Compact visuals, the 16 u board shift, Expanded geometry and Scaled fallback accepted by the human. Claude independently approved all five corrections. The three Step 5.5 commits (`e956a7e`, `45bc32b`, `0f881e2`) were pushed with human approval. Step 5.6 uses `0f881e2` as its baseline.

**Changed:** `CompactHud.prefab` under the existing `TopBar`, with the imported shell/shadow/halo/track/fill and Fredoka Medium / SemiBold. One HorizontalLayoutGroup: padding 10 each side, three 2 u dividers (`#96A5FF` at 16%), column minimums 140 / 276 / 130 / 150 (722 u total); preferred widths 176 / 276 / 140 / 196 (814 u total), only Goal flexible. Numeric pairs use TMP BaselineRight / BaselineLeft at the same vertical center. Fixed number boxes are 60 / 70 (level), 64 / 70 (goal), 64 (moves), 140 (score, auto-size 40–48). Labels are 32 u; LEVEL and SCORE retain character spacing 10, while MOVES uses the separately approved refinement to 5. Values, totals and all geometry retain the approved sizes. All 18 decorative graphics (including nine TMP texts) have raycasts off; sliced Images use PPU multiplier 1 against the existing Canvas reference PPU 100. No new Canvas, raycaster, mask, layout Update or font/material edit.

**Bindings:** `HudStatsView.Show` computes every string and fraction before any display write; goal count and total replace the combined text. `ShowLevel` validates the pair and formats both strings before writing. `LevelHudView.SetLevel` delegates; `GameFlowController.StartSession` calls it immediately after successful `StartLevel` with `index + 1, catalog.Count`. The fill is a sliced Image whose horizontal anchor follows the true fraction; zero disables it, tiny fractions are not enlarged, completion fills the inner 14 u bar. No interpolation or new per-frame work. `SafeAreaLayout` gets the centered content reference and assigns width and uniform scale on every layout, including scale 1 on recovery; TopBar remains 112 u and Compact is forced.

**Scene audit:** removed the three old stats groups and their children, plus TopBar's old stats view, Image and CanvasRenderer; added the prefab and rewired stats/content. The existing serialized documents with semantic changes are only TopBar's GameObject/RectTransform, LevelHudView's stats reference and SafeAreaLayout's content reference. The new prefab instance includes Unity-written layout-driven rect overrides and TMP default-style/color-cache initialization. Code, tests and docs pass whitespace checks; the raw scene diff also has six Unity-written blank-field trailing spaces, left in the Editor's serialized format. Core, BoardCameraFitter, source art/fonts, ProjectSettings, gameplay, progression, outcome and confirmation behavior are unchanged.

**Validation:** focused PlayMode **111/111 passed**. Full EditMode **740/740 passed**, 8.87 s (unchanged baseline); full PlayMode **414 passed, 3 explicit timing skips, 0 failed**, 103.84 s (383 + 31 cases). New coverage: every required reference; invalid formatting and level pairs leave the display unchanged; catalog-derived scene numbering; all nine text roles at 722 u after forced layout with `22`, `/ 22`, `222222`, plus `22222` / `999999`; baseline alignment, score font floor, font/sprite/raycast wiring; zero / 1/30 / partial / complete fills and reset; all width modes, recovery, unchanged TopBar height and actual scene cell size/picking. The ink-fit check uses glyph metrics, not transparent SDF quad padding. The final Console contains only declared negative-test exceptions/warnings and tooling/framework messages. The first new focused attempt hit a test-only GetMesh API compile error and MCP initialization timeout; the API was corrected and a fresh focused run passed before the final suites.

**Visual evidence:** 14 accepted direct actual-resolution captures under `Builds/Validation/Phase18Step2/step5_5/screenshots/`, indexed by its README and `capture-records.json`. Real resolutions: 1080×1920, 1080×2340, 1080×2400, 720×1280, 1080×1200 and 1080×1000 Expanded. Two are explicitly simulated SafeAreas: asymmetric (60,70,940,2170) inside a 1080×2400 render, and 700 u width inside 1080×1920. Separate HUD-only QA frames use synthetic worst-case values and the four fill states without changing the board/session. Minimum-bar widths are 0 / 4.7333 / 71 / 142 u. Linear-space blending, sliced seams/corners and the short-screen shadow were inspected by Codex; the base visual direction and geometry were subsequently accepted by the human. Current MOVES spacing and settled-button replacements for 01-03 are in review-corrections/. One early 720×1280 capture had stale layout after Canvas scale changed; retained as discarded evidence and replaced by `04b` after additional stepped frames. It is not accepted layout evidence.

**Cleanup / gate:** eight temporary Game view presets removed; Android and actual 1080×1920 restored, Play Mode stopped, SampleScene clean, no compilation/update in progress, still `0.1.0 (4)`. The normal Editor progression key was read back unchanged; no temporary save key was written. Full-suite XML, final Console/Editor readback, one-off Editor operation and scene-diff audit are ignored local evidence in `step5_5/`. Recheck the exact staged diff immediately before each of the three authorized local commits. No Android build, device or Play Console actions. The Step 5.3 shift, Expanded HUD and Scaled fallback now have human visual acceptance; the corrections have independent review approval. The broader Step 5.6 validation remains separately gated. Rollback: close Unity, revert the code/scene/fixture integration together and remove this step's prefab, retaining the approved 5.4 assets.

**Review corrections (independently reviewed and approved):** wrapped `CompactHudViewTests` in `UNITY_EDITOR` like `CatalogLevelSessionTests`, removed its unused Reflection import and extended the existing prefab test to lock MOVES at spacing 5 / font size 32 / minimum column 130, with LEVEL and SCORE still at 10. Existing flow tests now assert both level texts against the expected route index and `flowCatalog.Count` after Play, Continue, Next, Retry, confirmed Restart and final Play Again. The outcome-related comment is on `SetOutcomePresentation`; `SetLevel` has its own display-only comment. No runtime logic changed in this correction pass.

**MOVES refinement and recaptures:** the prefab's only serialized change relative to the initial 5.5 implementation is `Content/Moves/Label.m_characterSpacing: 10 → 5`; the scene remains byte-identical to its pre-correction snapshot. Controlled 722 u and Scaled A/B captures use identical HUD-only widest values (`22`, `/ 22`, `222222`). Preferred label width drops from 122.32 to 115.92 u; Codex retained 5 after visual comparison for the additional clearance and legibility. Replacements for screenshots 01–03 are actual 1080×1920 / 1080×1200 / 1080×1000 renders, not simulated SafeAreas. Only A/B captures 06–07 use a simulated 700 u SafeArea inside an actual 1080×1920 render. Capture is refused until both buttons' renderer tints match their normal tint (white); the authored Image color remains RGBA (0.95,0.55,0.20,1), fade duration 0.1 s. Both buttons sample `#E8862F` in every new PNG; seven dimensions and fourteen color samples were checked independently. No button settings, gaps, background or board panel changed.

**Latest correction validation:** affected focused PlayMode **121/121 passed**, 2.62 s; full EditMode **740/740 passed**, 8.39 s; full PlayMode **414 passed, 3 explicit hardware-timing skips, 0 failed**, 103.75 s. No unexpected Console entries. Evidence and exact correction scope are indexed in `Builds/Validation/Phase18Step2/step5_5/review-corrections/README.md`; it contains the new screenshots, capture/color records, latest suite XML and pre-correction prefab/scene snapshots. Four temporary Game view presets removed, normal Editor progress unchanged, SampleScene clean and stopped at Android/1080×1920. Claude independently confirmed the corrections and evidence with no new findings. The human authorized the reviewed three-commit split; no push, Step 5.6 or release actions are included.

## 18.2 Step 5.6 result — Compact HUD validation (2026-11-28)

**Status:** validation complete and independently reviewed by Claude with no findings. The Step 5.5 commits were pushed through `0f881e2`, the baseline for this validation.

**Live move:** `Scene_RealGoalMove_UpdatesCompactHudFromTheResolvedSession` finds a goal-producing swap on a scratch copy of the starting board and performs it through queued scene touchscreen events. The test observes the busy state and waits for resolution. It verifies one move was spent and that score and goal progress both increased on the same session. The displayed moves, score, goal count, goal total and fill fraction match that session. The new test and the existing flow, geometry, recovery and picking tests passed.

**Capture matrix:** 28 new actual-resolution Unity Editor PNGs and three reused Step 5.5 Playing captures. Reference 1080×1920, short 1080×1200 and simulated S23 insets at 1080×2340 cover Playing, Won, Lost, All Levels Complete, Menu and Restart Confirmation. The other six profiles cover Playing and All Levels Complete, with an additional Menu capture for the 880×1730 SafeArea. The new undimmed Playing captures at 1080×2340, 1080×2400 and 720×1280 show MOVES spacing 5. The exact simulated SafeAreas are (60,70,940,2170) in 1080×2340, (120,90,880,1730) in 1080×1920 and (190,0,700,1920) in 1080×1920. Outcomes use injected resolved-move facts and the normal Next route under an isolated progression key. Menu and Confirmation use normal commands within the fixture session. Filenames and the evidence index identify fixture-driven states and simulated SafeAreas.

**Inset checks:** outcome dimmer rect filled the render, the card sorted above it, and the card and buttons stayed within SafeArea. Pixel samples confirmed darkening in all four outside strips and at the HUD shell and shadow for both inset profiles. The Menu captures show neither HUD nor shadow, with HUD alpha zero and the outcome card and dimmer inactive. TopBar remained 112 u throughout. The Scaled case used 722 u content at 0.8698 scale and 73.66 px cells. Existing tests verified recovery to scale 1 and 120 px cells in the reference layout. Physical S23 verification remains in 18.5.

**Tests:** affected PlayMode **112/112 passed**. Full EditMode **740/740 passed** (same baseline). Full PlayMode **415 passed, 3 explicit hardware timing skips, 0 failed** (414 + 1). Console output matched the declared negative-test logs and test runner messages. Evidence includes PNG originals, review sheets, per-profile geometry and dimming records and suite XML in `Builds/Validation/Phase18Step2/step5_6/` (ignored).

**Cleanup:** all nine temporary Game view presets and the isolated fixture key were removed. The normal Editor progression key's presence and value matched the pre-run readback after both suites. SampleScene was clean with Play Mode stopped and Android/1080×1920 restored. The tracked diff is this record and the single scene integration test.

## 18.2 Step 6.1 result — Regular HUD sprite import (2026-11-29)

**Status.** Artwork and import validation are complete. Claude independently
reviewed the changes and the human approved Step 6.1. Baseline was clean at
`86cdf5c`.

**Artwork and import.** `GenerateHudSprites.py` now accepts `--tier compact|regular`
with Compact as the default. Compact regeneration matched all five tracked PNGs
and their documented hashes. Two Regular generations matched each other, and
their nine PNGs matched the copies imported in Android-target Unity. The shared
gem shadow is a baked soft ellipse. The fill includes the baked inset highlight,
with the separate glow deferred to the Unity visual review. The imported sizes
match the sources, including the 200×880 shell and 536×1216 shadow. Default and
Android size caps are 1024 for the shell, 2048 for the shadow, and 64–512 for the
other sprites. The full settings, borders, placement and provenance hashes are in
[the art README](../Art/README.md#phase-18--regular-hud-sprites).

**Evidence.** Focused imports **14/14 passed** (5 Compact and 9 Regular),
including the rerun after the review cleanup.
Full EditMode **749/749 passed** (740 + 9). Full PlayMode **415 passed, 3 explicit
hardware timing skips, 0 failed**, matching the baseline. Console entries were
the existing negative-test and runner messages, with a transient Unity MCP
connection notice during refresh. SampleScene is clean and idle at
Android/1080×1920. Import readback, test jobs, PlayMode XML and offline sRGB
composition previews at 1008 u and 792 u are under
`Builds/Validation/Phase18Step2/step6_1/` (ignored). There are no runtime, prefab,
scene, Compact-art, font or original gem changes.

**Review gates carried forward.**

- **6.2 — Pure logic.** Add the Regular width rule to the existing
  `HudTierLayout.Select`, retaining its height check. Annotate any updated
  narrow-width expectations. Cover the width/height boundaries, and add the
  six goal colors and remaining-goal formatting. Stop for review.
- **6.3 — Prefab and integration.** Cap eligible Tall results at Regular in
  `SafeAreaLayout`. Update Regular first so its extra text can fail before
  either view writes, and test that invalid formatting leaves both views
  unchanged. Require both Regular-only text bindings in a prefab test and
  check that Compact leaves both absent. Use one centered horizontal group
  for the level readout and its 24–170 u rules, with no nested groups. Anchor
  the goal count and total left and the remaining text right, leaving the
  flexible spacer between them. Stretch the bar with the mission text
  column and split the stat wells into equal anchored halves with a 16 u
  gap. Stop for review.
- **6.4 — Visuals and regression.** Check Linear-space blending, stretched
  seams, tiny fills and the 792 u floor in Unity. Verify both asymmetric
  SafeAreas, board sizing and picking, layout switches with live state, and
  the modal states. Inspect halo visibility in Linear color space and shadow
  overlap with the first gem row at the minimum Regular height, where the
  shadow samples about 10% opacity 44 u below the shell. Review whether the
  fill needs any baked glow. The
  board-panel alignment check belongs to the later board-panel step.
  Finish the Regular and Tall work before release.

## 18.2 Step 6.2 result — HUD tier eligibility and goal formatting (2026-11-29)

**Status.** Implementation and validation complete. Claude independently reviewed
the changes and the human approved Step 6.2. The Step 6.1 baseline is `b43ab11`.

**Tier selection.** The existing `HudTierLayout.Select` now requires the
available HUD width (SafeArea width minus both 36 u margins) to hold Regular's
792 u content before considering either larger tier. Each candidate also
requires its full control row to fit and its remaining board height to be at
least the positive board-region width. With the 48 u board margin, Regular
first fits at 864×1504 u. The Step 2 expectations below 864 u intentionally
change to Compact, including otherwise tall SafeAreas. The board-cell sweep
matched the original geometry. The pure selector still reports eligible Tall
geometry. Gameplay remains on Compact in this step, and Step 6.3 will cap
the active layout at Regular.

**Goal formatting.** `GoalColorName` maps the six collectible tile types to
uppercase display names. `GoalRemaining` shows the outstanding count or
`Goal complete!` at and above the target. It shares progress and target
validation with the existing fill calculation.

**Validation.** Focused EditMode **94/94 passed**, including the review rerun.
Full EditMode **783/783
passed** (749 + 34). The first PlayMode run stopped after 85 tests with an
Input System state-format exception and a Test Framework exception. Its
generated harness scene was moved to ignored evidence after reopening the
reference scene. The full rerun passed **415 tests, 3 explicit hardware
timing skips, 0 failures**. The Editor retained the Input System console
entries alongside the expected test and runner logs. Run In Background was
restored through Unity and verified against Git. The interruption is tracked in
[WatchList.md](../KnownIssues/WatchList.md). SampleScene is clean and idle
at Android/1080×1920. Test jobs, PlayMode XML and recovery evidence are in
`Builds/Validation/Phase18Step2/step6_2/` (ignored).

## 18.2 Step 6.3 result — Regular HUD prefab and scene integration (2026-11-29)

**Status.** Claude independently reviewed the integration and the numeric-spacing follow-up.
The human accepted the visuals and approved committing and pushing Step 6.3.
The baseline for this step is `7601096`.

**Prefab and scene.** Added the Regular prefab and its separate Fredoka SemiBold goal-count
shadow preset through Unity. The scene keeps a single TopBar and BottomControls. Regular is
an initially inactive sibling of Compact, with references to both roots in SafeAreaLayout
and both stats views in LevelHudView. Regular uses the 440 u shell, the existing Regular
sprites with PPU multiplier 1, shared vertical centers and TMP Baseline alignment for paired
numbers, and one rich-text color label. The fill is proportional and uses the baked art.
The separate glow remains deferred. Unity reserialized 42 driven Compact column and divider
RectTransform values when saving the scene. These are layout-group outputs. The Compact
prefab and the shared Fredoka assets are unchanged.

**Runtime.** SafeAreaLayout requests the existing selector with Regular as its maximum. The
selector still checks Regular's own width and height requirements and falls back to Compact.
Only the selected stats root becomes active. Both views receive the same progress and
catalog-derived level information. Regular formats its additional text before writing any
fields and is updated first. Rejected progress, level numbers and missing sprites leave
both views unchanged. BoardCameraFitter, Core, GameFlowController and modal routing are
unchanged.

| Existing test or fixture | Adaptation and reason |
| --- | --- |
| `HudTierLayoutTests` board-cell sweep | Also exercises capped selection. Across the same 31,911 profiles, a Regular maximum returns Regular exactly where the uncapped selector returns Regular or Tall, with the original cell size. Added explicit boundary cases. |
| `SafeAreaLayoutTests.ApprovedPortraitLayout_StaysInsideSafeArea` | The original Compact full, top-cutout, bottom-gesture and asymmetric-inset checks use shorter explicit SafeAreas, so their widths and control geometry still apply. The tall variants assert the selected Regular root, 440 u bar, 136 u buttons, 40 u gap and 72 u offset. The applicable width at 940 u is now 868 u for Regular and remains about 864.59 u for Compact. Added the 880 u inset and 864×1504 u boundary cases. |
| `SafeAreaLayoutTests.ApplyLayout_AfterANarrowSafeArea_ReturnsToTheFullLayout` and `Content_FollowsTheWidthContract_AndRecoversWithoutChangingReservedHeight` | Recovery uses a 1440 u Compact area for the prior scale-1 and 112 u shell assertions. The full-height recovery variant expects Regular. Startup fixtures now supply both roots before testing the existing missing-reference guards. |
| `SceneTouchInputTests.CameraFit_NoRoom_WarnsOnceKeepsCamera_AndRecoversWhenLayoutChanges` and `CameraFit_KeepsTheCellSizeOfThePreviousLayout` | Explicit short areas retain Compact recovery and size checks. The current-screen variants cover the selected tier, with the same camera, picking and original cell-size assertions. |
| `SceneTouchInputTests.Scene_ButtonRowUsesTheHudButtons_EdgeAligned_WithTheirStyleKept` | Runs with an explicit Compact area and with the current tier derived from the screen. The permitted gap varies by tier. Button identity, anchors, color, transition and label checks carry forward. The minimum- and below-minimum-width cases still exercise Compact. |
| `SceneTouchInputTests.Scene_StatsViewIsTheCompactPrefabAndShowsTheSessionValues` and `CompactContent_ExpandedOrScaled_RecoversWithUnchangedCellSize` | Use an explicit shorter Compact area for binding and recovery checks. The old width, mode, scale, 112 u height and refitted cell expectations are retained. |
| `SceneTouchInputTests.Scene_RealGoalMove_UpdatesCompactHudFromTheResolvedSession` | Renamed to cover both views. A real goal-producing touch move runs with Compact active in one case and Regular active in the other. Both views are checked immediately and again after switching away and back. The separate tier-switch test covers confirmation and outcome raycast order, Next Level, progression and Menu visibility. |
| `TestHud`, `LevelHudViewTests` and `CompactHudViewTests` | The shared fixture includes an inactive Regular view, the original Compact cases remain, and the Regular prefab tests reuse the Compact visible-ink and shared-baseline checks. Added startup and rejected-input coverage for both views. |

**Validation.** Focused EditMode **60/60 passed** and focused PlayMode **144/144
passed**. Full EditMode **788/788 passed** (783 + 5). Final full PlayMode **447
passed, 3 explicit hardware timing skips, 0 failed** (415 + 32). The first
focused run caught an incorrect short-SafeArea fixture height, which was
corrected. The first full PlayMode run flagged the collect text as overflowing
at all four Regular widths. Fredoka's 32 u text uses 38.72 u of line metrics.
Using a 40 u TMP rect centered on the approved 36 u slot keeps the text position
and clears the metric overflow. The repeat passed with that adjustment. The
previously recorded Input System error did not recur.

**Initial Unity renders.** At Android/1080×1920, Regular uses a 1008×440 u shell
and 120 px cells. At the simulated 864×1504 u SafeArea, the 792 u shell and
fixture values `22 / 22` and `222222` leave **19.18 u** from the visible
`SCORE` ink to the reserved score box. Cells measure 93.66 px there, matching
the previous board geometry for that SafeArea. The simulated 1440 u-high
Compact case retains 120 px cells. In the matched minimum-width screenshots
with the goal-count underlay on and off, the pixel difference best matches a
3 px downward shift at the 1:1 Canvas scale. Neither shared Fredoka font
asset changed. The normal progression key was unchanged and the isolated key
is absent. SampleScene is clean and idle at Android/1080×1920 with Run In
Background off. PNGs, geometry and pixel measurements, test jobs and suite XML
are in `Builds/Validation/Phase18Step2/step6_3/` (ignored). Step 6.4 remains a
separate visual validation checkpoint.

**Readout-spacing follow-up.** Unity sizes the Regular level and goal texts to their
preferred widths. A readout group inside the existing LevelRow keeps the entire level
readout centered. A separate group in CountRow keeps the count flush left and leaves
a flexible gap before the fixed, right-aligned remaining text. The level-label gap
is 14 u and the number-to-total gaps are 10 u. Shared baselines and font sizes
remain the same. This supersedes the initial fixed-width numeric boxes. The layout
uses Unity's existing layout pass with no custom per-frame measuring. The shared
`HudFormat.CollectGoalLabel` helper produces the approved rich-text label. The
startup error specifies that the Compact content must sit directly under `CompactHud`.

**Comparison evidence.** The initial Level 1 and minimum-width fixture captures
above are the before images. The after images, geometry readbacks and test evidence
are in `Builds/Validation/Phase18Step2/step6_3/readout-spacing/` (ignored). At the
1080×1920 reference, the visible gap from `LEVEL` to `1` is 15.40 u and the goal
count's ink starts 1.47 u from the visible `COLLECT` edge. At 792 u the widest
fixture still has 19.18 u from the visible `SCORE` label to the reserved score box.
The Compact capture matches the before PNG byte for byte, board cell measurements
match the original captures, and the scene file was unchanged by the follow-up.

**Follow-up tests.** The 792 u and 1008 u prefab cases cover one and two digits,
including 9 → 10 (written while inactive, then activated) and recovery to the
original single-digit widths. They check centering, gaps, baselines, visible ink
and the right-aligned remaining text. The first focused run exposed stale
characters in TMP's reused buffer when the value returned from two digits to one.
The shared ink assertion now checks only the current character count. Focused
EditMode **41/41** and PlayMode **146/146** passed. Full EditMode **790/790 passed**
(788 + 2). Full PlayMode **449 passed, 3 expected timing skips, 0 failed**
(447 + 2). The Input System error did not recur. SampleScene is clean and idle
at Android/1080×1920 with Run In Background off.

**Asymmetric SafeAreas.** At 940 u of safe width, the centered Regular shell is
868 u and the planned board panel based on the fitted cells is 864.59 u. At
880 u of safe width, they measure 808 u and 803.12 u. Assess the slight difference
when the board panel is implemented.

## 18.2 Step 6.4 result — Regular HUD final validation (2026-11-29)

**Status.** Claude completed the independent validation and targeted review.
The human accepted the Regular HUD visuals and closed Step 6.4 on November 30.

**Test coverage.** `Scene_HudHiddenAtLoad_ShowsTheSelectedTierAtPlay` derives the
expected tier and height from the current SafeArea, Canvas scale, the selector
capped at Regular and the tier metrics. It checks that the HUD starts hidden,
then checks the active view and `TopBar` height after a normal Menu layout pass
and again when Play first shows it. At 720×1280, `SafeAreaLayout.OnEnable` can
select Compact before the CanvasScaler has applied the actual scale. Its normal
`Update` detects the corrected scale and selects Regular while Menu still
hides the HUD. The existing startup behavior is retained. At
1080×1920 and 720×1280, the visible HUD is Regular at 440 u. The
two existing real goal-producing move cases switch tiers in both directions
and back. After two normal Unity frames, the Regular readout has a centered level
group, 14 u after `LEVEL`, 10 u before each total, a goal count aligned with
`COLLECT`, and a right-aligned remaining count with at least 12 u clearance.
Distances are converted from screen pixels to Canvas units. The tests inspect
live geometry without forced Canvas, layout or TMP rebuilds. Both HUDs continue
to match the same session, and the tests retain the board sizing and input
picking assertions.

**New captures.** The evidence index, review sheet, 15 full Game view PNGs,
native crops and measurements are in
`Builds/Validation/Phase18Step2/step6_4/` (ignored). All renders use Unity's
Linear color space. Insets were applied only for the three synthetic profiles.
Fixture-driven states use injected move results and an isolated progression key.

| Game view | SafeArea | Captures |
|---|---|---|
| 720×1280, 1080×2160, 1080×2340, 1080×2400, 1440×2960 | Full | Playing at each resolution (5) |
| 1080×2340 | Synthetic asymmetric `(60,70,940,2170)` | Playing and fixture-driven All Levels Complete (2) |
| 1080×1920 | Synthetic asymmetric `(120,90,880,1730)` | Partial fill, Confirmation, Lost, Won, All Levels Complete and Menu, all fixture-driven (6) |
| 1080×1920 | Synthetic threshold `(108,180,864,1504)` | Fixture-driven 1/30 fill with shell shadow on/off (2) |

**Visual and geometry results.** The gem halo is subtle but visible at native
720×1280, and the thin gold rules and well and shell outlines remain legible.
Native crops at 792, 808, 868 and 1008 u show consistent rounded corners without
visible slicing seams. Zero hides the fill. At 792 u, `1/30` draws a 16.8 u fill
with its two sliced caps compressed into an oval. The 808 u fixture shows
`12/25` with 249.6 u filled. The accepted undimmed 6.3 `22 / 22` fixture shows
the full-width fill, and the new Won and All Levels Complete captures corroborate
completion. The human accepted the baked highlight in all three nonzero states
and closed the separate progress-fill glow item for Regular.

The matched full 1080×1920 comparison uses the accepted Compact capture reused by
5.6 and the accepted Regular capture from 6.3. The first cell begins at y=468 in
Compact and y=608 in Regular, and the first gem pixel on the same sample column
moves down exactly 140 px. The Regular shell ends 144 u above the first cell.
The minimum eligible Regular profile has 93.66 px cells and a 41.37 u gap. The
Play Mode shadow on/off comparison there measured 0.51% lower mean RGB intensity
across 41,860 sampled gem pixels, with a maximum reduction of 4.23%. The first
row remains readable. The captured board cell sizes agree with the Compact
geometry. Tall-screen Regular layouts retain larger gaps until Step 7. Take the
868/864.59 u and 808/803.12 u asymmetric shell and panel comparisons above into
the board-panel review.

**Modal and Menu results.** The two asymmetric profiles show full-screen
dimming, including all four strips outside the SafeArea. The matched sample
ratios are about 0.667 outside the SafeArea, 0.639 over the shell and 0.662 over
its shadow relative to the undimmed frame. Outcome and confirmation cards sit
above their dimmers. The top UI raycast hit at each button is on that button and
the card and controls stay inside the SafeArea. The post-completion Menu shows
`Play Again` with no HUD, shadow or dimmer visible.

**Test runs and cleanup.** The first focused PlayMode run was interrupted after
the Unity test-runner connection dropped. The Test Framework logged a
`NullReferenceException` in `PlayModeRunTask.cs:52`. Its evidence is retained and
the underlying cause remains undetermined. The recorded Input System
`KEYS`/`TSCR` error did not recur. Focused PlayMode **88/88 passed** on rerun. The
full suites matched the original baseline of **790 EditMode passes** and
**449 PlayMode passes, 3 expected timing skips, 0 failed**. The recurrence is
also recorded in the WatchList. `ShellShadow` was restored in Play Mode and
the visual fixture key and temporary presets were removed.

**Targeted review follow-up.** The first 720×1280 startup check exposed the
pre-layout Compact selection described above. After aligning the test with
the normal Menu layout pass, the dedicated startup test and both real-move
cases passed at 720×1280 and 1080×1920 (**3/3 at each size**).
The renamed startup test passed on its own at 1080×1920 (**1/1**).
At Android/1080×1920 the corrected full suites passed with **790 EditMode** and
**450 PlayMode** passes, **3 expected timing skips**, and **0 failures**. Neither
the runner interruption nor the Input System error recurred in these reruns.
The results and Editor readback are in `step6_4/targeted-review/`. The temporary
720×1280 preset was removed. Unity is idle with a clean SampleScene,
Android/1080×1920 and Run In Background off. Normal Editor progression read
back unchanged.

## 18.2 Step 7.1 result — Tall HUD sprite import (2026-11-30)

**Status.** Claude completed the independent review and the human approved
Step 7.1 on December 1. The approved artwork comes from B4-A Final Polish v3
frame 1a and its visual spec. `GenerateHudSprites.py --tier tall` reuses the existing shell,
well, halo, shadow, track and fill drawing functions. The goal fill has Regular's
baked highlight. Tall will reference Regular's existing gold rule in Step 7.3.

**Provenance and imports.** Two independent Tall runs matched byte for byte.
Compact (5 PNGs) and Regular (9 PNGs) regenerated byte for byte against the
existing assets and recorded SHA-256 values. All eight imported Tall sprites
retain the PNG dimensions, including the 536×1736 shadow. The importer uses
Sprite / Single, Full Rect, 200 PPU, centered pivot, no NPOT scaling and an
uncompressed RGBA32 Android override. The design hashes, per-sprite SHA-256,
dimensions, borders and platform limits are in [Art Provenance](../Art/README.md).
The ignored `Builds/Validation/Phase18Step2/step7_1/` evidence includes the
readback and the 1008 u / 832 u offline sRGB preview. The Tall prefab and
Unity Linear-space visual checks belong to later gates.

**Validation.** At Android/1080×1920, focused EditMode passed **22/22**
(5 Compact, 9 Regular and 8 Tall). Full EditMode passed **798/798** (790 + 8).
Full PlayMode passed **450**, with **3 expected timing skips and 0 failures**
(unchanged). The final Console contains the expected negative-test messages and
test-runner output. SampleScene is clean and idle, with Run In Background off
and normal Editor progression unchanged. The Git index is empty and the two
6.4 commits remain local.

**Approved decisions for later gates.**

- **7.2 — Eligibility.** Set `TallMinContentWidth` to 832 u (904 u of SafeArea) in
  the existing selector. Keep the Regular cap during this gate. Document that
  880×1836, 864×1820, 864×3000 and 864.1×3000 now expect Regular, and update
  the sweep's below-boundary expectation to use per-tier eligibility.
- **7.3 — Integration.** Remove the temporary `maxTier` parameter and its
  cap-only tests when activating all tiers. Use the synthetic SafeArea
  `(88, 30, 904, 1860)` in the 1080×1920 real-scene suite so Tall is exercised
  at its 832 u floor. Keep three explicit and distinct `HudStatsView` references.
  Keep their live and inactive values synchronized and prove rejected inputs
  leave all three untouched. Use a separate Tall goal-count material preset.
  Reuse Regular's 170×2 u gold rule and mirror the right-hand Image so both
  bright ends face the level label.
- **7.4 — Visuals and regression.** Use actual tall Game views for the 1008 u
  Tall shell and carry forward the approved synthetic inset, tiny-fill and
  shadow checks. Review the scaled Tall gem shadow in Unity's Linear color
  space and check the mirrored rules at their rendered widths. The progress
  fill retains the baked highlight used by Regular.

## 18.2 Step 7.2 result — Tall HUD eligibility (2026-12-01)

**Status.** Claude completed the independent review with no blocking findings,
and the human approved Step 7.2 on December 1. The runtime still passes the
Regular cap. The Tall prefab and scene activation belong to Step 7.3.

**Rule.** `HudTierLayout.Select` checks Tall's 832 u shell floor and the existing
control-row and board-fit geometry. Two 36 u HUD margins make the SafeArea
width floor 904 u. With the scene's 48 u board margins and Tall's 1052 u
reservation, the height floor is `safeWidth + 956 u`. The selector calculates
that floor from the actual board margins and tier metrics. Regular keeps its
792 u shell floor, and Compact keeps its existing fallback and scaling.

**Changed test expectations.** The four cases below meet Tall's height
requirement but have less than 832 u of usable shell width. Their board cell
sizes are preserved and their uncapped selector expectation changes from Tall
to Regular.

| Test | SafeArea (u) | Shell width (u) |
|---|---|---:|
| `Boundaries_SwitchExactlyWhereTheBoardStopsBeingWidthLimited` | 880×1836 | 808 |
| `Boundaries_SwitchExactlyWhereTheBoardStopsBeingWidthLimited` | 864×1820 | 792 |
| `WidthBoundary_RequiresRoomForTheUnscaledRegularContent` | 864×3000 | 792 |
| `WidthBoundary_RequiresRoomForTheUnscaledRegularContent` | 864.1×3000 | 792.1 |

The width and height threshold sweep uses each tier's own content floor.
Tall's at-threshold result is now Regular for widths from 864 u up to 904 u
exclusive. Just below Tall's height threshold, the fallback still starts at
the Regular width floor. The cell-size sweep adds widths 903.9, 904 and 904.1 u
and compares **40,614 SafeAreas** against the original board geometry with
both uncapped and Regular-capped selection.

**New cases.** Exact Tall entry at 904×1860, both sides of the two boundaries,
and narrow areas with extra height. Synthetic rectangles include the approved
`(88, 30, 904, 1860)` floor and asymmetric 940 u and 880 u widths. They check the
selected tier, horizontal board centering and the limiting board span. Margin
cases at 32 u and 64 u move Tall's height boundary while using the same width
floor. Step 7.3 still owns the real-scene synthetic Tall test and right-hand
gold-rule mirroring. Step 7.4 checks the gem shadow and rendered rule appearance.

**Validation.** At Android/1080×1920, focused layout tests passed **109/109**
(75 selector and 34 Compact geometry). Full EditMode passed **813/813**
(798 + 15). Full PlayMode passed **450**, with **3 expected timing skips and
0 failures**. SampleScene is clean and idle, and normal progression read back
unchanged. The test runs and Editor readback are in
`Builds/Validation/Phase18Step2/step7_2/` (ignored).

## 18.2 Step 7.3 result — Tall HUD integration (2026-12-01)

**Status.** Claude completed the independent technical review and the human
approved Step 7.3 technically. Final Tall visual acceptance is pending
Step 7.4. The Unity authoring operation created `TallHud.prefab` and
`Fredoka-SemiBold Tall Goal Count Shadow.mat`, and wired the inactive prefab
instance under `SampleScene/TopBar`. The Tall shell is 700 u high and the
minimum width is 832 u. Tall uses the imported sprites, mirrored Regular
gold rule, flexible baseline-aligned numeric pairs and baked fill highlight.

**Runtime.** The uncapped selector chooses one of the three tiers. SafeAreaLayout
sizes the existing TopBar and controls, turns off both other roots and then
activates the selected root. The existing update still corrects for a Canvas
scale that settles after scene load. The HUD remains hidden in Menu during
that correction. LevelHudView validates three distinct views and forwards
progress and catalog numbering to all three, including inactive views. Goal
sprite and outcome title resolution run before writing, and Tall validates the
same complete data Regular needs before any view writes. The Compact and
Regular prefabs, shared Fredoka materials, board fitter and Core are unchanged.

**Adapted tests.** Removed the five temporary Regular-cap cases and the capped
assertion in the geometry sweep. The 40,614-profile uncapped sweep and all tier
boundary and fallback cases remain. The scene fixture uses the uncapped selector
for default screen expectations and retains both Compact/Regular real-move
directions. It adds Tall → Regular → Compact → Tall at a fixed SafeArea width
of 904 u (heights 1860, 1600, 1500, 1860). A real goal-producing touch move
precedes the switches. Tests compare the same session and progression, board
cell size, central and outer-edge picking, active root, catalog-derived
numbering and all three HUD snapshots after natural Canvas layout. Coverage
also checks Tall while Confirmation and Outcome are visible, then Menu
visibility. Startup validation and invalid-state tests cover missing or
duplicate views and roots, malformed values, invalid levels and missing sprites.

**Text fit.** Fredoka's face metrics size the TMP rectangles. The first completed
focused run exposed two Tall prefab failures. The LEVEL ink exceeded its
line-height-only baseline-centered rectangle. The five baseline-aligned boxes
now use the greater of face line height and twice the larger of ascent and
descent, plus 2 u. Their anchors and shared baselines stay fixed. The Tall
prefab cases check overflow flags, visible ink, and count and total clearance
between the COLLECT label and the progress track, including 4 u for the underlay.

**Initial Unity captures.** At the 832 u floor the capture uses the synthetic
SafeArea `(88, 30, 904, 1860)` in a 1080×1920 Game view, with **98.54 px** cells.
At 1008 u it uses the full 1080×2340 Game view, with **120 px** cells. Both show
the isolated Level 1 session and the widest display-only fixture
(`22 / 22`, `222222`). The baseline measured **127 u down from CountRow top**
and **171 u down from MissionText top**. In the minimum-width widest fixture
the count's visible ink begins about 43 px below the COLLECT label's ink.
The matched underlay-on/off frames show changed pixels ending 21 px above
the progress track. This is initial Editor evidence for visual review.

**Runner recovery.** The first focused attempt stopped after 123 finished cases
with a Test Framework `NullReferenceException` at `PlayModeRunTask.cs:52`
and the previously documented `KEYS`/`TSCR` Input System mismatch. The
interrupted job, Console stack traces and temporary
harness scene are retained in `Builds/Validation/Phase18Step2/step7_3/` (ignored).
Clearing the stuck job left only a virtual Touchscreen. A full Editor restart
and MCP reconnection restored native Keyboard and Mouse. The recurrence is
in the WatchList, and the underlying cause remains unconfirmed.

**Regression totals.** Focused PlayMode passed **145/145** after the text fit
correction. Full EditMode passed **808/808** (813 − 5 cap-only cases + 0).
Full PlayMode passed **469** (450 + 19), with **3 expected skips and 0 failures**.
The 19 additions are seven Tall prefab cases, seven view validation cases,
four SafeArea layout cases and one same-width scene case. The runner error
did not recur in the final focused or full suites.

**Serialized diff and cleanup.** Unity added the Tall prefab instance,
one TopBar child link and the two scene references. The new instance includes
Unity's default transform overrides and an empty `m_Name` with its generated
trailing space. The Compact and Regular prefabs and shared font assets matched
their pre-edit hashes. Android/1080×1920 was restored, the temporary preset and
fixture key were removed, and normal progression read back unchanged.
SampleScene is clean and idle. The evidence, full repository diff with the
new files, and tests are under `Builds/Validation/Phase18Step2/step7_3/`.

## 18.2 Step 7.4 result — Tall HUD final validation (2026-12-06)

**Review status (2026-12-07).** Claude completed independent review with no
findings. The human accepted the Tall HUD visuals, including the halo, shadows,
gold rules, sliced sprites, fill states and board positioning. The goal-count
baseline stays at 127 u below the CountRow top (171 u below the MissionText
top). The baked fill highlight is final for Tall. Physical S23 verification
remains in 18.5.

**Native Unity captures.** The 12 new PNGs cover Playing at full 1080×2160,
1080×2400 and 1440×2960, five states at the synthetic asymmetric
1080×2340 Tall case, Playing at its synthetic Regular fallback, and three
minimum-width fill/shadow frames. The actual full-width 1080×2340 Playing
and widest fixtures, minimum-width Playing, widest fixture and underlay-off
frames are reused from 7.3. Matched Regular geometry is reused from 6.4.
The review sheet and raw filenames distinguish full Game views, synthetic
SafeAreas and fixture-driven overlays or progress values.

| Game view | SafeArea | Tier and shell width | Board cell | Top / bottom board gap |
| --- | --- | --- | --- | --- |
| 1080×2160 | Full | Tall, 1008 u | 120 px | 106 / 106 u |
| 1080×2400 | Full | Tall, 1008 u | 120 px | 226 / 226 u |
| 1440×2960 | Full, scale 1.3333 | Tall, 1008 u | 160 px (120 u) | 136 / 136 u |
| 1080×2340 | (60, 70, 940, 2170), synthetic | Tall, 868 u | 102.93 px | 179.29 / 179.29 u |
| 1080×2340 | (120, 70, 880, 2170), synthetic | Regular, 808 u | 95.61 px | 366.56 / 366.56 u |
| 1080×1920 | (88, 30, 904, 1860), synthetic | Tall, 832 u | 98.54 px | 41.85 / 41.85 u |

Board cells matched the original fit at every measured profile. Relative
to the matching Regular layouts from 6.4, the Tall board center is 102 u
lower (136 px at 1440×2960). The existing same-width three-tier scene
transition, center and edge picking, and 40,614-profile geometry sweep
remain covered. The asymmetric HUD/board width difference remains with
the board-panel step.

**Native visual inspection.** The 832 u and 1008 u crops show Level 1
(`0 / 25`) and the widest fixture (`22 / 22`, score `222222`).
The count's ink begins about 43 u below the COLLECT label ink, and the
widest matched underlay comparison at 832 u leaves 21 px above the track.
The count remains closer to the track than the label. The blue halo and
soft gem shadow are visible in Unity's Linear rendering. Gold rules fade
in opposite directions and their thin edges remain visible. The shell,
wells, track and fill retain their corners across the reviewed widths,
with no visible stretched seams. The matched 832 u Play Mode shell-shadow
comparison measured a 0.445% mean RGB reduction on sampled first-row
gem pixels and a 4.082% maximum. The shadow was restored.

**Fill and overlays.** Zero hides the fill. At 832 u, 1/30 draws a visible
13.87 u pill with compressed end caps and 12/30 draws a 166.4 u fill.
Completion spans the track. The baked highlight remains visible in the
native crops. At synthetic Tall insets, Confirmation, Won and All Levels
Complete darken all four strips outside SafeArea as well as the shell and
shadow. Cards sort above their dimmers, stay inside the SafeArea, and
their buttons are the top UI raycast hits. The post-completion Menu hides
the HUD and modal dimmers. Lost remains covered by existing PlayMode tests.

**Startup.** The existing resolution-independent startup test passed in an
actual 1080×2340 Android Game view with full SafeArea (0, 0, 1080, 2340),
Canvas scale 1, Tall selected and TopBar height 700 u. The HUD was hidden
at load and throughout Menu, and visible on Play with only Tall active.
The temporary readback line was removed after saving the XML. The Game
view was restored to Android/1080×1920 before the final suites.

**Tests and cleanup.** `TallHudViewTests.AssertCountClearance` now measures
the track's top from its RectTransform instead of using an 18 u half-height.
Focused PlayMode passed **145/145**. Full EditMode passed **808/808**.
Full PlayMode passed **469**, with **3 expected timing skips and 0 failures**
out of 472. The Input System and Test Framework interruptions recorded in
the WatchList did not recur. Unity is idle on a clean SampleScene.
The temporary Game view presets and isolated progression key were removed.
Normal Editor progression remained at 1, and the scene, prefabs and Tall
underlay material matched their before-run hashes.

The review sheet, native crops, raw captures, per-profile measurements,
test XML and validation diff are under
`Builds/Validation/Phase18Step2/step7_4/` (ignored). Step 7.4 changed only
this record and the clearance test.

## 18.2 Step 8.1 — Shared gameplay button artwork (2026-12-07)

**Status (2026-12-07).** Claude completed the independent implementation
review with no blocking findings. The human accepted Step 8.1.
`GenerateHudSprites.py --buttons --tier <tier>` generates four
surface states and one drop shadow per tier. Highlighted also serves
Selected. The generator uses the existing HUD drawing and blur routines.
Two independent runs produced identical bytes for all 15 imported PNGs.
All 22 earlier HUD PNGs regenerated byte-for-byte. A pixel comparison
confirmed that the central face column moves down exactly 20, 24 and 24
source pixels in Compact, Regular and Tall respectively.

**Import and preview.** All sprites retained their native size, horizontal
slice borders and 200 PPU on the Android target. The importer readback
includes the default and Android maximum sizes and actual RGBA32 format.
`Docs/Art/README.md` records the design sources, exact palettes, slices,
shadow extents and per-file SHA-256 hashes. The two offline sRGB sheets
show each tier at its design width and at 220 u. The provisional disabled
surface needs a human visual decision under the real dimmers in 8.3.

**Regression.** Focused EditMode import tests passed 37/37 (22 existing
and 15 new). Full EditMode passed 823/823 (808 + 15). Full PlayMode passed
469 with three expected timing skips and zero failures (469 + 0).
Both suites ran at Android/1080×1920. The recorded runner interruptions
did not recur. SampleScene was clean and in Play Mode at the start and
was left clean and idle. Evidence is in
`Builds/Validation/Phase18Step2/step8_1/`, including XML, importer readback,
both independent output sets and the design-width and minimum-width previews.

**8.2 and 8.3 handoff.** Resolve the two gameplay buttons through the
BottomControls hierarchy or the existing serialized references. Apply
the sprite set and tier typography together, with code constants for the
46/50/52 u maximum size, 0/.02/.02 em tracking and 5/6/6 u resting label
lift. Tune the shared text shadow for about 2 u at size 50. Validate the
required row reference, all sprites and both buttons' graphics and labels
from `SafeAreaLayout.Awake`, before any layout application. Test a missing
sprite at startup. Verify held Restart across a tier switch, the new
pressed override and a single confirmation on release. Cover disabled
switching and recovery and review the disabled state under Confirmation
and Outcome. Preserve the existing hit rects, navigation and listeners.

## 18.2 Step 8.2 result — Shared gameplay button integration (2026-12-07)

**Status (2026-12-07).** Codex implemented the runtime, scene and tests and captured all six Game views. During the temporary handoff Claude measured the images, reran the tests, verified cleanup and drafted this record. Claude reviewed Codex's implementation independently. ChatGPT reviewed the supplied visual and test evidence. On resuming, Codex checked Claude's measurements against the source PNGs, the runner results against the handoff and the scene delta against the pre-edit scene. The human accepted the resting and pressed appearances and the existing label alignment. The disabled palette awaits the 8.3 review beneath the actual Confirmation and Outcome dimmers.

**Runtime.** New `GameplayButtonRowView` on `Canvas/SafeArea/LevelHud/BottomControls`
holds the three serialized sprite sets (normal, highlighted, pressed, disabled,
shadow) and the Button, Surface, Shadow and Label references for Menu and
Restart. Typography and geometry are code constants: maximum label size 46/50/52 u,
character spacing 0/2/2 (TMP's em/100, so .02 em), label bottom offset 10/12/12 u
with zero top offset (the lip height, so the label centres on the resting face),
and Shadow offsets of 36/42 u left and right, 24/28 u above and 48/56 u below.
`ApplyTier` sets the Shadow sprite and rect, the label settings, then
`Surface.sprite`, then `Button.spriteState`. Unity then re-shows the
current state's sprite. It runs on every layout application with no
last-tier cache. `SafeAreaLayout` gains the required `buttonRow` reference.
Its `Awake` calls `ValidateConfiguration`, which checks the five sprites per
tier, distinct buttons under BottomControls, each child's parent and
`targetGraphic == Surface`. `ApplyLayout` calls `ApplyTier` after sizing the
buttons. `FitControls`, Core, `BoardCameraFitter` and the flow logic are unchanged.

**Scene.** Each existing button root keeps its GameObject, `Button`
component, anchors, pivot, `Navigation.None` and code-added listeners. New
children in draw order: `Shadow` (Sliced, raycast off), `Surface` (Sliced,
stretched to the button rect with zero offsets, alpha hit threshold 0, the
only raycast target) and the existing label. The orange root Images were removed. Each
Button now targets its Surface with the Sprite Swap transition and the
Highlighted sprite also serves Selected. Labels use Fredoka SemiBold SDF,
`#E8ECFF`, raycast off, with the new shared material
`Fredoka-SemiBold Gameplay Button Shadow.mat`: underlay `#050828` at 60%,
zero softness, dilation and horizontal offset, tuned to 2 u down at 50 u.
Serialized delta against the pre-edit scene: 17 objects added (two Shadow
and two Surface GameObjects with RectTransform, Image and CanvasRenderer,
plus the row component). Two were removed (the two root Images). Fourteen were
edited (both button GameObjects, RectTransforms and Buttons, both labels,
BottomControls and the `SafeAreaLayout` reference). The root CanvasRenderers remain
without a Graphic by explicit decision. Main Menu, Confirmation and Outcome are untouched.

**Adapted and new tests.** `Scene_ButtonRowUsesTheHudButtons_EdgeAligned_WithTheirStyleKept(bool)`
became `..._WithTierStyle(Compact, Regular, Tall)`. The orange tint and
ColorTint assertions moved to Surface (white tint, Sprite Swap, sole raycast
target, rect equal to the button). Edge, gap and label-fit checks remain.
It adds per-tier sprites and slices, native sprite height equal to the
rect height, shadow offsets and slice difference equal to twice the margin,
label size, spacing, offsets and centre on the resting face, and the shared
material's underlay values. Further checks cover the pressed sprite's face
shifted by exactly the lip, all five states with a stationary label, a hit
just inside the corner and a miss just outside. `MinimumWidthButtons_...`
now expects 46 u at 220 u. `BelowMinimumButtons_...` keeps its one-line and
overshoot checks with the range 24–45.99 u. The Main Menu background
opacity assertion at line 108 was kept. `SafeAreaLayoutTests` builds a row
in its fixture and adds `Awake_RejectsInvalidButtonStyle` (missing sprite,
wrong target, missing row). New `Restart_HeldAcrossTierSwitch_ClicksOnlyOnReleaseInside(bool)`
holds a real touch inside both the Compact and Regular rects across a switch.
It checks the new pressed override, no action before release, one confirmation
on release, the new disabled sprite on both buttons after a switch to Tall,
and recovery after cancel. The release-outside case checks no click and a
following ordinary tap.

**Regression.** The first focused run passed 78/79. The release-outside case
failed in TearDown on an Input System log, "Cached unprocessed value
unexpectedly became outdated", after the touch was moved off the button and
released. During implementation Codex added an ordinary tap after the cancelled drag to assert that the next release still opens exactly one confirmation. The cleanup error did not recur in the subsequent runs. Its cause is unconfirmed (see `Docs/KnownIssues/WatchList.md`). Results: focused 144/144, full
EditMode 823/823 (823 + 0) and full PlayMode 475 passed with 3 expected skips
and 0 failures (469 + 6: one more tier case, three validation cases, two
held-touch cases). Claude's rerun on the unchanged tree: the held-touch
cases passed three times in a row, then full EditMode 823/823 and full
PlayMode 475 passed, 3 skips, 0 failures. The recorded runner interruptions
did not recur. Only expected negative-test messages reached the Console.

**Captures.** Restart pressed and released at actual Game views:
Compact 1080×1200, Regular 1080×1920, Tall 1080×2340, all at Canvas scale 1.
Measured from the PNGs: the face moves exactly 10/12/12 px with a pixel-exact
match after the shift. No pixel in the measured 60 px surround outside the button rect changes, so the
shadow and background stay fixed. The label's bright-ink box is identical
in both frames, with about 97% of its pixels byte-identical. The rest are
anti-aliased edges over the shifted gradient. Surface and label rects are
identical between frames. The label ink centre sits 1.5–2 px below
the resting-face centre because TMP centres the line box, not the cap
height. The human accepted that alignment. Codex's first crop
attempt misread the background as the face edge. Its output is kept in
`screenshots/codex-first-crop-attempt/`.

**Cleanup.** The temporary Game view presets and the isolated progression key
were removed. Normal Editor progression still reads 1. Android/1080×1920
was restored and SampleScene is clean and idle. A pre-existing
`Match3.Tests.Flow.6c833bf4…` Editor PlayerPrefs key from an earlier test
run was observed and left in place. Evidence, including the test XML, scene delta,
captures, `press-release-native.png` and `pixels.txt`, is in
`Builds/Validation/Phase18Step2/step8_2/` (ignored).

## 18.2 Step 8.3 result — Shared gameplay button validation (2026-12-08)

Claude completed the independent review with no blocking findings. The human
accepted the existing disabled palette, full-brightness labels and Sprite
Swap transitions. Keep the current texture imports. Physical S23 gameplay and
button-transition verification remains in Phase 18.5.

Eight Linear-color-space captures and native crops are indexed in
`Builds/Validation/Phase18Step2/step8_3/README.md` (ignored). Regular at actual
720×1280 shows Normal, Highlighted (Editor mouse only), Disabled during a real
cascade and Disabled beneath Restart Confirmation. Tall at actual 1080×2340
with synthetic SafeArea (60, 70, 940, 2170) shows Normal and Disabled beneath a
fixture-driven Won outcome. Compact at actual 1080×1920 with synthetic
SafeArea (268, 0, 544, 1920) shows Normal and Disabled beneath Restart
Confirmation with 220 u buttons.

Three real swaps spent three moves and increased the score from 0 to 2400.
Each disabled period lasted about 1.01, 1.42 or 1.02 seconds. The 20 Normal and
50 Disabled row crops were byte-identical within each state. The production
input controller signals busy when the swap starts and clears it after the
board settles, with no busy-state toggles during cascades. The sampled face
changed from #2A317E to #232747 during play and the label sample stayed #E8ECFF.
Both labels remained readable under the dimmers, the modal controls received
the top raycast hits and attempts to click the disabled row took no action.
Cancel restored gameplay and the Outcome Menu returned to Main Menu.

At 220 u both labels fit on one line and the sliced caps showed no open seams.
The centred rows kept the shadow rectangles within the tested SafeAreas.
The closest side clearances were 92 px for Regular, 48 px for Tall and
0 px for Compact. Minor pixel stepping at the curved button corners was
visible at 720 px and is recorded in `Docs/KnownIssues/WatchList.md`.
Step 8.2 supplies the accepted press displacement, stationary label and
rectangular hit-area evidence.

Focused PlayMode passed 144/144. Full EditMode passed 823/823 and full PlayMode
passed 475 with three expected timing skips and zero failures. The recorded
Input System and Test Framework interruptions did not recur. Both full suites
ran after Android/1080×1920 was restored. The four temporary presets and
isolated capture key were removed. SampleScene was left clean and idle and
normal progression still read 1. The validation produced no tracked changes.

During the live capture, Codex temporarily enabled Run In Background in Play
Mode to keep time advancing while Unity lacked OS focus. The setting was
restored to its original false value and checked again after the suites.
This temporary Editor setting change lacked explicit prior approval. Obtain
prior approval for future temporary Editor setting changes.

## 18.2 Steps 9.1–9.2 — Gameplay space background (2026-12-08)

The human accepted the single Tall-based 720×1560 texture after independent
review of the six offline profiles. The short-screen crop keeps the violet
glow and the faint blue wash at the bottom. Keep the two sparse star layers,
deterministic dither and top-anchored cover fit. The tracked generator and
approved import regenerate byte for byte. Source hashes and the generation
command are in `Docs/Art/README.md`.

`SampleScene` adds `GameplayBackgroundCanvas`, Screen Space–Camera with
Main Camera, plane distance 25, Default sorting layer and order −100.
Its RawImage uses a top-centered pivot and Envelope Parent at 720/1560.
It has no raycast target, raycaster or collider. There is no runtime
background script or tie to HUD tiers or SafeArea. Unity initially
refreshed the Regular HUD prefab layout overrides and two TMP color caches.
The existing scene objects were restored byte for byte from the pre-edit
snapshot, leaving eight new serialization documents and one SceneRoots
entry. Two blank fields retain Unity's serialized trailing space.

The Android-target Editor imports the texture at native size as
`RGBA32 / R8G8B8A8_SRGB`, with one mip and 4.28 MiB of raw texel storage.
The initial Unity captures cover full Game views at 1080×1200,
1080×1920 and 1080×2340, plus Playing, Restart Confirmation,
fixture-driven Won and Main Menu on 1080×2340 with synthetic
SafeArea (60, 70, 940, 2170). The viewport is fully covered behind the
board and HUD. The modal cards and their raycast hits stayed above the
dimmers. The menu's opaque background still covers the full render.
Blue and purple gem edges were clear in the native crops.

All channels in the 12 sampled gradient columns were within one 8-bit
level of the scaled source. The longest single RGB triplet run at
Regular x=8 was 20 px in both. The Editor allocated B10G11R11_UFloatPack32
camera color attachments and an R8G8B8A8_SRGB Game view target. The
native comparison showed no objectionable banding. Render settings
were preserved. Physical S23 validation remains in 18.5.

Step 9.2 adds two scene tests for the background's rendering and input
configuration, and its viewport fit and board picking across a SafeArea
change. The final focused run passed 146/146. Full EditMode passed 823/823
and full PlayMode passed 477 (475 + 2), with three expected timing skips
and zero failures. Two earlier focused runs each passed 145/146. In the
failing Restart cases, `(Restart,True)` and `(Restart,False)`, the game was
still in Playing at the post-release assertion. All four Confirmation
cases passed in isolation, in the full suite and in the final focused
run. Five further independent class runs passed 245/245 tests in total,
including 10/10 Restart executions, with the two background tests directly
preceding Restart on each run. The cause remains unconfirmed and the
WatchList records the trigger for proposing a controlled comparison
against `ba282de`. Both initial results and all diagnostic logs are
retained. The previously tracked runner errors did not recur.

Android/1080×1920 was restored before full regression.
The four temporary presets and isolated capture key were removed.
SampleScene was left clean and idle, normal progression still read 1,
and Run In Background remained off. Evidence is in
`Builds/Validation/Phase18Step2/step9_2/` (ignored). Claude completed
independent integration and diagnostic reviews. The Step 9.2 integration
and the seven initial captures were accepted for local commit. Final
background visual validation belongs to Step 9.3. The board panel
remains a separate step.

## 18.2 Step 9.3 result — Space background visual acceptance (2026-12-09)

Claude completed the independent review with no findings, and the human
accepted Step 9. The actual Unity Playing capture at 720×1280 used the
full SafeArea. The top 1,280 rows of the texture filled the viewport at
native 1:1 sampling, with the bottom 280 rows cropped. The Regular HUD
was active at 440 Canvas units, and the fitted board cells measured 80 px.
The native crops showed clear blue and purple gem edges and subdued stars.

All 2,415 exposed gradient pixels matched the source exactly. The longest
identical-color runs were 9–10 px with dithering and 65–122 px in the
undithered control. The native star crop matched 44,159 of 44,160 pixels,
with a one-level channel difference in the remaining pixel. Keep the
single texture, top-anchored cover fit, deterministic dither, import and
render settings. Physical S23 OLED validation remains in Phase 18.5.

The temporary Game view preset and fixture key were removed. SampleScene
was clean and idle at Android/1080×1920, normal progression still read 1,
and Run In Background stayed off. Interaction Mode and idle-time
preferences were unchanged. The validation left production files
untouched and reused the accepted 823 EditMode and 477 PlayMode passes,
three expected skips and zero failures. Evidence is in
`Builds/Validation/Phase18Step2/step9_3/` (ignored). The Restart WatchList
trigger and Phase 18.5 repeated Restart verification remain in effect.

## 18.2 Step 10.2 result — Board panel integration (2026-12-11)

Claude completed the independent review with no blocking findings. The
human technically accepted and approved for commit the shared sRGB
artwork, current import settings and Linear-space rendering, including
the Compact resampling difference and measured HUD overhangs. Personal
human inspection of the captures is unconfirmed. The production generator
reproduced the approved PNG byte for byte. Source hashes, toolchain and
import details are documented in [art provenance](../Art/README.md). The
Android Editor read back 1368×1368 RGBA32, one base mip, 120 PPU and a
centered pivot. The raw texture payload is 7.14 MiB.

SampleScene adds one BoardPanel GameObject with a Transform and
SpriteRenderer under GameRoot. It uses the existing Sprite-Unlit-Default
material on the Default layer at order −10, between the gameplay
background and the gems. The checker spans eight cells and the shell
spans 8.4 cells. The camera still fits an 8.2-cell envelope. The staged
scene comparison confirmed three new YAML documents and one child
reference. Existing HUD documents matched byte for byte.

Actual Unity Playing captures cover Compact 1080×1200, Regular
1080×1920 and Tall 1080×2340, plus synthetic Tall and Regular SafeAreas
(60, 70, 940, 2170) and (120, 70, 880, 2170) at 1080×2340. The inset
HUD overhangs measure 1.71 u and 2.44 u per side respectively. Native
crops show aligned underlays, visible gem edges and continuous rounded
borders. The Compact upper shell differs from the offline preview by
1.31 RGB levels per channel on average. With the panel toggled in
Compact, the sampled HUD changed by at most two channel levels and the
sampled Menu button face matched exactly. Confirmation and Outcome
dimmed the panel and their buttons received the first raycasts.

Focused validation passed 1/1 import test and 7/7 scene tests. Full
EditMode passed 824 (823 + 1) and full PlayMode passed 479 (477 + 2),
with three expected timing skips and zero failures. The Restart
confirmation assertion passed in both relevant runs. The WatchList
issue remains open with its existing recurrence trigger.

SampleScene was left idle and clean at Android/1080×1920, with Run In
Background off. All temporary presets and the fixture key were removed,
and normal progression remained 1. The capture sheet, native crops,
measurements, test XML and implementation diff are in
`Builds/Validation/Phase18Step2/step10_2/` (ignored). Final validation
awaits the Step 10.3 review gate. Physical S23 validation remains in
Phase 18.5, and performance profiling remains in its scheduled phase.

## 18.2 Step 10.3 result — Board panel visual acceptance (2026-12-11)

Claude completed the independent review of the validation evidence with
no blocking findings, and Step 10 was technically accepted through the
coordinated decisions the human relayed. Personal human inspection of
the captures has not been explicitly confirmed. (Corrected 2026-12-11;
the original wording said the human accepted Step 10.) Keep the single
shared sRGB panel sprite, its shadow and halo, and the current import
settings. The documented asymmetric-inset HUD overhangs are accepted.
No additional sprites, mipmaps or runtime dependencies are introduced.

Codex captured a matched pair of actual Unity Playing frames at 720×1280
from one paused Level 1 session with the full SafeArea, toggling only the
live BoardPanel SpriteRenderer. The capture refused to write the second
frame unless the camera, SafeArea, HUD rect, Canvas scale, background,
moves remaining and every gem's sprite, position, scale and color matched
the first. The Regular HUD was active at 440 Canvas units with a Canvas
scale of 2/3. Cells measured 80 px, so the panel sprite rendered at 0.667
scale (912 px). The 8.4-cell shell and the Regular HUD both measured
672 px wide, spanning x = 24 to 696 px on the same centerline.

Claude's independent pixel comparison found 370,359 of 921,600 pixels
changed by the toggle, all within image rows 332–1109. The HUD and both
gameplay buttons lie outside those rows and matched exactly. Brightness
profiles across each shell edge were constant along its length, with a
one-pixel border line on the left, right and bottom and a heavier top
edge from the 2 px inner highlight. An 8× nearest-neighbor view of all
four corners showed smooth arcs of even thickness. The underlays sit
centered beneath the gems at 80 px intervals, blue and purple gem edges
stay clear, the shadow and halo remain subdued, and the panel visibly
separates the board from the starfield.

Cleanup removed the temporary preset and fixture key. The renderer
returned to enabled, normal progression read 1, and SampleScene was
clean and idle at Android/1080×1920 with Run In Background off. No
production files changed. The validation reused the accepted 824
EditMode and 479 PlayMode passes, three expected timing skips and zero
failures. Evidence is in `Builds/Validation/Phase18Step2/step10_3/`
(ignored). The Restart WatchList issue and its recurrence trigger remain
active. Physical S23 validation remains in Phase 18.5, and performance
profiling remains in Phase 19. Step 10 is closed.

## 18.2 Step 11.1 result — Confirmation and Outcome cards (2026-12-11)

For Step 11.1, Claude implemented the changes and Codex completed the
independent review with no blocking findings. The technically accepted
design decisions relayed by the human keep the
doubled shell without a third layer, equal-weight card buttons, and the
button's own Image as its face. Personal human inspection of the
captures has not been explicitly confirmed. All optional visual changes
remain deferred.

Both cards use the existing Regular HUD shell at 640×440 u, its native
height. A second Image with the same sprite is drawn under the content,
so the shell's 84–88% interior opacity becomes about 97.4–98.6%:
near-opaque, not opaque. Neither layer receives raycasts. The four
buttons keep their Button components, targets, listeners and
`Navigation.None`. Each button's own Image shows the Compact gameplay
sprites at their native 268×112 u size with Sprite Swap states. Captions
use Fredoka SemiBold 46 with the gameplay label material, 10 u above the
lip. Titles use Fredoka SemiBold 60, the message Medium 32 without
tracking, FINAL SCORE 32 with 0.12 em tracking in a 40 u box, and the
score 56. Wording, flow, sorting canvases and dimmers are unchanged. No
production C#, textures or materials were added.

Actual Unity captures before (15) and after (21) cover Restart, Leave,
Lost, Won and All Levels Complete at 1080×1200, 720×1280 and 1080×2340
with a (120, 70, 880, 2170) SafeArea. In every after frame the card lies
inside the SafeArea. Every title, message, score and caption renders on
one line at its design size, without overflow or missing glyphs. All
Levels Complete measures 545.9 of 600 u; before, it measured 604 u in
its 600 u box. A pressed frame shows the face dropping while the caption
stays still. Over the brightest gems at 1080 px, the doubled shell lets
through at most 9.5 levels, against 45.5 for a single shell. Faint gem
outlines remain visible on close inspection.

The captures' 42 corner checks are `EventSystem.RaycastAll` queries: each
found the button's own Image as the first hit. They are not touch
interactions. Actual touch behavior is covered by the existing queued
touchscreen tests for both Confirmation intents and for the Outcome
actions and Menu, which passed.

Two new tests add six PlayMode cases: one card style test and five
parameterized text cases covering titles, messages, score samples and
every button caption, including Leave, Retry and Play Again. Focused
runs passed 164/164 PlayMode tests (SceneTouchInputTests,
ConfirmationViewTests, LevelHudViewTests and SafeAreaLayoutTests),
109/109 BoardBootstrapTests including the game-flow partials, and 9/9
Fredoka EditMode tests. After the captions were added, the five text
cases passed 5/5. The Restart WatchList assertion passed in all four
confirmation touch cases; the issue and its recurrence trigger remain
active. Full suites are reserved for Step 11.3; the last accepted
baseline is 824 EditMode and 479 PlayMode passes, three expected skips
and zero failures.

Unity's save rewrote the same three unrelated documents as in Step 10.2.
With SampleScene closed, a script asserted the exact changed set and
restored them byte for byte. Each capture run removed its temporary
presets and fixture key. SampleScene was left clean and idle at
Android/1080×1920 with Run In Background off and normal progression 1.
Evidence is in `Builds/Validation/Phase18Step2/step11_1/` (ignored).
Store-listing gate: if the Phase 18 visuals make the listing materially
inaccurate, update it before the release is promoted to Closed Testing.
Commits: `f1e5431` (scene) and `987e49e` (tests).

## 18.2 Step 11.2 result — Main Menu (2026-12-12)

Claude implemented the Main Menu styling and Codex completed the
independent review with no blocking findings. The human technically
accepted the implementation and approved the local commits. Personal
human inspection of the captures is unconfirmed. Codex resumes primary
development, Claude resumes independent review, and ChatGPT continues
architectural review and coordination.

SampleScene reuses the gameplay starfield through a decorative RawImage
with the same top-anchored cover fit and raycasts disabled. The opaque
base Image continues to cover the viewport and take background touches.
The Main Menu keeps its existing Button IDs, listener wiring and
`Navigation.None`. Both buttons use the existing Regular gameplay
Sprite Swap art at 480×136 u. The Privacy Policy label is muted and the
128 u minimum touch-target assertion remains in place. Typography uses
the approved Fredoka faces and colors. The title renders at 96 u in the
full layout and at 92.15 u in the 700 u SafeArea, where its rendered
width is 603.9 u inside a 604 u box.

The ignored evidence in `Builds/Validation/Phase18Step2/step11_2/`
contains 20 before and 35 after captures across five profiles. Ordinary
Menu and Playing captures show no visible starfield shift. The complete
background-only comparison measures at most two RGB levels of difference
per channel, with no pixel exceeding that tolerance. Menu input,
modal and board behavior are covered by the focused runs. The temporary
MenuControls visibility, overlay Canvas and camera-mask changes were
restored. The verified scene diff is confined to the Main Menu. Two
Unity-generated empty name fields retain their trailing spaces.

Focused runs passed 71/71 SceneTouchInputTests and MainMenuViewTests
combined, and 109/109 BoardBootstrapTests. Step 11.2 adds five PlayMode
cases and expands the title test from one to two cases. All four
Confirmation touch cases passed. The Restart WatchList trigger remains
active. Full regression and the full-SafeArea 1080×1920 smoke pass
belong to Step 11.3. Physical touch-target assessment remains in Phase
18.3, S23 validation in Phase 18.5 and performance profiling in Phase
19. Review the store listing for accuracy before Closed Testing promotion.

Commits `9f69376` (scene) and `7877236` (tests).

## 18.2 Step 11.3 result — Remaining screens validation (2026-12-12)

Claude independently reviewed the visual and test evidence with no
blocking findings. The human communicated acceptance of that review
and technical acceptance of Step 11 through ChatGPT's review and
coordination. Personal human inspection of the Unity captures remains
unconfirmed. The final smoke pass used the actual Unity Game view at
Android/1080×1920 with the full SafeArea and reused the constrained
layout evidence from Steps 11.1 and 11.2.

The four frames show Main Menu, Playing, Restart Confirmation and
Playing after Cancel. Play, Restart and Cancel each displayed pressed
art and acted on release through normal touchscreen input simulation.
The 640×440 u card sat above a full-screen dimmer, which intercepted a
tap over a valid cell outside the card. Board selection, moves, score
and progression remained unchanged. The two Playing frames were
pixel-identical. Fredoka text fit on one line, and the button styling
and card surfaces matched the accepted presentation. Both views used
the same top-anchored starfield cover rectangle. There was no visible
shift, and the maximum difference across 17,280 exposed edge pixels
was two RGB levels per channel.

**Validation tooling observation.** Two paused capture attempts
stopped before Play release because the injected press did not reach
the UI. The first found the Game view unfocused. A foreground guard
blocked a separate launch attempt while Unity was out of focus. The
second paused attempt reproduced the symptom with focus confirmed and
recorded the Input System in its Editor update. The replacement smoke
pass succeeded with the Game view focused and Play Mode unpaused. Editor
settings stayed unchanged and Run In Background remained off. The
evidence is preserved in `unfocused-attempt/`, `focused-paused-attempt/`,
`foreground-guard.json` and `focused-paused-input.json` under the step
folder. Any common cause with the Restart or Input System WatchList
issues remains unconfirmed.

**Final regression.** Both full suites ran once at Android/1080×1920.
EditMode passed 824 and PlayMode passed 491, with zero failures and three
expected PlayMode frame-rate timing skips at 30, 60 and 120 fps. The
twelve net additions since Step 10 are six Step 11.1 cases (one modal
card styling case and five modal text cases) and six Step 11.2 cases
(three button-layout cases, two starfield cases and one net case from
expanding the title test). Both Restart parameter cases passed. The
[WatchList](../KnownIssues/WatchList.md) remains open with the existing
recurrence trigger and proposed comparison against `ba282de`.

**Touch-target interpretation.** At the recorded S23 logical density
of 480 dpi and Canvas scale 1, the 136 u menu button height corresponds
to about 45.3 dp (136 × 160 ÷ 480). Android's 48 dp recommendation is
higher. The existing 128 u Privacy Policy assertion remains the
project's layout floor. Physical accessibility assessment remains in
Phase 18.3 and physical S23 verification in Phase 18.5.

Cleanup verified SampleScene clean and idle at Android/1080×1920, with
the original Game view preset and no temporary presets. The fixture key
and virtual touchscreen were absent, normal progression remained 1,
and the Console contained no errors. The captures, runtime trace,
pixel comparison, test XML, case delta and cleanup readbacks are in
`Builds/Validation/Phase18Step2/step11_3/` (ignored). Step 11 is closed.

## 18.2 Step 12 result — Phase 18.2 closeout (2026-12-12)

Phase 18.2 technical implementation and Editor validation are complete.
Step 11.3 supplies the final reviewed Editor evidence. Physical-device
and release validation remain pending. This closeout is ready for
independent documentation review before a separately authorized push.

### Delivered presentation

- Fredoka Medium and SemiBold unify the HUD, gameplay buttons, Confirmation,
  Outcome and Main Menu. The cards and Main Menu reuse existing art and
  preserve their control bindings, hit areas and input semantics.
- Compact, Regular and Tall fit the SafeArea using one width-and-height
  selector. All three views stay synchronized with the session and catalog.
  Compact can scale its content on narrow profiles. Gameplay button art and
  typography follow the selected tier, with built-in Sprite Swap states.
- The single deterministic starfield uses a top-anchored cover fit independent
  of HUD tiers and SafeAreas. The Menu reuses it while retaining its opaque
  coverage. The single world-space board panel sits behind the gems with an
  8.4-cell shell and aligned 8-cell checker. Both decorations are isolated
  from picking. The 8.2-cell camera fitting envelope, centered board, fitted
  cell sizes, game rules, navigation, modal behavior and progression are
  preserved. The measured asymmetric HUD/panel overhangs remain accepted.

[Art provenance](../Art/README.md) records the approved design sources, hashes,
generation commands and import settings for the deterministic HUD and button
sprites, dithered background and sRGB board panel. It also records the pinned
Fredoka sources, static TMP atlases and OFL distribution check for 18.5.

### Accepted evidence

The final Android/1080×1920 suites ran once each, with **824 EditMode passes,
491 PlayMode passes, three expected timing skips at 30, 60 and 120 fps, and
zero failures**. `Builds/Validation/Phase18Step2/step11_3/` holds `full-edit.xml`,
`full-play.xml`, the case delta, actual smoke captures and cleanup evidence.
The same ignored evidence tree holds the tier matrices (`step5_6/`, `step6_4/`,
`step7_4/`), button validation (`step8_3/`), background (`step9_2/`, `step9_3/`),
board panel (`step10_2/`, `step10_3/`) and remaining-screen captures
(`step11_1/`, `step11_2/`). These establish Editor coverage, including
simulated SafeAreas. Device coverage remains pending.

### Open work and approval gates

- **18.3:** Non-color gem identification and color-vision accessibility on
  the board and HUD, selection tint, special-gem glow and physical touch-target
  assessment. Retain the 128 u Privacy Policy layout floor and track the
  current 136 u menu buttons for physical assessment.
- **18.4:** Original procedural sound effects and persistent mute, subject to
  the audio design gate and applicable privacy-policy and Data safety review.
  Haptics remain deferred.
- **18.5:** Physical S23 OLED gradient and starfield checks, board-panel and
  small-screen readability, live button transitions, touch-target checks and
  at least ten deliberate Restart–Cancel cycles. The existing batch still
  requires the approved build, guarded Internal in-place update with save
  verification, separate Closed Testing promotion approval, and the LG G7
  Closed-track route. Review store listing accuracy and update materially
  inaccurate assets before Closed Testing promotion.
- **WatchList:** All [existing entries](../KnownIssues/WatchList.md) remain in
  effect. If the same Restart confirmation assertion fails again, stop further
  validation and implementation, preserve the evidence and propose the
  controlled comparison against `ba282de` before proceeding.
- **Phase 19:** Keep the scheduled real-device performance and stability
  profiling. Phase 18.2 completes Editor presentation validation.

### 18.3.2c — Orbital Energy board and HUD integration (2026-12-12)

**Status.** Claude completed independent review of the implementation
against `e1730ae` with no blocking findings. Phase 18.3.2c is technically
accepted. Personal human matching and visual acceptance remain unconfirmed.
The [derived artwork](../Art/README.md) bakes one celestial mark into
each normal gem, keeping it attached during overlap, movement and fading.

**Scope.** Unity replaced 14 sprite GUIDs and kept fileID 21300000. Six
are in `Tile.prefab`, six in SampleScene's LevelHudView and one initial
Red GoalIcon in each of `RegularHud.prefab` and `TallHud.prefab`. Unity
rewrote two TMP color caches and the Regular HUD overrides. With the
scene closed, restore checks limited those changes to documents 368854570,
632043135 and 1158496947. All other bytes outside the 14 GUIDs match the
baseline across all four files. No runtime code, extra renderers, materials,
original or special artwork, Compact prefab or collider changes.

**Matched Editor readings.** Level 1, seed 42, full 1080×1920 SafeArea,
Regular HUD, same board and camera, idle and unselected. Five settled
readings per version each showed 88 draw calls, 20 SetPass calls, 65 SRP
Batcher draws and 65 enabled SpriteRenderers. Tile materials, shaders,
sorting and renderer settings matched. Unity 6000.5.10f1 lacks the public
`UnityStats.batches` property. The internal aggregate returned zero despite
active rendering. Dynamic, static and instanced batch counters separately
read zero on both sides. Total batches remain unverified. The available
counters showed no discrepancy requiring the Frame Debugger.

**Texture use.** Recursive scene dependencies stayed at 105 paths. Normal
gem dependencies went from six to zero and Orbital from zero to six.
Live checks covered all 64 tiles and all six goals across three views,
including inactive views. Both RGBA32
sets require about 8 MiB each at full mip resolution. The Editor used Very
Low, mip limit 1 (256 px top level). Android defaults to Medium, limit 0
(512 px). Import settings and dependencies support equal texture storage
at equal mip levels. Packaged content and actual device residency remain
unverified until release checks and Phase 19 profiling respectively.

**Visual evidence.** The 17 Editor frames include the reference pair,
Regular 720×1280, synthetic Tall (88,30,904,1860), six Compact goals at
(268,0,544,1920) and seven controlled Play Mode animation or transition
frames. At 47.07 px the ring and secondary glint remain visible but small.
The open crescent, star versus twin glints and planet versus comet were
distinguishable on technical inspection. Native crops include grayscale,
protan, deutan and tritan simulations. Swap centers coincided without
symbol crossover. Shrink and fade, fall, refill, all five special types
and Empty showed no leftover marks. WispFlight retained its Wisp artwork
and order 1. These are Editor observations, with S23 checks due in 18.5.

**Validation.** The six TilePrefabTests paths changed without removing
cases. SceneTouchInputTests owns the existing real scene and tier fixtures,
so one new test there checks shared Sprite identity across all six types,
three tiers and active and inactive HUDs. It sets tile and HUD state
directly. Existing real-move tests cover gameplay and HUD updates.
FindFlyer is unchanged. Focused EditMode passed 63/63 and PlayMode 442/442.

**Accepted full baseline.** Both full suites ran once with zero failures.
EditMode passed 830/830 (824 + 6 imports from 18.3.2b + 0 here).
PlayMode passed 492/495 (491 + 1 here) with the three expected timing
skips at 30, 60 and 120 fps. Both Restart cases passed in both PlayMode runs.
All [WatchList](../KnownIssues/WatchList.md) entries remain open as before.
If the Restart assertion recurs, stop, preserve evidence and propose the
controlled comparison against `ba282de`.

**Cleanup and rollback.** Android/1080×1920 restored, SampleScene clean
and idle, Run In Background off, normal progression 1. Fixture keys and
the temporary preset were removed. Interaction mode and idle time retained
their original values. Evidence, XML, exact diffs and cleanup readback
are in `Builds/Validation/Phase18_3/step18_3_2c/` (ignored). To roll back,
reverse the 14 references and associated test changes together, retaining
the imported assets. Selection tint remains in 18.3.3. Keep the existing
640 u card overhang of 48 u per side at synthetic width 544 separate from
18.3.4 touch padding, collider clearance and queued-touch isolation checks.
Review store screenshots for accuracy before Closed Testing promotion.

### 18.3.3 — Selection tint (2026-12-13)

Claude independently reviewed the implementation with no blocking findings.
The decision after review was to retain the 13% tint. ChatGPT inspected the
uploaded ZIP, native review sheet and 720×1280 gameplay frame and independently
verified the 60 manifest entries, both generated PNGs, comparison metrics
and focused XML results. Personal human visual acceptance and Orbital
matching remain unconfirmed.

**Artwork and import.** Two independent runs of the [generator](../Art/GenerateSelectionUnderlay.py)
produced identical PNGs. An independent pixel check covered all 14,400
pixels. The 120×120 px canvas contains a 112×112 px rounded rectangle,
4 px inset, 22 px radius, 4×4 antialiasing and #C8D7FF at 33/255 alpha.
See [art provenance](../Art/README.md) for hashes and reproduction.
Android import readback confirmed Sprite Single, Full Rect, centered pivot
(60,60), 120 PPU, sRGB, Alpha Is Transparency, Bilinear, Clamp, NPOT None
and uncompressed RGBA32 at a 128 px maximum. Mipmaps, CPU readback and
fallback physics shapes are off.

**Integration.** The original gem and white brackets use Sprite-Lit-Default
at orders 0 and +1. A guard caught the initial material assumption before
saving. The underlay shares the board panel's Sprite-Unlit-Default at −1,
above the panel at −10. Future colored 2D lighting will not affect this
unlit tint. The prefab adds only one child link and three serialized objects.
The existing inactive SelectionHighlight parent controls both visuals.
No runtime code, glow, selection state or Wisp helper changes.

**Four Editor frames.** Regular 720×1280 brackets alone and tint enabled
differed at 5,068 pixels, all in the selected cell. Of those, 1,838 changed
by more than eight RGB levels. Peak channel change was 69, or six within
the central 16 px radius. Claude sampled a dark pixel changing from
(17,21,55) to (80,86,111). Blending in linear light and converting back to
sRGB predicts about (80,87,112). Mixing encoded sRGB values directly gives
about (41,46,81), understating the visible effect. Compact at 544 u safe
width showed continuous corners at 54.63 px per cell. Regular 1080×1920
showed selected and unselected Nova views side by side. White brackets
remained distinct from Nova's gold details.

**Focused validation.** EditMode 17/17 and PlayMode 142/142 passed,
including both Restart cases. Existing assertions were extended and the
recursive component count changed from six to eight. After review the
existing import test also pinned the PNG SHA-256. Only SelectionHighlightTests
ran again (5/5 passed, zero net new cases). Full regression remains scheduled
for 18.3.5 against 830 EditMode passes, 492 PlayMode passes, three expected
timing skips and zero failures. All WatchList entries remain active. A
repeat of the documented Restart assertion requires stopping, preserving
evidence and proposing the controlled comparison against `ba282de`.

**Cleanup.** A transient MCP WebSocket warning cleared after reload.
The completed PlayMode job's JSON was saved in chunks after a Windows
command-length error. No PlayMode rerun was needed. The fixture restored
the live renderer, both Nova views and full SafeArea. Its one preset and
isolated key were removed. SampleScene was clean and idle at Android
1080×1920, Very Low, mip limit 1, progression 1, Run In Background off.
Interaction mode and idle time stayed at 1 and 0. Evidence is under
`Builds/Validation/Phase18_3/step18_3_3/` with the later targeted XML
in `hash-check/hash.xml` (ignored).

**Phase 19.** Profile the shared 56.25 KiB texture, inactive GameObject,
Transform and SpriteRenderer per tile, refill creation and destruction,
and rendering with zero or one visible underlay.

### 18.3.4 — Touch targets (2026-12-14)

Claude completed the independent implementation review with no blocking
findings. Phase 18.3.4 is technically accepted. The review confirmed the
tier calculation, six serialized properties, collider separation and
queued-touch isolation. The 26.24 px Compact clearance remains a physical
usability observation for 18.5.

The user confirmed the Orbital Energy matching exercise and personally
accepted the 13% selection tint, as relayed in the review handoff.
Personal inspection of the 18.3.2c in-game board, goal and motion captures
remains pending.

`GameplayButtonRowView` sets a 144 u minimum using the existing tier
button heights and applies `Graphic.raycastPadding` to the Surface Images
at every tier change. Compact expands by 16 u on each vertical side,
Regular by 4 u and Tall by 0 u. Main Menu Play and Privacy Policy each
expand by 4 u per side. Both Confirmation and both Outcome buttons expand
by 16 u per side. Horizontal padding is zero. The saved scene has exactly
six Image property changes. Editor-generated TMP color cache, light
provider cache and HUD prefab override changes were restored byte for byte.
Visible geometry, button references and collider geometry are identical.

The geometry test projected all 64 actual cell colliders for each layout.
The closest measured clearance was 26.24 px on Compact 1080×1200.
The fitted 544 u Compact buttons measured 220×144 px at Canvas scale 1.
Regular 720×1280 measured 96 px of target height and 93.33 px of collider
clearance. Actual EventSystem probes hit inside the target boundaries and
missed beyond them. Modal controls intercepted input while the board was
gated. The 640 u card overflow at synthetic 544 u SafeArea is a separate
existing limitation. The 128 u Privacy Policy minimum assertion is intact.
At the recorded S23 logical density of 480 dpi and Canvas scale 1, 144 u
corresponds to approximately 48 dp. Physical touch validation is due in
18.5.

One focused PlayMode run passed 329/329 with zero skips and failures.
It included five new scene cases for geometry, gameplay, Main Menu,
Confirmation and Outcome. Queued touches checked release cancellation,
single actions, selection, saved progression and board-state preservation.
The existing outcome setup helper now counts remaining levels so the
Continue-to-Play-Again fixture can start partway through the catalog.
Both documented Restart cases passed. All WatchList entries stay active.
If that Restart confirmation assertion recurs, stop, preserve evidence and
propose the controlled comparison against `ba282de`.
The last accepted full baseline stays at 830 EditMode passes, 492 PlayMode
passes and three expected timing skips. The next full run is reserved for
18.3.5 and should include five added PlayMode cases.

The ignored evidence directory `Builds/Validation/Phase18_3/step18_3_4/`
holds the exact diff, XML, screen-space measurements, three Unity frames
and offline overlays for Compact, Regular at 720 px and Confirmation.
Two temporary Game view presets and the isolated progression fixture were
removed. Android/1080×1920, existing quality and MCP settings, progression
1 and idle, clean SampleScene were verified. Run In Background stayed off.
Physical S23 validation remains in 18.5 and device profiling in Phase 19.
Store screenshots still require an accuracy review before Closed Testing
promotion.

### 18.3.5 — Accessibility closeout (2026-12-14)

Claude completed the independent final review with no blocking findings.
Phase 18.3 is technically accepted. The review handoff confirms the
Orbital Energy matching exercise and personal acceptance of the 13%
selection tint. Personal review of the specific 18.3.2c gameplay, goal
and motion captures remains pending.

- **Gem identity.** Six precomposited Orbital Energy sprites give normal
  gems and goal icons a shared non-color cue across all three HUD tiers.
  The 47.07 px Compact goal comparisons cover normal, grayscale and
  simulated protan, deutan and tritan vision. Motion samples cover swaps,
  clearing, falls, refill and special effects. Precompositing keeps each
  mark attached to its gem without additional renderers or sorting groups.
- **Rendering and texture cost.** The matched idle Editor comparison
  stayed at 88 draw calls, 20 SetPass calls, 65 SRP Batcher draws and 65
  active SpriteRenderers. Total batches could not be measured. Recursive
  scene dependencies replaced six original gem textures with six derived
  textures. Both RGBA32 sets are approximately 8 MiB at full mip resolution.
  Editor Very Low uses mip limit 1. Android defaults to Medium with limit
  0. Packaged texture content and device residency remain unverified.
- **Selection.** The existing white brackets and the approved 13% unlit
  underlay share the same selection state. One 56.25 KiB raw texture is
  shared. Each tile adds one GameObject, Transform and SpriteRenderer,
  with at most one underlay visible. The matched images showed zero
  changed pixels outside the selected cell. Phase 19 retains tile creation
  and destruction, inactive-component memory and rendering profiling.
- **Touch targets.** Tier-derived gameplay padding and fixed Menu and
  modal padding reach 144 u in supported profiles. Actual raycasts and
  queued touches verified target boundaries, single actions on release,
  cancellation and board isolation. All 64 board colliders were clear of
  the expanded gameplay controls in each tested layout. Keep the
  26.24 px short Compact clearance for physical usability checks in 18.5
  and the 640 u modal-card overflow at synthetic 544 u as a separate
  existing limitation. Preserve the 128 u Privacy Policy minimum.

**Official full regression baseline.** Each suite ran once against
`9d1f2ca` at Android/1080×1920. EditMode passed 830/830 and PlayMode
passed 497/500, for 1,327 successful tests and zero failures. The three
explicit timing skips are 30, 60 and 120 fps. The five added PlayMode cases
are the touch-target tests. Both documented Restart cases passed. All
WatchList entries remain active. If the Restart assertion recurs, stop
immediately, preserve the first failure and propose the controlled
comparison against `ba282de`.

**Evidence and cleanup.** All 24 manifest hashes were verified under
`Builds/Validation/Phase18_3/step18_3_5/` (ignored), including the full XML
files, coverage map, Console logs and final readback. Existing captures
covered the Editor criteria. Final SampleScene was clean and idle at
Android/1080×1920, Very Low quality, progression 1, Run In Background
off and the existing MCP preferences. The Game view had zero custom
presets. Phase 18.5 retains physical touch and rendering validation.
Check store-listing accuracy before Closed Testing promotion.

### 18.4 — Audio and Settings closeout (2026-12-17)

Decision: **AUDIO ONLY with a persistent mute**; haptics remain deferred.
Codex implemented 18.4.1–18.4.3 and Claude reviewed independently. From
2026-12-17 Claude is the developer and Codex the reviewer. Claude ran the
final 18.4.3 validation and this closeout.

- **Sound assets (18.4.1).** Sixteen original 48 kHz mono 16-bit WAVs in
  `Assets/Audio/Sfx/`, exported from a reproducible generator. The
  generator, selected-only exporter, README and `selected.sha256` are in
  `Docs/Audio/`. Human selections: Beam, Wisp, Nova and Spectrum Core
  candidate A; normal Clear; revised Create, Victory and Defeat; the soft
  button tick; and the carried-over Select, Swap, Rollback and
  Cascade 1–4. Import settings: PCM, Decompress On Load, Preserve Sample
  Rate, Preload on, Force To Mono off, Load In Background off, no Android
  override. `SfxImportTests` locks hashes, importer settings, format,
  length and peaks. Commits `534113e`, `aed0e6b`, `8801f7a`.
- **Playback policy (18.4.2).** `GameSoundEffects` owns two fixed 2D
  AudioSources: Special at 0.78 and Shared at 0.65. A new cue stops the
  previous one on the same source and plays from the start, with no
  PlayOneShot and no runtime pitch change. Cascade pitches (+2, +4, +5,
  +7 semitones) are baked into separate files and capped at Cascade 4.
  Outcome stingers and accepted navigation stop both sources first. The
  worst-case combined peak is about 0.592 FS (limit 0.80), and the DSP
  buffer stays at 1024. Cues come only from Presentation (input,
  resolution runner, the special-activation timing callback and game
  flow). Core is unchanged. Tail truncation is accepted for the testing
  release, for example Spectrum Core's chord cut short by a following
  Nova. Commits `7085419`, `0988a66`, `ef81974`, `b6ee222`, `15d43b5`.
- **Mute and Settings (18.4.3).** `SoundPreference` persists one integer,
  `Match3.SoundMuted.v1`, written only when it changes. Mute sets
  `AudioListener.volume` to 0. One shared `SettingsView` opens from the
  Main Menu (Sound and Close; the menu content is hidden) and from
  gameplay (Sound, Main Menu and Resume; the dimmed board and HUD stay
  visible). The gameplay row is **Settings | Restart**. Restart keeps its
  position, touch target and direct confirmation route. Main Menu in
  Settings hands off to the existing Leave confirmation, and Cancel
  returns to Playing. Requests are refused while a move resolves.
  Captions use Title Case. Commit `307dafe`.
- **Approved scope exception.** The 18.4 plan says "Do not create a
  general settings system". The human approved one shared panel that
  holds only the sound toggle and navigation. No settings framework or
  other preference was added.
- **Listening.** The human gave general positive feedback on the Editor
  audio and accepted the two-source tail-truncation trade-off for
  testing. The detailed scenarios were **not personally verified**. They
  are deferred to 18.5 physical validation and Closed Testing feedback:
  - cue recognition and impact;
  - tail truncation in fast special chains;
  - clicks on replacement;
  - cascade fatigue;
  - Next during Victory;
  - speaker and headphones;
  - whether S23 silent or vibrate mode mutes Unity's media stream;
  - mute persistence across a real relaunch.
- **Completed validation.** Focused EditMode and PlayMode only; no full
  regression ran in 18.4.
  - EditMode: the 17 audio-import cases (`SfxImportTests`, 17/17) and the
    4 sound-preference cases (`SoundPreferenceTests`, 4/4) passed.
  - PlayMode: the audio driver (`GameSoundEffectsTests`) passed 13/13 and
    Slice 3 passed 358/358.
  - The final 18.4.3 PlayMode run passed 262/262 with zero skips:
    BoardBootstrapTests including GameFlow 113, LevelHudViewTests 65,
    MainMenuViewTests 8 and SceneTouchInputTests 76. It started at
    2026-12-17 10:16:51Z, after the latest compile. All six Settings cases
    and all four Restart cases passed.
  - Evidence is under `Builds/Validation/Phase18_4/` (ignored).
- **WatchList.** Commit `9108beb` adds a dated observation. The first
  18.4.3 implementation run failed
  `Seed93Swipes_RecoveryFinishesInsideTheLockedProductionCallback` with an
  Input System `ArgumentNullException: statePtr`. It passed in the next
  run and did not recur in the final run. The root cause is unconfirmed.
  The Restart trigger did not fire.
- **Privacy.** Commit `7ab5f28` revises the game-repo policy template with
  a version-aware sound-setting disclosure and no longer describes the
  app-data reset as permanent. It also records the provisional Data
  safety reassessment in `Docs/Release/RELEASE_LEDGER.md`. The website
  copy was published separately and verified live on 2026-12-17
  (website commit `4bb226a`; ledger commit `26e0f70`). See 18.5 Step 1.

**Projected 18.5 totals (at 18.4 closeout; confirmed in 18.5 Step 1).**
The official baseline was then
830 EditMode passes and 497/500 PlayMode, with three timing skips and
zero failures. Projected: **851 EditMode** (+17 import, +4 preference)
and **523 PlayMode** (+13 driver, +7 Slice 3, +6 Settings), with three
expected skips and zero failures. The mandatory Restart WatchList trigger
against `ba282de` remains.

**Remaining before release** (superseded by the 18.5 Step 1 list).
1. Done 2026-12-17: the website policy was published and verified live
   against the approved source.
2. Phase 18.5: full regression (done in Step 1) and the Editor
   simulation matrix.
3. Code-5 artifact checks: manifest and permissions against code 4,
   backup configuration and rules, SDKs and service settings, analytics
   and crash reporting, and the Play protection/telemetry readback. Record
   an absent control as "not shown — state unverified".
4. The physical audio and touch checks above, plus the existing 18.5
   items.
5. The store-listing accuracy check before Closed Testing promotion.

### 18.5 Step 1 — Website publication and full regression (2026-12-17)

Claude performed this step as the developer. The human accepted the
results. Codex's independent review is deferred until Codex is
available again.

**Website publication.** With separate human authorization, website
commit `4bb226a` (only `public/galaxplode/privacy.html`, effective
December 17, 2026) was pushed as a fast-forward at 11:48:45Z. At
11:49:47Z the live page returned HTTP 200 with no redirect: 7,466 bytes,
SHA-256 `1452e88ecfc71688cc88dd6316b72e6f65b6b9ed68bf7f35b53b51c6158553d8`,
byte-identical to the committed file. All ten content checks passed.
Ledger commit `26e0f70` records the publication. The Data safety
reassessment remains provisional until the human verifies it in Play
Console.

**Official full regression baseline.** Each suite ran once, without
reruns, against `26e0f70` at Android/1080×1920, EditMode first.

| Suite | Window (UTC) | Total | Passed | Failed | Skipped |
|---|---|---:|---:|---:|---:|
| EditMode | 12:02:01–12:02:11 | 851 | 851 | 0 | 0 |
| PlayMode | 12:02:35–12:04:35 | 526 | 523 | 0 | 3 |

That is 1,374 successful tests with zero failures. The three skips are
the expected `[Explicit]` cases in `FrameRateTimingTests`:

- `Animations_AtReal30Fps` and `Animations_AtReal60Fps`: "Real-time
  hardware-dependent validation; select this test explicitly."
- `Animations_AtReal120Fps`: "Requires an Editor/display that can
  actually deliver 120 fps."

**Case reconciliation.** Full test names and their multiplicities were
compared with the 18.3.5 XML files, whose hashes match the 18.3.5
manifest.

- EditMode: the 830 baseline cases have 827 unique names. Three
  `BoardPlayabilityTests` methods each have two `[TestCase]` rows with
  different `string[]` boards, which NUnit names identically as
  `System.String[]`: `HasAnyLegalMove_SpecialWithoutAnOccupiedNeighbour_ReturnsFalse`,
  `HasAnyLegalMove_NarrowBoards_CheckBothNeighbourDirections(…, True)`
  and `HasAnyLegalMove_LeavesTheInputBoardUnchanged`. Both runs contain
  the same pairs with the same NUnit IDs. All 830 baseline cases are
  present and pass. The only additions are 17 `SfxImportTests` and 4
  `SoundPreferenceTests`: 830 + 21 = 851 cases, or 848 unique names.
- PlayMode: every name is unique, and 500 − 1 + 27 = 526. The one
  removed name is the deliberate 18.4.3 rename of
  `OutcomeRestartAndMenuClicks_…` to `OutcomeRestartMenuAndSettingsClicks_…`.
  The other 26 additions are 13 `GameSoundEffectsTests`, 7 Slice 3
  cases and 6 Settings cases.

**Restart WatchList.** `GameplayConfirmation_…(Restart, False/True)`
passed at positions 461–462 of 526, and
`Restart_HeldAcrossTierSwitch_…(False/True)` at 495–496. The trigger
did not fire. The mandatory comparison against `ba282de` remains in
force if the assertion recurs.

**Input System.** The PlayMode XML and both Editor log slices contain no
`statePtr`, `KEYS`/`TSCR`, `Cached unprocessed value`, `PlayModeRunTask`
or `NullReferenceException`. All WatchList entries remain open.

**Console.** EditMode showed only MCP and Test Framework messages,
including the MCP WebSocket warning also present in the baseline.
PlayMode had 59 entries:

- 10 "no audio listeners" warnings, the same count as the accepted
  Slice 3 run;
- 2 expected `GameSoundEffects` configuration exceptions
  (`LogAssert.Expect`);
- 9 `SafeAreaLayout` exceptions and 2 camera-fit warnings, identical to
  18.3.5;
- 31 diagnostic geometry lines, including the 26.2439 px Compact
  clearance at 1080×1200;
- MCP and Test Framework messages;
- one FMOD error, recorded below.

**Environment observation: FMOD output device.** Unity logged once:
`FMOD failed to switch back to normal output ... : "Error initializing output device. " (60)`.
It appeared as the PlayMode test job entered Play Mode, before the first
test, and is the only FMOD entry in the session log. No test failed.
After the run Unity reported 48 kHz stereo output. The human was
operating the workstation through a remote session at the time. The
root cause is unconfirmed, and remote access is not established as the
cause. The automated audio tests verify requested playback, not audible
output, so they are not audible playback acceptance. No audio code, DSP
setting, AudioSource, Windows audio or Unity setting was changed to
investigate. Reconsider a WatchList entry if the error recurs or
physical audio validation finds a problem.

**Preflight and cleanup.** The Editor readbacks before and after the
runs match: Android, 1080×1920 Game view, Very Low quality with mip
limit 1, Run In Background off, DSP buffer 1024, the interaction mode
restored by the MCP runner, no sound preference key (default On),
listener volume 1, progression 1, and SampleScene as the only open scene,
clean and idle. All compiled assemblies were newer than their sources.
The only Editor change was clearing the Console before each suite.
HEAD was `26e0f70`, clean, nine commits ahead of `origin/main` at
`0988a66`.

**Evidence.** `Builds/Validation/Phase18_5/step1_full_regression/`
(ignored) holds `EditMode.xml` (`c8bb59b3…`), `PlayMode.xml`
(`a0d0672c…`), Editor log slices taken from recorded offsets, Console
records, `Preflight.json`, `Postflight.json` and `SHA256SUMS.txt`
(10 files, verified). `reconciliation/` holds the comparison script,
its outputs and their own hashes.

**Remaining before release** (supersedes the 18.4 list).

1. Editor simulation matrix limited to the surfaces 18.4 changed,
   reusing the accepted earlier captures (separate approval).
2. Push the game repository (separate approval).
3. Code-5 candidate: version approval with human confirmation that the
   code is unused; human-loaded keystore build with `subtarget = Generic`;
   AAB checks against code 4 (manifest, permissions, backup rules,
   16 KB alignment, SDKs and services, Fredoka font distribution); the
   Data safety readback.
4. S23 progression record, Internal upload and rollout, then the
   physical audio and touch checks above.
5. Store-listing accuracy before Closed promotion, the LG G7 route after
   promotion, and `PHASE18_SUMMARY.md`.

### 18.5 Step 3 — Twenty-level content and difficulty balance (2026-12-17)

Claude implemented this step as the developer. The human approved and
froze the catalog. Codex's review is deferred.

**Repository and Step 2.** With separate authorization, the ten accepted
commits were pushed as a fast-forward (`0988a66..e9b2cf5`). A fresh fetch
confirmed GitHub `main` at `e9b2cf5`. The Step 2 Editor matrix (sets A–C)
ran the same day: 16 captures and 455 geometry checks with no failures,
and the Editor was restored. Evidence is in
`Builds/Validation/Phase18_5/step2_editor_matrix/` (ignored). Human review
of those captures is outstanding. The live Settings tap-through (Set D)
moves to device validation.

**Tester feedback and diagnosis.** Early testers reported that the game
was too short and too difficult. A scratch simulator compiled the
unchanged Core with the game's session seeding, resolution loop and
dead-board recovery, and played every level with three bot policies:

- Expert: the best visible move;
- Casual: a random move that collects the goal colour;
- Novice: any random legal move.

It shows that a level's seed fixes the colour order of every refill, on
every attempt. Code-4 Level 2 (seed 17) gives Green only 11.3% of its
first 150 refills; Level 1 (seed 42) gives Red 26.7%. The Casual model won
code-4 Level 2 31% and Level 3 43% of the time on the first attempt,
against 100% for Level 1 and 97% for Level 6. **All win rates here are
simulated model results, not measured human win rates.** Move limits
alone do not set difficulty.

**Decision.** The game now has twenty levels, set in data only. New
levels are appended; Levels 1–6 keep their positions, seeds and goal
colours.

- Level 1 and Level 6 are unchanged; Levels 2–5 are easier.
- Levels 6, 10, 14 and 18 are easier recovery levels.
- The 14 new seeds were screened for an even goal supply (15.3–18.7%) and
  for distinct openings.
- The catalog is frozen. No new mechanics were added, and the refill-seed
  policy is unchanged (`Docs/KnownIssues/RefillSeedReuse.md` now records
  that the balance depends on it).

| Level | Goal | Seed | Moves | Target | Code 4 | Simulated Casual win |
|---:|---|---:|---:|---:|---|---:|
| 1 | Red | 42 | 20 | 25 | unchanged | 100% |
| 2 | Green | 17 | 28 | 18 | 22 / 22 | 95.5% |
| 3 | Blue | 73 | 28 | 21 | 24 / 25 | 94.1% |
| 4 | Yellow | 111 | 28 | 22 | 26 / 24 | 92.1% |
| 5 | Purple | 202 | 28 | 27 | 24 / 28 | 90.2% |
| 6 | Orange | 314 | 26 | 30 | unchanged | 96.5% |
| 7 | Blue | 478 | 26 | 24 | new | 92.3% |
| 8 | Red | 442 | 28 | 29 | new | 92.0% |
| 9 | Orange | 482 | 28 | 28 | new | 90.7% |
| 10 | Green | 410 | 24 | 24 | new | 93.7% |
| 11 | Yellow | 423 | 30 | 31 | new | 88.2% |
| 12 | Purple | 424 | 26 | 26 | new | 84.0% |
| 13 | Orange | 421 | 30 | 30 | new | 81.3% |
| 14 | Yellow | 435 | 24 | 26 | new | 90.1% |
| 15 | Red | 476 | 28 | 29 | new | 81.3% |
| 16 | Blue | 481 | 30 | 33 | new | 80.2% |
| 17 | Purple | 448 | 28 | 32 | new | 75.0% |
| 18 | Green | 432 | 24 | 26 | new | 79.4% |
| 19 | Red | 400 | 28 | 31 | new | 75.9% |
| 20 | Purple | 429 | 30 | 35 | new | 70.0% |

**Simulated results.**

- Expert wins at least 98.0% of first attempts on every level. Novice
  ranges from 29.8% (Level 20) to 100%.
- Colours: Red and Purple four levels each, the others three.
- The Casual campaign takes 401 successful moves (108 for code 4) and
  about 484 expected moves including retries (209).
- The highest simulated end-of-level score is 25,400.
- Level 20 is accepted for Closed Testing; real player feedback, not
  another tuning round, will judge it.

**Simulation method and limitations.**

- 2,000 plays per level per model, with bot seeds 1000–2999.
- The seed-93 cross-check reproduces the `BoardBootstrapTests` fixture
  exactly.
- The bots don't plan ahead or learn a level between retries, and a retry
  replays the same opening and refill order.
- Evidence: `Builds/Validation/Phase18_5/step3_level_balance/` (ignored).
  It holds the source, policies, seeds, results and a README; its
  `SHA256SUMS.txt` lists 21 files, all verified. Key hashes:
  - `final20.tsv.gz`: `20ff8f57…`
  - `final20-summary.txt`: `7f03c388…`
  - `Sim.cs`: `17db1fe6…`

**Progression: one-time reset (human decision, 2026-12-18).** Every
existing player is a pre-production tester, and code 5 is a substantially
redesigned, expanded and rebalanced campaign. Before committing, the human
therefore approved a one-time progression reset for the code 4 → code 5
update. It replaces the carry-over first approved for this step. All
future releases must preserve progression.

- Code 5 saves progress under `Match3.Progression.v2`
  (`ProgressionStore.DefaultKey`). The value means the same as before:
  the next level index, or the level count after the final level.
- Code 4's `Match3.Progression.v1` is never read, migrated or deleted, so
  it stays on the device, unused. There is no `DeleteAll`, and the sound
  preference and other keys are untouched.
- A player without a v2 save sees Play and starts at Level 1 / 20,
  whatever v1 holds. A v2 save loads normally and persists across launches
  and in-place updates; v1 cannot override it.
- The key is not tied to the app version or version code. v2 remains the
  campaign key for future releases. Appending levels keeps every saved
  index valid: a v2 save of 20 continues at Level 21 when the catalog
  grows.
- All Levels Complete follows Level 20. Play Again starts Level 1 and keeps
  the save at 20.
- HUD values stay within the tested worst cases: at most 30 moves, a
  target of 35, "20 / 20" and a score of 25,400.
  - "2" is the widest digit in both Fredoka weights, which have no kerning
    pairs, so the tested "22" covers every two-digit value.
  - The score has been tested with six digits.
- The privacy policy remains accurate. It describes one local progression
  number used for Continue and Play Again, never uploaded, and kept until
  app data is cleared. On updated devices an unused code-4 number also
  remains, within the same data type, purpose and retention. No policy
  change is proposed.

**Implementation** (committed in `59e0910`, documented in `c703e64`; see
Step 4 for its full regression).

- `ProgressionStore.cs` (the only production C# change): `DefaultKey`
  changes from `Match3.Progression.v1` to `Match3.Progression.v2`, with a
  comment recording the decision.
- `InitialLevelCatalog.asset`: values for Levels 2–5 changed and 14
  entries appended. The GUID is unchanged, so the scene is not modified.
- `LevelCatalogTests`: the production test, renamed to
  `ProductionCatalog_HasTheApprovedTwentyLevels_AndKeepsTheCodeFourIdentities`,
  checks:
  - all 20 exact values and the code-4 identities of Levels 1–6;
  - 20 distinct seeds and the 4/3/3/3/4/3 colour distribution;
  - that every entry is accepted by `LevelProgress` and stays two digits.

  The out-of-range case moves from 6 to 20.
- `CatalogLevelSessionTests`: covers levels 0–19.
- `ProgressionStoreTests`: adds
  `Load_AfterTheCatalogGrows_KeepsTheSavedNextLevel`.
- `SceneTouchInputTests` replaces the carry-over test with three
  production-key tests. `GameFlowController.Start()` initializes the flow
  and selects the key itself, and the tests name the real keys literally.
  The real v1, v2 and sound keys are snapshotted first and restored by a
  failure-safe teardown. Each test also checks that the real sound
  preference and an unrelated sentinel key are unchanged.
  - `LegacyCodeFourProgress_IsIgnored_TheCampaignStartsAtLevelOne`: with
    v1 = 6 and no v2, the menu shows Play and opens Level 1 / 20. v1 stays
    6, and neither loading nor starting creates v2.
  - `CampaignProgress_PersistsAcrossReopen_AndLegacyProgressCannotOverrideIt`:
    wins save v2 = 1, then 2, and a loss and retry keep it at 2. After
    reopening, Continue opens Level 3 / 20, and v1 stays 6.
  - `CampaignCompletion_AfterLevelTwenty_PlayAgainKeepsTheSaveAcrossReopen`:
    from v2 = 19, Level 20 / 20 is won, giving All Levels Complete and
    v2 = 20. Play Again opens Level 1 with v2 still 20, and reopening
    offers Play Again.

  `LoadScene` gained a `productionProgression` option; no production seam
  was added.
- No Core, scene, prefab, art, audio, package or project setting changed.

**Focused validation.** Run 1 checked the catalog together with the
carry-over test that was later replaced. Run 2 checked the reset.

| Run (UTC) | Suites | Cases | Passed | Failed | Skipped |
|---|---|---:|---:|---:|---:|
| 1. 2026-12-17 20:47:18 | EditMode `LevelCatalogTests` | 5 | 5 | 0 | 0 |
| 1. 20:47:33–20:47:48 | PlayMode `SceneTouchInputTests` + `CatalogLevel_` | 97 | 97 | 0 | 0 |
| 2. 21:30:55–21:30:56 | EditMode `ProgressionStoreTests` + `SoundPreferenceTests` | 29 | 29 | 0 | 0 |
| 2. 21:31:08–21:31:23 | PlayMode `SceneTouchInputTests` + `GameFlow_` | 107 | 107 | 0 | 0 |

- The Restart WatchList cases passed: `GameplayConfirmation_…(Restart,
  False/True)` at 39–40 of 97 in run 1 and 48–49 of 107 in run 2, and
  `Restart_HeldAcrossTierSwitch_…` at 73–74 and 83–84.
- Neither run's XML or Editor log slices contain `statePtr`,
  `KEYS`/`TSCR`, `Cached unprocessed value`, `PlayModeRunTask`,
  `NullReferenceException` or FMOD entries.
- The Console had no errors. The recompiles showed only the existing
  CS0618 warning on an unchanged `SceneTouchInputTests.cs` line.
- The Editor readbacks before and after match in both runs. After run 2
  the real Editor preferences were again v1 = 1, no v2, no sound key and
  no test keys.
- An older `Match3.Tests.Flow.…` key from an earlier `GameFlowControllerTests`
  run was left untouched.
- Evidence: `implementation/` (run 1) and `progression_reset/` (run 2) in
  the ignored Step 3 folder. Each holds the XML, log slices, Console
  record, readbacks and `SHA256SUMS.txt`. Run 2 XML: `FocusedEditMode.xml`
  (`d802ed79…`) and `FocusedPlayMode.xml` (`47dc783b…`).

**Expected full regression.**

- EditMode: one growth test added, giving 852. The catalog test is renamed
  but not added.
- PlayMode: 14 catalog cases and three progression tests added, giving 540.
- 3 Explicit skips and 0 failures, for 1,392 passes.

The 1,374-pass baseline remains the record for `e9b2cf5`. The Restart
recurrence trigger against `ba282de` stays in force.

**Tester note (draft; the human approves the final wording).**

Play release notes (en-US):

```text
Galaxplode now has 20 levels, and the early levels are easier. Because the campaign was redesigned, everyone starts again from Level 1 in this update. This is a one-time reset for testers: future updates will keep your progress.
```

Message to the Turkish-speaking test group:

```text
Galaxplode artık 20 bölüm içeriyor ve ilk bölümler daha kolay. Bölümler yeniden tasarlandığı için bu güncellemede herkes 1. bölümden başlıyor. Bu, test sürecine özel tek seferlik bir sıfırlama; sonraki güncellemelerde ilerlemen korunacak.
```

**Remaining before release** (supersedes the Step 1 list).

1. Human review of this change, then local commits (separate approval).
2. One full regression on the committed change.
3. Push (separate approval).
4. Code-5 candidate: version approval, with human confirmation that the
   code is unused (the version stays `0.1.0 (4)` until then).
   - Human-loaded keystore build with `subtarget = Generic`.
   - AAB checks against code 4.
   - Data safety readback.
5. S23 progression record, Internal upload and rollout, and physical
   smoke testing.
   - Record the code-4 progress before updating.
   - After the in-place update (no uninstall), the old progress is
     ignored: the menu shows Play and opens Level 1 / 20.
   - Win Level 1, close and reopen the app: Continue opens Level 2 / 20.
     A further relaunch keeps it.
   - Then the audio and touch checks and the Settings tap-through.
6. Before Closed promotion: the live store listing updated to twenty
   levels, and screenshot accuracy. Release notes use the approved
   tester note. Then real player balance feedback in Closed Testing, the
   LG G7 route and `PHASE18_SUMMARY.md`.
7. Human review of the Step 2 captures and the 18.3.2c captures.

### 18.5 Step 4 — Full regression at `c703e64` (2026-12-18)

With separate authorization, the twenty-level change was committed locally
as `59e0910` (implementation and tests) and `c703e64` (documentation), two
commits ahead of `origin/main` `e9b2cf5`. Each suite then ran once, without
reruns, at Android/1080×1920, EditMode first. The human accepted the
result on 2026-12-18 as the official baseline.

| Suite | Window (UTC) | Total | Passed | Failed | Skipped |
|---|---|---:|---:|---:|---:|
| EditMode | 17:14:26–17:14:36 | 852 | 852 | 0 | 0 |
| PlayMode | 17:14:54–17:16:54 | 543 | 540 | 0 | 3 |

That is **1,392 successful tests** with zero failures. The three skips are
the expected `[Explicit]` `FrameRateTimingTests` cases at 30, 60 and
120 fps.

**Case reconciliation** against the Step 1 XML at `e9b2cf5`, by full name
and multiplicity:

- EditMode: 851 − 2 + 3 = 852 (849 unique names).
  - Removed: `ProductionCatalog_HasSixDistinctStartsAndGoals_AndKeepsLevelOne`
    and `IndexOutsideProductionCatalog_IsRejected(6)`.
  - Added: `ProductionCatalog_HasTheApprovedTwentyLevels_AndKeepsTheCodeFourIdentities`,
    `IndexOutsideProductionCatalog_IsRejected(20)` and
    `ProgressionStoreTests.Load_AfterTheCatalogGrows_KeepsTheSavedNextLevel`.
  - The three known duplicate `System.String[]` pairs are unchanged.
- PlayMode: 526 + 17 = 543, with nothing removed.
  - `CatalogLevel_StartsWithItsConfiguration_…(6)` to `(19)`.
  - The three production-key progression tests in `SceneTouchInputTests`.

**Restart WatchList.** `GameplayConfirmation_…(Restart, False/True)`
passed at positions 477–478 of 543, and
`Restart_HeldAcrossTierSwitch_…(False/True)` at 512–513. The trigger did
not fire. The mandatory comparison against `ba282de` remains in force if
the assertion recurs.

**Input System, runner and FMOD.** The PlayMode XML and both Editor log
slices contain no `statePtr`, `KEYS`/`TSCR`, `Cached unprocessed value`,
`PlayModeRunTask`, `NullReferenceException` or FMOD entries. The one-time
Step 1 FMOD output-device error did not recur. All WatchList entries
remain open.

**Console.**

- EditMode: five runner and MCP housekeeping entries, with no errors or
  warnings.
- PlayMode: 58 entries, matching Step 1 apart from the absent FMOD entry
  (59 − 1).
  - 10 "no audio listeners" warnings.
  - 2 expected `GameSoundEffects` configuration exceptions.
  - 9 `SafeAreaLayout` configuration exceptions.
  - 2 "Board camera fitting paused" warnings.
  - 31 geometry diagnostic lines.
  - Runner housekeeping.

**Editor state.**

- **Preflight deviation:** after its 15:36Z restart, the Editor was found
  idle in Play Mode at the Main Menu, with no progress written. Claude
  explained why, then exited Play Mode before the run.
- **Postflight:** Android/1080×1920, Very Low, Run In Background off,
  DSP 1024, listener volume 1, SampleScene clean.
- **Preferences:** `Match3.Progression.v1` = 1, no v2 key, no sound key.
  The only test key is the pre-existing `Match3.Tests.Flow.…` key,
  untouched.

**Evidence.** The ignored `Builds/Validation/Phase18_5/step4_full_regression/`
holds both XML files, the Editor log slices, the Console records, the
preflight and postflight readbacks, the reconciliation and
`SHA256SUMS.txt` (15 entries, all verified):

- `EditMode.xml`: `e4c5d2de0d7949abe77d9c95b1fc2593bfb5683de24c7c9e6340fe282a24888e`
- `PlayMode.xml`: `697f273a91f8bc5f97935bd1f1a1a8380ba5a7e43f12ecdad9afbeb652f1bc98`

### 18.5 Step 5 — Main Menu visual polish (2026-12-18)

The Step 4 regression at `c703e64` is this step's baseline. On 2026-12-19
the human approved the implementation and froze the presentation. That
followed GPT's independent check of the evidence archive: the manifest
hashes, the 16 captures, the geometry checks, the PlayMode XML and the
Restart cases. The work is committed locally as `927b8c2` (generators and
art) and `ef5017f` (scene and tests), with this record. The font atlas is
not rebuilt, and no further visual refinement is planned.

**Decision.** The human chose Option C for the menu: a menu-only
illustration, a styled title and a prominent primary Play button.
Gameplay art, layout and behaviour are unchanged. Two concept rounds came
first, both in the ignored `step5_visual_concept/`:
- Revision A had five floating Orbital gems.
- Revision B removed the gems and halos without replacing them with
  gameplay icons, and added a small distant galaxy and faint glints.

The human approved Revision B with two notes: soften the title glow if
needed, and clean up the mockup's Play recolour artefacts.

**Implementation.**

- `MenuBackground.png` (720×1560, Android RGBA32, +4.28 MiB) comes from the
  new [GenerateMenuBackground.cs](../Art/GenerateMenuBackground.cs). It is
  byte-identical to the approved Revision B artwork. Its importer settings
  were duplicated from the gameplay background's.
- `Assets/Art/Hud/Buttons/Primary/` holds the four Play states from
  `GenerateHudSprites.py --palette primary`. They use the Regular geometry,
  borders and press shift, and add 0.70 MiB. The standard sprites
  regenerate byte-identically.
- `Fredoka-SemiBold Title.mat` is a TMP preset on the existing mobile SDF
  shader, with a deep-violet outline and a centred lilac underlay halo.
  - The atlas's 9 px distance range cannot draw the concept's wide glow,
    so the halo is tighter. That is the requested softening.
- `SampleScene` edits four objects:
  - the `SpaceBackground` texture;
  - the Title's material, vertex gradient (white to `#D6C4FF`) and 10 u side
    margins;
  - the PlayButton's sprite and Sprite Swap states.

  The scene diff is these 11 lines only. Saving from the Editor also wrote
  unrelated in-memory drift: gameplay label colour caches and HUD prefab
  layout values. That save was discarded, and the scene was rebuilt from
  `HEAD` plus the four objects exactly as Unity serialised them.
- Settings, Privacy Policy, the gameplay background, Core, audio, Settings
  behaviour, packages and Android configuration are unchanged.
- The margins keep the padded title quads inside the box. The title stays
  at 96 u, and at the 700 u SafeArea it auto-sizes to 89.1 u instead of
  92.15 u.

**Tests.**

- `SceneTouchInputTests`:
  - The title test now checks the preset (same shader and atlas, outline,
    halo, padding within the atlas range), the gradient and the margins.
  - The menu button test is renamed
    `MainMenu_Buttons_PrimaryPlayAndRegularPrivacy_AtNativeHeight_WithStationaryLabels`
    and checks each sprite's folder.
  - The background test checks that the menu has its own 720×1560 texture
    with the gameplay cover fit, and that gameplay keeps
    `GameplayBackground`.
- `GameplayButtonSpriteImportTests` gains four Primary cases.
- The new `MenuBackgroundImportTests` checks both backgrounds' importer
  settings (two cases).
- Expected full regression: 858 EditMode passes (+6) and 540 PlayMode
  passes (three cases renamed). Totals: 3 Explicit skips and 1,398 passes.

**Focused validation.**

- EditMode: 30 of 30 passed (button imports, background imports, Fredoka
  font assets).
- PlayMode: 87 of 87 passed (`SceneTouchInputTests` and
  `MainMenuViewTests`).
- The Console showed only the known board-camera layout messages and test
  runner housekeeping. There were no Input System or FMOD entries, and the
  Restart WatchList cases passed.
- The compile showed one existing CS0618 warning, at line 213.

**Visual evidence.** The ignored
`Builds/Validation/Phase18_5/step5_visual_implementation/` holds the
results of the accepted Step 2 capture routine, with two changes: the
output folder, and that Play now uses the Primary art.
- **Result:** 16 captures and 455 geometry checks with no failures. The
  title glyphs sit 76.96 px above the Play target (51.31 px at 720×1280).
- **Gameplay:** sets B and C differ from Step 2 only in the HUD's "1 / 20"
  (the committed twenty-level campaign). Gameplay is otherwise unchanged.
- **Artefacts:** the mockup's Play artefacts are gone in the real sprite.
- **Title tuning:** the first capture run used weaker title settings. It
  is kept in `iteration1_title_v1/`; its single failure, the padded title
  quads at 700 u, led to the margins.
- **Cleanup:** the cleanup readback matched the preflight.

**Remaining before release** (supersedes the Step 3 list; superseded by
the Step 6 list).

1. Done 2026-12-19: human visual approval and the local commits.
2. One full regression on the committed change. The projection is 858
   EditMode and 540 PlayMode passes, 3 Explicit skips and 0 failures
   (1,398 passes). It is not the official baseline until the human
   reviews the result.
3. Push (separate approval).
4. The code-5 candidate stays `0.1.1 (5)`, with the steps from the Step 3
   list. The version fields stay `0.1.0 (4)` until that separate approval.
5. S23 checks from the Step 3 list: the one-time progression reset into
   the stable `Match3.Progression.v2` key, audio, touch and the Settings
   tap-through. Also check the new menu's appearance on the OLED display,
   including banding in the illustrated background's gradients.
6. Before Closed promotion, as in the Step 3 list. Store screenshot
   `04-MainMenu` must also be recaptured for the new menu.
7. Human review of the Step 2 captures and the 18.3.2c captures.
8. Phase 19 measures the real device memory and performance. The
   estimate here is raw texel storage only:
   - `MenuBackground` adds about 4.28 MiB (720×1560 RGBA32, no mips);
   - the four Primary sprites add about 0.70 MiB;
   - about 4.98 MiB in total.

   SampleScene references both backgrounds, so both are expected to stay
   loaded together.

### 18.5 Step 6 — Final release regression at `9e91bc8` (2026-12-19)

The human accepted the three Step 5 commits (`927b8c2`, `ef5017f`,
`9e91bc8`) and the final Main Menu presentation. Each suite then ran once,
without reruns, at Android/1080×1920, EditMode first. Each XML file and
Editor log slice was saved before the next suite started. The human
accepted the result on 2026-12-19.

**Official baseline: 858 EditMode passes, 540 PlayMode passes, three
expected Explicit skips and zero failures, for 1,398 passes.** The earlier
baselines stay as historical evidence:
- 1,374 passes at `26e0f70` (Step 1);
- 1,392 passes at `c703e64` (Step 4).

| Suite | Window (UTC, 2026-12-18) | Total | Passed | Failed | Skipped |
|---|---|---:|---:|---:|---:|
| EditMode | 21:16:41–21:16:52 | 858 | 858 | 0 | 0 |
| PlayMode | 21:17:08–21:19:07 | 543 | 540 | 0 | 3 |

The run started at 00:16 local time (UTC+3) on 2026-12-19. The skips are
the expected `[Explicit]` `FrameRateTimingTests` cases:
- `Animations_AtReal30Fps` and `Animations_AtReal60Fps`: "Real-time
  hardware-dependent validation; select this test explicitly."
- `Animations_AtReal120Fps`: "Requires an Editor/display that can
  actually deliver 120 fps."

**Case reconciliation** against the Step 4 XML at `c703e64`, by full name
and multiplicity:

- EditMode: 852 − 0 + 6 = 858 (855 unique names).
  - Added: four `GameplayButtonSpriteImportTests.Sprite_KeepsTierHeightAndHorizontalCaps("Primary/…",168,272,80,512)`
    cases (Normal, Highlighted, Pressed, Disabled).
  - Added: two `MenuBackgroundImportTests` cases (gameplay and menu
    backgrounds).
  - Nothing removed. The three known duplicate `System.String[]` pairs are
    unchanged.
- PlayMode: 543 − 3 + 3 = 543. The only change is the rename of
  `MainMenu_ButtonsReuseRegularArt_AtNativeHeight_WithStationaryLabels` to
  `MainMenu_Buttons_PrimaryPlayAndRegularPrivacy_AtNativeHeight_WithStationaryLabels`,
  in its Full, Asymmetric and Narrow700 cases. Every other name and the
  three skips are unchanged.

**Restart WatchList.** `GameplayConfirmation_…(Restart, False/True)`
passed at positions 477–478 of 543, and
`Restart_HeldAcrossTierSwitch_…(False/True)` at 512–513. The trigger did
not fire. The mandatory comparison against `ba282de` remains in force if
the assertion recurs.

**Input System, runner and FMOD.** Neither XML nor either Editor log
slice contains `statePtr`, `KEYS`/`TSCR`, `Cached unprocessed value`,
`PlayModeRunTask`, `NullReferenceException` or FMOD entries. All
WatchList entries remain open.

**Console.**
- EditMode: five runner and MCP housekeeping entries, with no errors or
  warnings.
- PlayMode: 58 entries, the same breakdown as Step 4, with no FMOD entry.

**Editor state.** The preflight and postflight readbacks are identical,
with no deviation:
- Android/1080×1920 (preset index 5), Very Low, Linear;
- Run In Background off, DSP 1024, listener volume 1, original
  interaction mode;
- SampleScene clean and idle.

The preferences still hold 11 registry values: `Match3.Progression.v1` = 1,
no v2 key, no sound key, and no new test keys. The pre-existing
`Match3.Tests.Flow.…` key is untouched.

**Evidence.** The ignored `Builds/Validation/Phase18_5/step6_full_regression/`
holds both XML files, the Editor log slices, the Console records, the
readbacks, the reconciliation and `SHA256SUMS.txt` (15 entries, all
verified). The Step 1, Step 4 and Step 5 manifests still verify.

- `EditMode.xml`: `9af0ea78d6afc1fb940dad7b06c73f7df040da34af1a11c9ea88297c1b3e6870`
- `PlayMode.xml`: `9672588786a5027e6ad603aa3578eba0ea4ce5a705069e82ebede62ebe9fadee`
- `README.md`: `b8e95d5e8ce126d83630661eaa03d3acfeacd6f57a1f211b000d65b11591f8b0`

**Feature freeze.** The following are frozen, and no further
implementation, balancing, visual refinement or regression runs are
planned for this release:
- the campaign and twenty-level catalog, and its balancing;
- progression v2;
- the core mechanics;
- the Main Menu and gameplay presentation;
- audio and Settings.

**Remaining before release** (supersedes the Step 5 list). Each gate
needs separate human approval.

1. Push of the game repository: six commits, from `59e0910` through the
   commit that records this step, onto `origin/main` `e9b2cf5`.
2. **Release D: `0.1.1 (5)`.** Use the release-candidate procedure above
   and the Release C procedure in `Docs/Release/RELEASE_LEDGER.md`:
   - **Before the build:**
     - The human confirms in Play Console that version code 5 is unused.
       Codes 1–4 are consumed.
     - With approval, one commit changes only `bundleVersion` from 0.1.0
       to **0.1.1** and `AndroidBundleVersionCode` from 4 to **5**.
     - Same package `com.tugaykapucu.match3`, and the same upload
       certificate (`CN=Atik Games`, SHA-256 `50:85…54:17`).
     - The human loads the keystore in the Editor. No password, keystore
       path or key material passes to the agent.
   - **Build:**
     - A guarded build with explicit `BuildPlayerOptions`
       **`subtarget = Generic`**, never the MCP default.
     - Preflight asserts: release AAB, ETC2, code and name, package,
       IL2CPP Release ARM64, alias, public symbols, Diagnostics off, no
       overwrite, and all six adaptive icon sizes.
   - **AAB checks:**
     - bundletool validation;
     - signature and upload certificate;
     - manifest and permission diff against code 4;
     - backup configuration and rules;
     - SDKs and service settings, and analytics and crash reporting;
     - native libraries, symbols and the 16 KB static alignment (no claim
       of runtime 16 KB validation);
     - the Fredoka font distribution gate.
   - **Data safety:** reassess against the artifact. The persisted values
     are now `Match3.Progression.v2` and `Match3.SoundMuted.v1`, and an
     unused v1 value remains on updated devices. The 18.4.4 row names v1.
     The declaration stays provisional until the human's Play
     protection/telemetry readback. Record an absent control as "not
     shown — state unverified".
   - **Cleanup:** clear the signing fields. The human closes Unity, then
     only the four known build-noise files are restored. Read back after
     reopening.
3. Human-approved Internal upload and rollout, then the S23 checks from
   the Step 3 and Step 5 lists:
   - record progress before the update;
   - in-place update and the progression reset;
   - menu appearance and OLED banding;
   - audio, touch and the Settings tap-through.
4. Before Closed promotion:
   - store listing updated to twenty levels;
   - store screenshot `04-MainMenu` recaptured;
   - approved tester note.

   Then real player feedback in Closed Testing, the LG G7 route and
   `PHASE18_SUMMARY.md`.
5. Human review of the Step 2 captures and the 18.3.2c captures.
6. Phase 19: real device memory and performance, including the estimated
   4.98 MiB of new textures.

## 18.6 — Game Feel & Player Experience (opened 2026-12-20)

**Decision.** Release D `0.1.1 (5)` (`5944bee`, the Revision 2 AAB) is
uploaded to Internal testing. It stays an immutable historical release and
is not promoted to Closed. Physical S23 testing showed that the
special-item sounds work well. It also showed four gaps:
- special-item activation lacks distinctive visuals;
- winning feels flat;
- the Wisp/Turbine ignores the objective;
- there is no music.

The human therefore reopened the feature freeze for exactly four
improvements, in this order:
1. objective-aware targeting;
2. special-item visual effects;
3. a Victory Celebration;
4. background music.

The proposed next release is `0.2.0 (6)`, subject to Play Console
verification; the version fields are unchanged. The official 1,398-pass
baseline and the Restart recurrence trigger against `ba282de` remain in
force.

### 18.6 Step 1 — Objective-aware Wisp/Turbine targeting (2026-12-20)

Claude implemented this step. Codex reviewed it independently and found no
blocking defects ("APPROVED WITH RECOMMENDATIONS"), and the human accepted
it. Commit: `eb74fc5`.

**Rule.** While the level goal is outstanding, a Propeller's remote flight
draws only among candidates of the goal colour. Two cases fall back to the
existing pool unchanged:
- the chain already plans enough goal tiles (earlier effects plus this
  Propeller's takeoff, each tile counted once);
- no goal-colour candidate exists.

The following are unchanged:
- candidate eligibility, including unscheduled specials;
- Y-then-X ordering;
- sequential chain behaviour;
- the separate targeting stream, with one bounded draw per flight (none
  when there is no candidate).

**Implementation.**
- `TargetPreference` (new Core value): the goal colour and the tiles still
  needed.
- `LevelProgress.OutstandingGoal`: set while Playing, null once the level
  ends.
- `BoardResolutionRunner` reads it fresh when it plans each move.
- `SpecialEffects.Plan` takes it as an optional argument. Existing callers
  behave as before, and an invalid `default` preference is rejected before
  any draw.
- `BoardBootstrap` passes the session's `LevelProgress`. Restart creates a
  new one.
- Cascades never choose targets, so no intermediate goal state is needed.

**Codex review.** Codex raised two concerns about the original design:
- the objective colour alone was not enough, so the remaining count and
  unique planned removals were needed;
- the simulator lacked the remaining-goal context and played past the end
  of each session.

The implementation already covered the first. The simulator was then
corrected as described below.

**Tests.**
- **EditMode:** 543 of 543 in the Core assembly plus
  `BoardResolutionRunnerTests`. 16 new cases, none removed, no existing
  Core expectation changed.
- **PlayMode:** 263 of 263 in BoardBootstrap, BoardBootstrapSession,
  CatalogLevelSession, BoardViewResolution and SceneTouchInput, on the
  third run. One new production-path case.
- **Earlier runs, both kept as evidence:**
  - Run 1: `RestartLevel_ReplaysPropellerTargetsAndRefillAcrossTwoPlayerMoves`
    computed its own expected target with the old rule. Its oracle now
    applies the new rule, with two added checks.
  - Run 2: the new trajectory leaves a dead board after the first move.
    Recovery re-renders as the move unlocks, so the view check now runs one
    frame later, after the replaced views' deferred `Destroy`. All
    behavioural assertions stay before the wait.
- **Restart WatchList:** passed in every run. There were no Input System,
  runner or FMOD entries.
- **Projected full regression:** 874 EditMode and 541 PlayMode passes, plus
  the three expected skips.

**Balance (simulated models, not measured players).** Each
configuration ran 2,000 plays per level per model, with the same 20
levels, three models and bot seeds 1000–2999:
- **A:** the accepted Phase 18.5 results.
- **B:** a corrected control with Release D targeting. Sessions end at Won
  or Lost, recovery runs only while Playing, and both the look-ahead and the
  resolution use the same objective context.
- **C:** the same corrected simulator with objective-aware targeting.

Results:
- **A against B:** identical on every reported metric. The correction
  changes only the dead-board recovery diagnostic, now counted in-session:
  B 409, C 394.
- **B against C:** expected campaign attempts are Expert 20.04 → 20.02,
  Casual 23.16 → 22.80 and Novice 32.71 → 31.48.
- **Largest level gains:** L19 (Casual +5.0, Novice +6.6), L3 Novice
  +4.7 and L13 Novice +4.0.
- **Small anomaly:** L20 Expert goes from 100% to 98.9%.
- **Hardest levels:** under the Casual and Novice models, L17 (75.5%,
  46.5%) and L20 (73.0%, 30.7%) are the two hardest. L19 is easier after
  this change (80.9%, 56.5%).
- **Catalog:** unchanged, by agreement of Claude, Codex and the human.

**Deferred coverage (non-blocking, Codex P2).** A two-move integration
case would make cross-move freshness explicit:
- the first move leaves one goal tile outstanding;
- the second Wisp's takeoff completes the goal, so its remote target must
  fall back.

The production code already behaves correctly.

**Evidence.** The ignored `Builds/Validation/Phase18_6/step1_targeting/`
holds:
- all five test XML files and their log slices;
- `Implementation.diff` and copies of the two new files;
- the preflight and both postflight readbacks (`Postflight-final.json`
  follows the follow-up run);
- the original and corrected simulators, their diffs and results;
- the initial, follow-up and final manifests. `SHA256SUMS.txt` lists 55
  files, all verified.

### 18.6 Step 2 — Special-item visual effects (2026-12-20)

Claude implemented this step. Codex reviewed it independently and found no
blocking defects ("APPROVED WITH RECOMMENDATIONS"). The human accepted the
visuals and then approved the final status. Commit: `83a4f06`.

**Design.** The effects are presentation only. Core's plan, targeting,
randomness, scoring, goals and resolution are unchanged. No packages were
added.
- **`SpecialEffectVisuals`** (new, on `BoardRoot` next to `BoardView`)
  owns fixed-capacity pools, built once:
  - 24 glow and ring sprites;
  - 16 Spectrum arc lines;
  - 3 Wisp copies, each with a trail;
  - one particle system, capped at 320 sparks.

  When a pool is full, the oldest effect is recycled. Spark directions are
  fixed patterns, so no gameplay randomness is used.
- **`SpecialEffectFeedback`** starts each activation's visual right after
  the existing sound callback, using Core's `SpecialEffect`. The blocking
  timeline is unchanged: 0.12 s pop, 0.25 s Wisp flight, 0.12 s landing.
  The effects overlap the clear, fall and refill animations.
  - With visuals, the Wisp copy comes from the pool, trails, and follows a
    curve whose endpoints are exactly Core's cells.
  - Without visuals, behaviour is unchanged.
- **`BoardView`:**
  - holds the optional `effectVisuals` reference and validates it at level
    start;
  - `Render` (a new level or restart) stops every effect;
  - two read-only helpers: the visible tile type at a cell (for arc colour)
    and the bounds of the cell centres (for the flight clamp).
- **Effects:**
  - **Beam:** a directional glow with a bright core shearing along the row
    or column, plus sparks.
  - **Wisp:** a takeoff glow, a curved trailed flight, then an impact glow
    and ring.
  - **Nova:** a central flash, an expanding shockwave ring and radial
    sparks.
  - **Spectrum:** an arc to each target in that gem's colour, with a burst
    as each arrives.
- **Rendering:** URP's `Sprite-Unlit-Default` with normal alpha blending.
  There is no additive overdraw, no full-screen flash and no dimming by 2D
  lights. All effects share the materials.
- **Assets:** three generated textures and two materials, documented in
  [Docs/Art/README.md](../Art/README.md).

**Measured durations.** Real Play Mode in SampleScene, Android 1080×1920,
Very Low quality, with a real swap. Each stepped frame is 20 ms of game
time, so spans are rounded to 20 ms.

| Effect | Visible span | Approved target |
|---|---|---|
| Beam (horizontal and vertical) | 0.34 s | 250–350 ms |
| Nova | 0.40 s | 300–450 ms |
| Spectrum | 0.52 s | 400–650 ms |

Wisp, measured from takeoff:
- the copy is visible for 0.54 s: the blocking pop, flight and landing;
- the visible afterglow ends at 0.70 s (0.72 s on the top-row flight);
- the copy returns to the pool at 0.78 s, after its trail fades.

In the Beam → Nova → Wisp chain, the copy returns at 1.06 s. The Wisp
afterglow exceeds the 350–500 ms target. This is an **accepted, recorded
deviation**: it doesn't lengthen the blocking timeline, and Codex agreed it
should stay. Peak counts in the captures were 7 sprites, 11 arcs, 1 Wisp
copy and 66 sparks.

**Resources.**
- The three textures hold 0.375 MiB of raw pixels (uncompressed RGBA32 on
  Android, no mipmaps).
- The pools hold 44 lightweight objects, created once.
- No objects are created per effect. Small per-activation allocations
  remain possible, such as enumerating a Spectrum's target list. **Zero
  allocations is not claimed.**
- Allocation, batching, overdraw and frame time on a physical device are
  **not measured**; they are deferred to Phase 19.

**Codex review and resolutions.**
- **P2 — long Wisp flights could leave the screen.** The left column's
  centre is at x −4.55, past the camera edge at ±4.5. Fix: the curve now
  bends towards the board centre, and the bend shrinks until every sampled
  point stays within the rendered cell centres. Endpoints, durations,
  targets and the straight path without visuals are unchanged. Interior
  flights that already bent inwards keep their original curve.
- **P2 — the Wisp duration was measured incorrectly.** The reported 0.76 s
  was the end of the capture window. A recapture with input-lock and
  visible-copy columns produced the figures above.
- **P3 — the allocation claim was too strong.** The wording was corrected
  as above.

**Tests** (related tests only, as the owner instructed):
- **EditMode:**
  - `VfxAssetImportTests` (new, 5 cases) and `BoardResolutionRunnerTests`:
    13 of 13.
  - `WispFlightCurveTests` (new): 11 of 11. These cover both directions
    along all four edges, both diagonals and an unchanged interior flight.
- **PlayMode:** `SpecialEffectVisualsTests` (new, 5 cases),
  `BoardViewResolutionTests`, `BoardBootstrapTests` and
  `SceneTouchInputTests` (one new scene-wiring case). Every case passed in
  its latest run. All runs are kept as evidence:
  - Run 1: 268 of 269. The new identical-resolution test rendered its
    boards before the swap. Fixed by swapping first.
  - Run 2, new class only: 4 of 5. An assertion checked the effects after
    they had correctly expired. Fixed by recording that effects appeared
    during the loop.
  - Run 3, new class only: 5 of 5.
  - After the edge fix, `SpecialEffectVisualsTests` and
    `BoardViewResolutionTests`: 61 of 61. The production-path Wisp test now
    also asserts that every flight position stays over the board.
- **What they verify:**
  - each special type gets its own visual;
  - the pools stay bounded;
  - effects expire, and `StopAll` and `Render` clear them;
  - the Wisp lands exactly on Core's target, and a reused trail starts
    empty;
  - with and without visuals, the board, result, both random streams,
    activation order and finishing frame are identical;
  - the assets import as specified and the scene is wired.
- **Restart WatchList:** passed in every run; the `ba282de` trigger did not
  fire. There were no Input System, test-runner or FMOD entries.
- **No production assertion or existing expectation changed.** The two
  fixture corrections were in the new test class.
- **Projected full regression:** 890 EditMode and 547 PlayMode passes,
  plus the three expected skips. The official baseline stays 1,398 passes
  until the next full run.

**Visual acceptance.** The human accepted all four effects and the Wisp
afterglow, then authorized the edge fix and its recapture. Two
observations are non-blocking:
- on a corner target, the impact glow's soft halo can reach slightly past
  the screen edge (the Wisp copy stays inside);
- `git diff --check` flags the trailing space in Unity's standard
  `m_Name: ` scene serialization.

**Editor state.** Restored after capture:
- Android 1080×1920, Very Low quality, Run In Background off;
- `captureDeltaTime` 0;
- SampleScene clean;
- preferences at progression v1 = 1, with no v2 or sound key;
- temporary capture keys deleted.

**Evidence.** The ignored `Builds/Validation/Phase18_6/step2_vfx/` holds:
- **`final/`:** Beam H, Beam V, Wisp, Nova, Spectrum and a
  Beam → Nova → Wisp chain, 48 frames each. `review/` holds real-time GIFs,
  contact sheets, `all-effects-realtime.mp4`,
  `all-effects-quarter-speed.mp4` and `activation-frames.txt`.
- **`final-r2/`:** after the edge fix, the Wisp, the chain, a left-column
  flight and a top-row flight, 72 frames each, with
  `review/wisp-durations.txt`.
- **`tuning1/` and `tuning2/`:** earlier iterations.
- **`tests/`:** every test XML file and its log slice, including the failed
  runs.
- **Also:** the capture scripts, the preflight and both postflight
  readbacks, and `Implementation-tracked.diff`.
- **Manifests:** `SHA256SUMS.txt` lists 1,078 files, all verified (SHA-256
  `ab9496488cff9cfe7233ad174b879809e46be23833223990d25b8042081928ea`).
  The earlier manifest is kept as `SHA256SUMS-first.txt`.

**Deferred.** Physical S23 viewing, and allocation and frame-time
measurement on a device, belong to Phase 19 and the release validation of
`0.2.0 (6)`.

### 18.6 Step 3 — Victory Celebration: architecture (2026-12-21)

After a win, a short GALACTIC BONUS celebration turns the remaining moves
into Beams, fires them together with the specials already on the board, and
then shows the existing outcome with the final score. Codex reviewed the
proposed architecture ("DESIGN CHANGES REQUIRED") with two P1 corrections:
- **Termination:** a limit on activation passes alone does not bound the
  cascade loop, so a deterministic logical budget is needed, shared by
  watched and skipped runs.
- **Interrupted refill views:** a refill view exists before it is
  registered, so an interruption could leave it behind. It needs an explicit
  owner.

Both corrections were adopted. The human approved the product rules:
- one Beam per remaining move, with a seeded random orientation;
- at most twelve conversions;
- 100 flat points per unconverted move;
- existing specials take part;
- at most two activation passes;
- a celebration with zero moves only if specials remain, otherwise the
  outcome appears at once;
- the moves counter keeps its real value;
- an explicit Skip, with Android Back also skipping;
- a six-second presentation timeout, then fast-forward;
- the victory sound plays at the reveal;
- progression is saved immediately on the win;
- the outcome card shows the final score only.

The work is split into checkpoints, each reviewed separately:
- **3a:** Core;
- **3b:** resolution and Skip;
- **3c:** flow integration;
- **3d:** banner and Skip UI;
- **3e:** integrated validation.

### 18.6 Step 3a — Victory Celebration Core (2026-12-21)

Claude implemented this checkpoint. Codex approved it ("APPROVED WITH
RECOMMENDATIONS"), and the human accepted it. Commits: `628a377` (conversion
planning) and `6335bf6` (bonus accounting).

- **`VictoryCelebration.PlanConversions`:**
  - Lists the normal-colour cells in Y-then-X order.
  - For each conversion it draws, from the supplied celebration stream, a
    cell without replacement (a partial Fisher–Yates shuffle), then a
    horizontal or vertical orientation. That is exactly two draws per
    conversion, and none when nothing converts.
  - At most twelve moves convert. Moves beyond the cap, or beyond the
    eligible cells, are reported as unconverted.
  - The Board is only read.
- **`LevelProgress.ApplyCelebration`:**
  - Adds the bonus once, after a win: celebration clears at the configured
    points per tile, plus `PointsPerUnconvertedMove` (100) for each
    unconverted move.
  - Rejects a null result, negative unconverted moves, more unconverted
    moves than remain, a level that is not Won, and a second application
    (including after a zero bonus).
  - Computes the bonus and the score with overflow checks before writing
    anything.
  - Never changes moves, goal progress or status. `CelebrationBonus` keeps
    the winning score recoverable.
- **Tests:**
  - The first focused EditMode run passed 61 of 61. The first report gave
    the breakdown wrongly as 44 and 17; it was **45 `LevelProgressTests`**
    (35 existing + 10 new) and **16 `VictoryCelebrationTests`**.
  - After review, Codex's recommended **multiplication-overflow** case was
    added: three clears at `int.MaxValue / 2` overflow inside the
    multiplication, and every value is left unchanged.
  - The existing overflow case was renamed `…FinalScoreOverflow…`, with
    unchanged assertions.
  - `LevelProgressTests` then passed 46 of 46, for 27 new EditMode cases.
- **Evidence:** `Builds/Validation/Phase18_6/step3a_core/` (8 files; manifest
  SHA-256 `777aa4e38a943cdb7b8786f37c0260a9e62a7292a6ec539eae0866a6f0e1f11f`).
  The correction and the added test are in `followup/` (manifest SHA-256
  `c753b493ccd6cb0cdbdf7f109a2dfbdfbdce720a15e94f94962a4f69632f7afe`).
- **Session notes:**
  - The first test attempt didn't start because the Editor was in Play Mode,
    started outside this session. The owner stopped it.
  - `origin/main` was updated to `0a62a2a` by a push at 17:28:50 on
    2026-12-21 that this session did not perform. The reflog doesn't show who
    initiated it. It contained only accepted commits, and the remote history
    was left as it is.

### 18.6 Step 3b — Celebration resolution and Skip (2026-12-21)

Claude implemented this checkpoint. Codex approved it after one correction
round ("APPROVED"), and the human accepted it. Commits: `82c8323` (Core
rules) and `a5db15d` (Presentation).

**Design.**
- **Core rules (`VictoryCelebration`):**
  - `MaxActivationPasses = 2`: every special on the board after the
    conversions, then one sweep for specials the celebration's own cascades
    created. Anything left stays on the board.
  - `MaxResolutionRounds = 24`.
  - `SpecialActivations`: every special on the board, in Y-then-X order,
    without a target colour.
- **`BoardResolutionRunner.StartCelebration`:**
  - Applies the conversions to the Board first; the replaced colours are
    never clears.
  - Fires the specials through the same loop as a player move. The loop now
    takes the specials to fire, optional swap cells and an optional budget,
    and a player move passes exactly what it did before, with no budget.
  - The view shows conversions one at a time, 0.06 s apart.
- **Round budget:**
  - One budget covers both passes. A round is one completed refill, counted
    from Board operations, never from frames.
  - It is checked only before a pass or cascade round starts, after the match
    scan, which draws nothing.
  - When it runs out, the run stops between rounds on a full Board. Every
    clear already earned is kept, no further random draws happen, no new
    pass starts, and completion is reported once.
- **`CelebrationRun`** is stepped by its owner (`Tick`):
  - **Skip** stops every effect at once. The first `Tick` afterwards
    completes the same Core steps, in the same order with the same random
    draws, without views or sound, and redraws the board once.
  - **Cancel and failures** dispose the unfinished steps, so their cleanup
    runs, then redraw the board and clear the skip flag. They report
    `Cancelled` or `Failed`, and the exception is kept.
  - **A result is published only on `Completed`.**
  - **A board redrawn by a new session** is detected, and the run stops
    without touching the new views.
- **`BoardView`:**
  - Owns objects it created but has not registered yet: refill views from
    creation until registration, and the Wisp copy used without pooled
    visuals. Interrupted or failed creations are destroyed. Render destroys
    anything still pending, without deleting other children or pooled
    effects.
  - A view whose initialization fails is destroyed at once.
  - `SpecialEffectFeedback` and `ClearAnimation` end at their next step when
    skipped.

**Measurement of the round budget.**
- **Method:** a copy of the accepted 18.6.1 simulator, compiled against the
  working-tree Core code. It reproduced the seed-93 cross-check and mirrors
  the celebration with no budget.
- **Campaign:** 20 levels × 3 models × 200 plays gave **10,235 wins**:
  - rounds: mean 3.39, p50 3, p99 8, p99.9 11, **maximum 12**;
  - each pass needed at most 9 rounds;
  - 1,053 wins left specials after two passes, and none left matches;
  - 39% of wins reached the twelve-conversion cap, and the mean was 9.4 moves
    left.
- **Stress:** 8, 16, 32 or 64 random specials with 0, 12 or 30 moves left
  gave **24,000 boards**: mean 3.81, p99 9, p99.9 11, **maximum 15**.
- **Decision:** 24 stays as the final limit, twice the campaign maximum and
  1.6 times the stress maximum. It exists to guarantee termination and is
  not expected to change results. A finite simulation cannot prove that
  exhaustion never happens; exhaustion is handled safely.
- **Not yet chosen:** the production seed for the celebration stream belongs
  to 3c. The simulator used a stand-in salt.

**Codex review and resolutions.**
- **First review:** design approved, with two P2 findings in failure
  recovery and one P3 on test strength.
  - **P2: a failed final redraw after Skip left a scoring result published.**
    `Cleared` is now published only on successful completion, and
    `BoardView.EndSkip` clears the skip flag even when `Render` fails early.
  - **P2: a new special view whose initialization failed was owned by
    nobody.** It is now destroyed at once. Refill now records each view
    before initializing it, so its own cleanup destroys it.
  - **P3:** the tests now assert completion on the first `Tick` after Skip.
    The Skip test is described accurately: a sampled sweep (with a stride)
    that is asserted to cover conversion, Wisp flight, clearing, falling,
    refill and the second pass.
- **Follow-up review:** "APPROVED", with no remaining blocking issues.

**Tests.** Focused runs only. All runs are kept as evidence.
- **EditMode** (`VictoryCelebrationTests`, `BoardResolutionRunnerTests`,
  `BoardViewTests`): 62 of 62.
- **PlayMode run 1:** 403 cases across the new class, BoardViewResolution,
  BoardViewSwap, SpecialEffectVisuals, BoardInputController, BoardBootstrap,
  BoardBootstrapSession, GameFlowNavigationAdversarial, FrameRateTiming and
  SceneTouchInput. Result: 398 passed, 2 failed and 3 expected timing skips.
  Both failures were mistakes in the new test class's own logic:
  - one expected the injected fault on the very next `Tick`, but the run was
    still inside the gap between conversions;
  - one pressed Skip after that iteration's run had already completed.

  No production code changed between runs.
- **Run 2,** the new class only: 9 of 9.
- **After the review fixes,** two new fault-injection cases were added:
  - a final redraw that fails after Skip;
  - a view whose initialization fails during a conversion or a refill. This
    checks the failing call directly and a whole run. Recovery leaves exactly
    64 views and 64 colliders, with nothing pending or orphaned.

  The follow-up run (CelebrationResolution 11, BoardViewResolution 56,
  BoardInputController 119, SceneTouchInput 80) passed 266 of 266.
- **What the tests cover:**
  - watched, skipped and budget-limited runs (budgets 0, 1, first pass − 1,
    first pass, first pass + 1 and the full need) all match a Core-only
    reference of the rules, including the next draw of both random streams;
  - conversions alone clear nothing;
  - a first pass that uses the whole budget starts no second pass;
  - the Board is never left partly refilled;
  - completion happens once;
  - cancelling during a refill, or refill interrupted after spawning,
    recovers exactly;
  - a replaced board is left untouched;
  - no sound is requested after Skip;
  - normal moves animate again afterwards.
- **Restart WatchList:** all four cases passed in every run; the `ba282de`
  trigger did not fire. There were no Input System, test-runner or FMOD
  entries. Afterwards SampleScene was clean and Editor preferences were
  unchanged.
- **Projected full regression:** **919 EditMode** and **558 PlayMode**
  passes, plus the three expected skips. The official baseline stays 1,398
  passes until the next full run.

**Evidence.** `Builds/Validation/Phase18_6/step3b_resolution/` (ignored):
- **Round 1:** 22 files, manifest SHA-256
  `095f4dd457573f870b78a2b919c6b3919c1810bb37aaf30ca1418f5372fcd24a`.
  It includes the failed run, the simulator source, compressed results and
  `analysis.txt`.
- **`followup/`:** 11 files, manifest SHA-256
  `4d1b770f52c6a2e11be6af026588bc06ec8dcd4829c4a1e501bd72e5b2713532`.

**Requirements carried into 3c.**
- **The owner loop** runs `while (run.Tick()) yield return null;` and then
  reads `State`:
  - **`Completed`:** apply `ApplyCelebration(run.Cleared,
    plan.UnconvertedMoves)` and reveal the outcome. This is the **only**
    state that earns a bonus.
  - **`Failed` or `Cancelled`:** reveal the outcome with the **original
    winning score**, even if the board drawing is incomplete after a failed
    redraw, and log the failure.
- **Lifecycle:** cancel the run in the owner's `OnDisable` and before
  `StartLevel`, and include a running celebration in `IsBusy`.
- **Audio:** stop the sound already playing on Skip (today Skip only stops
  new requests), and play the victory sound at the reveal.
- **Skip triggers:** the six-second timeout calls `Skip`, and Android Back
  skips. No hard six-second guarantee is claimed before measuring on a
  device.
- **Seed:** choose the production seed for the celebration stream.
- **Timing note:** in a watched run, a parent step continues in the same
  frame its nested animation ends. That affects timing only, never results.

### 18.6 Step 3c — Celebration flow integration (2026-12-22)

Claude implemented this checkpoint. Codex approved it ("APPROVED WITH
RECOMMENDATIONS", no blocking defects), and the coordinator accepted it.
Commit: `990cf95` (production code and its tests together).

**Scope.**
- **Production:** `BoardBootstrap`, `GameFlowController`, `LevelHudView`,
  `GameSoundEffects`, and the new `VictoryCelebrationView`.
- **Unchanged:** Core, `BoardResolutionRunner`, `CelebrationRun`, scenes,
  prefabs and version fields.
- **SampleScene** assigns no celebration view yet, so production still shows
  the outcome immediately until 3d wires the view. The integration is
  exercised through test fixtures only.

**Seed.** The dedicated celebration stream is
`new System.Random(unchecked(definition.Seed ^ 0x0CE1EB8A))`, recreated in
every `StartLevel`. The refill (`Seed`) and targeting (`Seed ^ 0x5EED1234`)
streams are created exactly as before. The celebration stream is drawn only
when a win plans its conversions, so pre-victory gameplay and Restart replay
are unchanged.

**State transitions and ownership.**
- **At the winning move,** still inside the move lock, Bootstrap decides
  whether to celebrate: a view must be assigned, and there must be moves left
  or specials on the board.
  - If so, it plans the conversions, creates the run without stepping it,
    holds the outcome card and shows the view.
  - The flow then saves progression and enters `GameFlowMode.Celebrating`.
    Without a celebration it enters `Outcome` as before.
- **Bootstrap owns the run** through a coroutine. It yields once, then calls
  `Tick` every frame, so the first celebration step comes a frame after the
  save.
- **Three end paths:**

  | Path | When | Bonus | Outcome shown | Victory sound | Flow told |
  |---|---|---|---|---|---|
  | reveal | the current run stops: Completed, Failed, or Cancelled by an outside redraw | Completed only | yes | once | yes |
  | replacement | `StartLevel` during a celebration | no | no | no | no |
  | teardown | `OnDisable` | no | no | no | no |

- **Every path** cancels the run, ends sound suppression and hides the view.
  Each cleanup step is isolated by its own try/catch. The fields are cleared
  first, so a second call finds nothing to end.
- **Stale and duplicate completions** are ignored twice: Bootstrap checks the
  run's identity, and the flow checks it is still `Celebrating`.
- **Fallback:** if the celebration cannot start, the win shows the immediate
  outcome. If the flow's callback throws, the run is dropped and the card
  released before the exception continues.

**Progression and scoring.**
- Progression is saved synchronously at the win, once, before the first
  celebration step. Closing the app mid-celebration keeps the level
  completed. No progression migration was needed.
- **Completed:** `ApplyCelebration(run.Cleared, plan.UnconvertedMoves)` runs
  once, and the reveal shows the final score.
- **Failed or Cancelled in the current session:** no bonus, the winning score
  is kept, the failure is logged, and the player can continue. A failed final
  redraw still reveals.
- The moves counter shows the real remaining moves. The final level still
  offers "All Levels Complete" with Play Again.

**Outcome hold and input isolation.**
- `LevelHudView.HoldOutcome` keeps the outcome card, its dimmer and its
  buttons hidden and non-interactable until the reveal.
- `IsBusy` includes the celebration. The run is created inside the original
  move lock, so there is no unlocked frame between the move and the
  celebration.
- Restart, Settings, Leave, Main Menu, Next, Retry and Play Again are refused
  in `Celebrating`.

**Skip, timeout and audio.**
- `SkipCelebration()` is shared by Android Back, the view's Skip request and
  the timeout. A repeated request is harmless.
- **Timeout:** 6 s of frame time from the first step requests Skip once. It is
  independent of the 24-round budget, which is unchanged. This is not a hard
  6-second guarantee, and mobile cost was not measured.
- **Audio:** `GameSoundEffects.SetSuppressed(true)` on Skip stops both slots
  and drops later requests. Suppression is temporary, never saved, and ends on
  every path before the reveal. The saved Sound preference, mute and listener
  volume are untouched.
  - A celebrating win plays the victory sound once, at the reveal.
  - A non-celebrating win plays it immediately.
  - Stale and torn-down sessions never play it.
  - Loss audio is unchanged, and there is no music.

**Initial failure and correction.**
- **Run 1** of the focused set passed 516 of 517.
  `Celebration_FinalLevelWithZeroMoves_FiresTheSpecialsLeft_ThenOffersPlayAgain`
  read "Level Complete!" instead of "All Levels Complete".
- **Cause:** Bootstrap's reveal (`levelHud.Show`) overwrote the title the
  flow had set at the win.
- **Fix:** the flow re-applies its outcome title and action at the reveal
  through `ApplyOutcomePresentation`. The test and its assertion are
  unchanged. Codex confirmed the production assembly was rebuilt and the test
  assembly was not.

**Tests.** Focused PlayMode runs only. Core is unchanged, so no EditMode run
was needed.
- **The set:** 517 cases. BoardBootstrap 143, BoardInputController 119,
  BoardViewResolution 56, CelebrationResolution 11, CompactHudView 10,
  GameSoundEffects 14, LevelHudView 66, RegularHudView 11, SceneTouchInput 80,
  TallHudView 7.
- **Run 1:** 516 passed, 1 failed (above). **Run 2:** 517 passed, 0 failed,
  0 skipped, 129.7 s.
- **17 new cases:**
  - 15 in `BoardBootstrapCelebrationTests`, a new part of the
    `BoardBootstrapTests` fixture;
  - 1 in `GameSoundEffectsTests` (suppression);
  - 1 in `LevelHudViewTests` (the outcome hold).
- **What they cover:**
  - **Progression and scoring:** save before the first step, exactly-once
    save and bonus, reopen after an interrupted celebration, zero moves with
    and without specials, the final level, and watched-versus-skipped
    equality of tiles, rounds, passes, cleared lists and score;
  - **Flow and input:** the held outcome, no unlocked frame, refused actions,
    Back and view Skip, repeated Skip, the timeout, and no view assigned;
  - **Failure and lifecycle:** step failure, final-redraw failure,
    cancellation by an outside redraw, stale and duplicate completions,
    component disable, object deactivation, and session replacement;
  - **Audio:** stop on Skip, suppression and restore, one victory sound, and
    the saved mute.
- **Logged exceptions:** only the injected faults and two existing
  `GameSoundEffects` validation messages, all expected by their tests. There
  were no Input System, test-runner or FMOD entries.
- **Restart WatchList:** all four cases passed in both runs (positions 450,
  451, 485 and 486); the `ba282de` trigger did not fire.
- **Editor:** afterwards SampleScene was clean, Play Mode was off, and the
  11 Editor preference values were unchanged.
- **Projected full regression:** **919 EditMode** and **575 PlayMode**
  passes (558 + 17), **1,494** in total, plus the three expected skips. The
  official Release D baseline stays 1,398 passes until the next full run.

**Evidence.** `Builds/Validation/Phase18_6/step3c_flow/` (ignored): both runs'
results, log slices and summaries, the reviewed diff and new files. 13 files,
manifest SHA-256
`53002c3f9c23896fa7f36b16e7fc03bf32789a2735228a1e74fe0dce9daf9914`.
`ProjectAuditorSettings-restoration.txt` was added afterwards, outside the
manifest.

**Unrelated Project Auditor modification.**
- **What happened:** just after run 2, Unity's Project Auditor rewrote
  `ProjectSettings/ProjectAuditorSettings.asset`, appending a duplicate
  settings object. Only the YAML identifier differed, and the change added
  trailing whitespace.
- **Handling:** it was kept out of the 3c work and saved as evidence. With
  approval, after confirming the diff was byte-identical to the saved copy,
  that single file was restored from HEAD. The duplicate was never committed.

**Codex review and deferred observations.**
- **P2, accepted as a documented limitation:**
  - **The case:** if Bootstrap is disabled during a celebration and later
    re-enabled in the same session, the run has been cancelled, the outcome
    stays held, and the flow stays in `Celebrating`, where Back has nothing to
    skip.
  - **Why it is accepted:** no current production route disables Bootstrap
    temporarily. The teardown policy stays, and no re-enable recovery was
    added.
  - **Rule for 3d:** never disable `BoardBootstrap` or its GameObject to show
    or hide celebration UI.
- **P3, deferred test-strength improvement:** the step and redraw fault cases
  expect any exception message (`LogAssert.Expect(LogType.Exception,
  new Regex("."))`). The saved logs show the intended exceptions. Matching the
  missing-view and missing-prefab messages explicitly is deferred; the
  accepted tests were not changed or rerun.

**Remaining for 3d.**
- The GALACTIC BONUS banner and Skip button.
- Responsive layout across the Compact, Regular and Tall tiers.
- SampleScene wiring of the view.
- The shared `SceneTouchInputTests` completion helper through the real Skip
  route.
- Production-scene coverage of a genuine winning move and the Skip touch.

### 18.6 Step 3d — Galactic Bonus UI and scene wiring (2026-12-22)

Claude implemented this checkpoint. Codex's first review required one layout
correction (P2, below); after it, Codex gave an independent "APPROVED", and
the coordinator accepted it. Commit: `2375c04` (production code, scene and
tests together). The owner's personal visual acceptance is still pending.

**Scope.**
- **Production:** `VictoryCelebrationView` (the bar), `BoardBootstrap` (+6
  lines: validates an assigned view at `StartLevel` and passes the plan's
  Beam count and unconverted moves to `Show`), and SampleScene.
- **Unchanged:** Core, scoring, the round budget, the seeds,
  `BoardResolutionRunner`, `CelebrationRun`, `GameFlowController`, audio, the
  HUD scripts, `SafeAreaLayout`, board geometry, Project Settings and version
  fields.

**Visual design.**
- **Placement:** during a celebration a compact GALACTIC BONUS bar takes the
  bottom button row's place: the same position and height, as wide as the top
  HUD. The gap between the HUD and the board is only about 22 u in Compact
  1080×1200 and Tall, so a separate banner would cover the board. The board
  and the top HUD stay fully visible, and there is no dimmer.
- **Banner:** "GALACTIC BONUS" in Fredoka with the Title material and the
  main-menu title gradient, on the lilac-tinted Compact HUD shell with its
  shadow. The detail line reads "+N Beams", "+N Beams · +P points",
  "+P points" or "Remaining specials fire"; it never shows a zero reward.
- **Skip:** a copy of the outcome card's button (same sprites and
  sprite-swap states) with a 144 u touch target through `raycastPadding`. It
  requests the skip once per showing and then disables itself; Android Back
  still skips, and repeated requests are harmless.

**Scene wiring (no feature flag).**
- `LevelHud/VictoryCelebration` holds the view, after `BottomControls`. Its
  content (`CelebrationBar`) is inactive outside a celebration. Only the
  content is shown and hidden; `BoardBootstrap`, the flow and their
  GameObjects stay enabled, as the 3c rule requires.
- A new CanvasGroup on `BottomControls` hides Settings and Restart and blocks
  their input during a celebration; `Hide` restores it.
- Skip's image is the only raycast target in the bar; the decorative shell,
  shadow and texts do not block raycasts.
- **Scene diff against `e2cf393`:** 33 new YAML documents and 3 changed ones
  (Bootstrap's `celebrationView` reference, the `BottomControls` component
  list, LevelHud's child list). Each Editor save also rewrote TMP colour
  caches on the two gameplay button labels; that drift was discarded, and the
  committed scene keeps HEAD's document order. Unity's eight blank `m_Name: `
  fields keep Unity's format.

**The 544 u correction.**
- **Problem (Codex P2):** at the 544 u Compact safe area the bar is 472 u.
  With Skip at 268 u, a 24 u gap and 28 u text insets, the banner text had
  124 u, while "GALACTIC BONUS" needs 234 u at its 28 pt minimum. The regular
  geometry needs a bar of at least 582 u.
- **Correction:** below a 600 u bar the view narrows Skip to the gameplay
  buttons' 220 u minimum (`HudTierLayout.MinButtonWidth`) and uses a 16 u gap
  and 16 u insets. The scene's auto-size minimums dropped from 28 to 22 pt
  (title) and 20 to 16 pt (detail). Skip keeps its 112 u height, so its touch
  target stays 144 u. Wider bars keep exactly their earlier values.
- **Layout pass:** the bar recalculates only when the top HUD width or the
  button row's position or height changes; `Show` forces one pass.
- `ValidateConfiguration` also checks the hierarchy: both texts directly in
  the banner, the banner in the content, and Skip directly in the content.

**Layout measurements (run 2, Canvas units).**

| Layout | Narrow | Bar | Banner | Skip | Title | Longest / specials-only detail | Gap to board |
|---|---|---|---|---|---|---|---|
| Regular 1080×1920 | no | 1008×136 | 716 | 268×112 | 52 pt | 30 / 30 pt | 120 |
| Tall 904×1860 (synthetic) | no | 832×144 | 540 | 268×112 | 52 pt | 30 / 30 pt | 22.1 |
| Compact 1080×1200 | no | 860.5×112 | 568.5 | 268×112 | 48.9 pt | 28.8 / 28.8 pt | 21.8 |
| Compact 700 u | no | 628×112 | 336 | 268×112 | 33.5 pt | 25.5 / 27 pt | 242.6 |
| Compact 544 u | yes | 472×112 | 236 | 220×112 | 24.4 pt | 18.6 / 19.7 pt | 582.5 |

The longest message is "+12 Beams · +1800 points". In every layout the test
checks that the bar and Skip's touch area stay inside the safe area and clear
of the board panel and the top HUD; the 144 u touch target, and a raycast at
Skip's centre hitting Skip; the unchanged button-row geometry; and that both
messages stay on one line, without overflow, with every glyph inside the
banner and no overlap between the lines.

**Tests.** Focused PlayMode runs only; Core is unchanged.
- **The set:** BoardBootstrap 143, CompactHudView 10, LevelHudView 66,
  RegularHudView 11, SceneTouchInput 83, TallHudView 7,
  VictoryCelebrationView 11.
- **Run 1 (before the correction):** 330 passed, 0 failed, 0 skipped, 78.6 s.
- **Run 2 (after it):** 331 passed, 0 failed, 0 skipped, 80.0 s, with the
  Editor unfocused (the MCP test runner disables throttling during a run).
- **14 new cases:**
  - **3 production-scene cases:** a real winning touch (saved first, locked
    with no gap, only the real Skip touch ends it, outcome after); the final
    level reaching "All Levels Complete" after Skip; the five-layout check
    above.
  - **11 view cases:** the six `DetailText` forms, negative input and
    overflow, Show/Hide and following the row, the narrow-to-regular switch,
    one request per showing, and invalid input.
- **Adapted:** `SceneTouchInputTests` wins now finish through the real Skip
  button (`CompleteCelebration`); `BoardBootstrapCelebrationTests` uses the
  shared `TestCelebrationView` fixture. No assertion was removed or changed.
- **Logged exceptions:** only the expected 3c fault-injection messages.
- **Restart WatchList:** all four cases passed in both runs (positions 253,
  254, 288 and 289); the `ba282de` trigger did not fire.
- **Projected full regression:** **919 EditMode** and **589 PlayMode**
  passes (575 + 14), **1,508** in total, plus the three expected skips. The
  official Release D baseline stays 1,398 passes until the next full run.

**Evidence** (`Builds/Validation/Phase18_6/`, ignored; 51 verified manifest
entries in total):
- `step3d_ui/`: run 1, the first scene audit, and real Unity Play Mode
  captures (Android, 1080×1920 Game view, Very Low): a watched celebration
  GIF, a Skip GIF (one 4.86 s Editor pause shortened to 0.5 s) and layout
  stills. 32 entries, manifest SHA-256
  `c4dbb7d33ab4469a2ed256781bfab9b8d8b7e576a1a362690aef7f675b5473c2`.
  Entry 32 is not a file: it hashes the `capture/skip/` frames followed by
  the `capture/watched/` frames, each in name order, so a plain
  `sha256sum -c` reports it as missing.
- `step3d_ui/followup_544/`: run 2, the final implementation diff, the scene
  audit and three 544 u captures (the real message, the longest message
  written into the label for evidence only, and the outcome after Skip).
  19 entries, manifest SHA-256
  `75aca04434c425df804b120958bfb1f72c87a3f50a5320ad57cb7c605fb1c17c`.
- Each capture session's production startup saved `Match3.Progression.v2`;
  it was deleted every time, and the 11 Editor preference values were
  restored.

**Known limitations and open gates.**
- The 640 u outcome card still overflows at the synthetic 544 u safe area.
  This is the existing, separately documented limitation; 3d does not change
  it.
- Plain Play Mode advances only while Unity is in the foreground, so the
  captures needed the Editor in front. Nothing was changed to work around it.
- **Pending:** the owner's personal visual acceptance, watched-versus-skipped
  motion and timeout behaviour at real frame rates (18.6.3e), and physical S23
  validation and mobile cost, deferred until Release E.
- The P3 exception-message assertion improvement from 3c stays deferred.

### 18.6 Step 3e — Integrated celebration validation (2026-12-22)

Claude ran this validation-only checkpoint in the real SampleScene. Codex
reviewed it ("APPROVED WITH RECOMMENDATIONS", no blocking defects), and the
coordinator technically approved the Victory Celebration. No production code,
scene or test changed, and no automated tests were run. The owner's personal
visual acceptance is still pending.

**Method.**
- **Setup:** Unity Editor Play Mode; Android target, Very Low quality (vSync
  0), 1080×1920 Game view, Regular tier. Level 1 on its seeded board (goal: 25
  Red).
- **Fresh start for every run:** the first run of a Play Mode session starts
  through Play from the Main Menu; later runs start through the flow's
  `StartSession(0)`, the route Play Again uses. `Match3.Progression.v2` is
  deleted before each run.
- **Evidence-only conditions:**
  - specials are written into the Core board and rendered;
  - "typical" reaches 6 moves through 14 synthetic non-goal moves reported
    through the real move handler;
  - the win is a synthetic goal-completing move result through the same
    handler, as in the 3d capture;
  - Skip is a pointer press and release on the real Skip button through
    `ExecuteEvents`.
- **Scenarios:**
  - **typical:** 5 moves left after the win and one TNT → "+5 Beams";
  - **heavy:** 19 moves left, TNT, LightBall and Propeller → "+12 Beams ·
    +700 points";
  - **stress:** 19 moves left and 8 specials.
- **15 logged runs:** 3 typical, 5 heavy, 7 stress.

**How the celebration presents.**
- Core applies every Beam conversion at once. The view then shows them one at
  a time, `ConversionInterval` (nominally 60 ms) apart, each with its own
  creation sound.
- In the uncapped Editor the first activation pass started at about 0.32 s
  (typical) and 0.74 s (heavy).

**Watched versus Skip (uncapped Editor, about 900 fps).**

| Scenario | Watched: win to outcome | Skip release to outcome | Winning score / bonus / final | Moves |
|---|---|---|---|---|
| Typical | 2.248 s | about 1 ms (1.101 → 1.102 s) | 2500 / 5400 / 7900 | 5 |
| Heavy | 4.125 s | about 1 ms (1.101 → 1.102 s) | 2500 / 6100 / 8600 | 19 |

- The ~1 ms was observed on the next sampled frame; these measurements do not
  establish completion within the same frame.
- **Identical in each pair:** the final board (every tile view matches Core),
  winning score, bonus, final score and HUD values, moves, goal 25/25, saved
  progression 1, "Level Complete!" with Next Level and Menu.
  - *Correction (recorded with Step 3f):* HUD equality between watched and
    skipped was directly established for heavy only. The typical skipped
    run's HUD readback was not recorded. Board, score, moves and goal
    equality remains established for both scenarios.
- Across all 15 runs, the final boards and scores match within each scenario.

**Controlled timing at real frame rates (approved).**
- **Conditions:** uncaptured. `Application.targetFrameRate` was set to 60 or
  30 temporarily, with 20 settling frames, and the measured FPS was within
  ±10%. `captureDeltaTime` was 0, `timeScale` 1, and vSync unchanged.
- **Automatic Skip:** read from the `CelebrationRun` instance kept from the
  win and checked after the outcome.
- **Cleanup:** failure-safe; it restored the target to -1 and the timeout to
  6 s.

| Run | Measured FPS | Win to outcome | Automatic Skip | Rounds / passes / budget exhausted | Longest frame |
|---|---|---|---|---|---|
| heavy, 6 s timeout | 60.0 | 4.622 s | no | 3 / 1 / no | 36.1 ms |
| stress, 6 s timeout | 59.9 | 6.025 s | yes | 5 / 2 / no | 32.4 ms |
| stress, 30 s timeout (evidence-only) | 60.0 | 6.556 s | no | 5 / 2 / no | 28.8 ms |
| stress, 6 s timeout | 30.0 | 6.038 s | yes | 5 / 2 / no | 45.2 ms |
| stress, 30 s timeout (evidence-only) | 30.0 | 6.700 s | no | 5 / 2 / no | 46.2 ms |

- **Same results either way:** whether or not the timeout fired, every stress
  run cleared 64 normal tiles and ended with the same final board, bonus
  7100, final score 9600 and progression.
- **Why capped runs take longer:** the stress celebration takes 6.03 s
  uncapped, 6.56 s at 60 fps and 6.70 s at 30 fps. The time-based animation
  steps are rounded to the frames available.
- **The timeout:** it cut the capped stress runs 0.5–0.7 s early, and the
  final refill snaps into place as the card appears. It limits presentation
  time but is not a hard 6-second guarantee: the outcome came at 6.03–6.04 s.
- **Decision:** the 6-second timeout and the 24-round logical budget stay.
- **Frame times (Editor only):** uncapped, the longest frame was 16–21 ms and
  none exceeded 50 ms; at the 30/60 fps caps the longest frame was 46 ms.
  This does not measure device performance.

**Audio.**
- In all 15 runs, the victory sound started at the logged Outcome timestamp.
  On Skip, the playing special-effect sound stopped.
- **Unconfirmed Editor observation:** in the first win of one session, the
  victory source reported not playing for about 130 ms, around a 124 ms
  Editor frame stall, then playing again. The recordings contain no audio.
  Neither an audible restart nor a root cause is established, and no audio
  change is justified. It is carried into the physical S23 listening check.

**Visual review (Claude's observations; personal acceptance pending).**
- The bar and its detail line stay readable through active effects, and the
  Beam, TNT, LightBall and Propeller effects stay distinguishable.
- The first pass clears almost the whole board in all three scenarios, then
  the board refills and the outcome is revealed. The score jumps to its final
  value at the reveal.
- **Refill through the HUD (P2, separate presentation defect):** after a
  near-full-board clear, refill tiles start stacked above the board (up to
  7.8 cells above it) and pass behind the translucent level, goal, moves and
  score panels. Individual overlaps were about 84–113 ms in the uncapped runs.
  This is existing behaviour from `BoardView`'s refill. It does not affect
  celebration correctness and is to be addressed separately (18.6.3f).

**Evidence.** `Builds/Validation/Phase18_6/step3e_validation/` (ignored):
- `measure/`: the uncapped runs;
- `record/`: the capture runs, about 30 fps and irregular because of capture,
  so not timing evidence, plus the 30 s-timeout stress run;
- `timing/`: the five controlled runs;
- `recordings/`: four real-time MP4s (typical watched, heavy watched, heavy
  skipped, stress timeout; real capture timestamps, no shortened pauses, no
  audio), contact sheets, the refill crop and the driver template.

17 files, manifest SHA-256
`62e4bcebbdf05255cb0a46dd6aea3629618057e53d0c822f3b7436c5309535b0`.

**Run In Background.** The saved project setting stays off and there is no
standing exception. A session-only `Application.runInBackground` override may
be authorised separately for functional validation when there is a concrete
need, with failure-safe restoration and a check that the saved setting is
still off. Timing measurements and visual recordings stay foregrounded.

**Cleanup.**
- Play Mode off; frame-rate target -1; timeout 6 s.
- SampleScene clean; Run In Background off.
- Progression key deleted; the 11 Editor preference values restored.
- The repository was clean at `d879ace`.

**Remaining.**
- The owner's personal visual acceptance.
- 18.6.3f, board refill clipping (proposal stage).
- Physical S23 performance and listening checks (Release E).
- The full regression: projected 919 EditMode and 589 PlayMode passes
  (1,508) plus three expected skips. The official Release D baseline stays
  1,398.
- The deferred P3 exception-message improvement.

### 18.6 Step 3f — Board refill clipping (2026-12-22)

Claude implemented this step. Codex reviewed it independently ("APPROVED WITH
RECOMMENDATIONS"), and the coordinator technically approved it. No production
C#, Renderer2D, Project Settings or package changed. The owner's personal
visual acceptance is still pending.

**Problem.** After a large clear, `BoardView` stacks refill tiles above their
column. They passed behind the translucent HUD panels (the 3e P2 finding) in
the celebration and in ordinary play.

**Change: one permanent board-area SpriteMask.**
- `GameRoot/BoardClip`: placed right after `BoardPanel`, local position 0,
  scale 8.4 × 8.4. Its SpriteMask uses Sprite mask source, alpha cutoff 0.2
  and no custom sorting range. Nothing scripts it.
- `Assets/Art/Board/BoardClipMask.png`: a 4×4 white sprite, PPU 4 (1 world
  unit), FullRect, Point filter, Clamp, no mipmaps, uncompressed.
- **Geometry:** world bounds centred at (0,0), the grid's centre, and exactly
  8.4 × 8.4 units. That is the visible panel, not the 11.4-unit panel sprite
  that includes its shadow. `BoardCameraFitter` moves only the camera, so the
  same geometry fits every tier.
- `Tile.prefab`: only the root Tile SpriteRenderer changed, from None to
  VisibleInsideMask.
- **Stays None (unclipped):** SelectionHighlight, SelectionUnderlay,
  BoardPanel and every pooled effect renderer: pulses, Beam, Nova and Spectrum
  lines, Wisp flyers and trails, and sparks.
- **Why it is safe at the edges:** the largest effect pop is 1.2× (a half-size
  of 0.6 cell), inside the panel's 0.7-cell margin, so edge tiles are not cut.
- **Scene save drift:** Unity's save also rewrote three unrelated documents
  (two TMP colour caches and one prefab instance's layout overrides). It was
  discarded: the scene was rebuilt in HEAD's order with only the three new
  documents and `GameRoot`'s child entry.

**Test.** `SceneTouchInputBoardClipTests.cs` adds one production-scene
PlayMode test, `BoardClip_OneMaskCoversTheVisiblePanel_AndClipsOnlyTheTiles`.
It checks:
- exactly one SpriteMask, enabled, with a sprite and no custom range;
- its world centre and its 8.4 × 8.4 size, derived from the board's own
  cells;
- all 64 root tile renderers use VisibleInsideMask, and their highlight and
  underlay are None;
- after building the effect pool, every other sprite, line, trail and
  particle renderer in the scene, including inactive pooled ones, is None.

**Focused run.** 179 passed, 0 failed, 0 skipped (42.6 s, Unity focused):
BoardViewResolution 56, CelebrationResolution 11, SceneTouchInput 84 (83 + 1
new), CompactHudView 10, RegularHudView 11, TallHudView 7. All four Restart
WatchList cases passed, so the `ba282de` comparison trigger did not fire. The
log had no exceptions and no crash signatures.

**Rendering cost (Editor only).**
- **Conditions:** the same Editor session, Unity focused, a fresh Play Mode
  for each state, a settled level-1 board at Regular, Very Low quality,
  vSync 0. For "before", the HEAD scene and prefab were restored temporarily
  and then the 3f files were put back byte for byte. Five identical readings
  per state.

| State | Draw calls | SetPass | SRP Batcher draws | Dynamic batches (draws inside) | Active SpriteRenderers |
|---|---|---|---|---|---|
| Before (HEAD) | 88 | 20 | 65 | 0 (0) | 65 |
| After (mask) | 32 | 27 | 1 | 5 (63) | 65 |

- **Interpretation:** masked sprites leave the SRP Batcher and are batched by
  the 2D renderer instead. That saves 56 draw calls and costs 7 SetPass calls.
- **No total-batches figure:** `UnityStats` in this version does not expose
  one.
- **No mobile claim:** this does not show that mobile rendering performance
  improved. The real CPU/GPU cost is a Phase 19 profiling item.
- **Decision:** the permanent mask stays. Temporary refill-only masking or
  other rendering optimisation needs a demonstrated performance problem first.

**Frame Debugger limits.**
- **Comparison:** the masked board against the same session with tiles set to
  None and the mask disabled at runtime. Masking added two Renderer2D
  `RenderLoop.Draw` events (32 vs 30).
- **Why the runtime toggle is not the comparison:** switching back at runtime
  did not restore SRP batching, so the matched HEAD/3f pair above is the
  comparison of record.
- **Stale fields:** the per-event shader and batch-break fields read by script
  were stale (all reported UI/Default) and are not used as evidence. Only
  event names and counts are.

**Pixel and motion evidence.**
- **Method:** changed pixels in each frame against that sequence's first
  frame. A pixel counts as changed when its summed RGB difference exceeds 48.
  Measured in the HUD rect and in the gap between the HUD and the board.
- **Ordinary refill:** a Beam + Beam swap through the real pointer handlers,
  clearing a column and a row.
  - HUD: before 13,023, 5,368 and 14,676 changed pixels in the refill frames.
  - Gap: before up to 64,222.
  - After: zero pixels over the threshold in both regions during the refill.
- **Heavy celebration refill:** the 3e recording serves as "before".
  - HUD: before 134,385, 81,588 and 7,592.
  - Gap: before up to 70,436.
  - After: zero pixels over the threshold in both regions during the refill.
- **Remaining changes are expected and present before and after:**
  - the HUD text update (9,102 pixels both times);
  - the outcome dimmer (297,212 pixels both times);
  - effect glow reaching the HUD, at comparable levels (heavy: 177–515
    pixels after, 178–515 before).
- **Edge entry:** tiles enter progressively at the panel's top edge, part
  visible at first, with no popping. Seen at Regular, in the heavy
  celebration and in a Compact mid-refill capture. The Compact capture used a
  simulated 1080×1200 SafeArea inside a 1080×1920 Game view.
- **Selection:** a selected corner tile (0,7) is genuinely pixel-identical
  before and after (0 of 90,000 pixels changed), so its bracket and underlay
  are intact.
- **Effects:** Beam, Nova, Spectrum, the Wisp flight and trail, and the
  impact rings look the same before and after at matching frames.

**Evidence.** `Builds/Validation/Phase18_6/step3f_clip/` (ignored):
- `source/`: the tracked diff and the new files as tested;
- `tests/`: the focused results XML and log slice;
- `before/`, `after/`: the driver logs;
- `matched/`: the metric pair of record;
- `framedebugger/`;
- `visual/`: real-time MP4s (no audio), contact sheets, the pixel script and
  its output, and the selection, effects and Compact stills.

30 files, manifest SHA-256
`a87395ca555e0f9c910ea2debf68c3ed284ebe4d9bc5482c89227da6d582bb1a`.

**Cleanup.**
- Play Mode off; Frame Debugger disabled and its window closed;
  frame-rate target -1.
- SampleScene and Tile.prefab equal to the committed candidate.
- Progression key deleted; the 11 Editor preference values restored.
- Run In Background off.

**Remaining.**
- The owner's personal visual acceptance.
- **Physical S23:** a stencil-rendering check, plus the earlier performance
  and listening checks.
- **Phase 19 profiling:** the batching change and its real CPU/GPU cost.
- **Legacy Wisp flyer:** `SpecialEffectFeedback.CreateFlyer` runs only when
  the effect pool is absent. It does not copy the mask setting, and the test
  does not exercise it. Its default of None is the intended value.
- **The full regression:** projected 919 EditMode and 590 PlayMode passes
  (1,509) plus three expected skips. The official Release D baseline stays
  1,398.
- The deferred P3 exception-message improvement.

### 18.6 Step 4 — Background music (2026-12-23)

Background music was the final approved feature before feature freeze.
- **4a, audition:** three original procedural demos.
- **4b, integration:** the selected Cosmic Cruise loop, implemented by Claude.
- **Status:** Codex's independent verdict was "APPROVED WITH RECOMMENDATIONS",
  and the coordinator technically approved 4b. The owner accepted Cosmic Cruise
  as the production composition. The owner's personal listening and visual
  acceptance is still pending.

**4a — Audition and selection.**
- **The demos:** A Galactic Playground (104 BPM), B Cosmic Cruise (94 BPM) and
  C Stardust Groove (116 BPM).
  - Rendered offline by a deterministic, standard-library Python generator
    (the same approach as the SFX): no samples, vocals or third-party
    material.
  - Each demo 27–29 s, normalised to −18.0 LUFS.
- **Selection:** the owner chose B for long, relaxed sessions. A and C are kept
  as candidates for possible future menus, events or modes; nothing uses them.
- **Archive:** `Docs/Audio/Music/`, commit `5686b66`: the original WAVs, MP3
  listening copies, both generators, metrics and `MANIFEST.sha256`.
  - It sits outside `Assets`, so nothing reaches the build.
  - A folder-only `.gitattributes` keeps text provenance files LF on every
    checkout, so their LF hashes hold. A clean clone made with
    `core.autocrlf=true` verified all 12 entries.

**The production loop.**
- **Source:** `GenerateCosmicCruiseLoop.py` extends B to 32 bars at 94 BPM:
  81.702 s, 3,921,702 frames, 48 kHz, 16-bit stereo, SHA-256 `3d82d3e7…`.
- **Form:** theme, answer, a sparser bridge, theme return.
- **Seamless loop:** every event is rendered once and also placed one loop
  earlier and later, so reverb and echo tails wrap; there is no fade. Offline,
  the 8 s after the loop end match the loop start exactly, and the 4 s before
  the loop start match the loop end within 1 LSB.
- **Asset:** `Assets/Audio/Music/cosmic-cruise-loop.wav`.
  - Imported as Streaming, Vorbis quality 0.5, preserved sample rate, Preload
    off, stereo, with no Android override (Android inherits these settings).
  - Imported size: 1,467,328 bytes. This is an Editor import measurement
    with Android active, not the final Android package contribution, which is
    not yet measured. For comparison, quality 0.6 imported at 1.69 MB, 0.7 at
    1.90 MB and 1.0 at 3.89 MB.

**Preferences.**
- **One-time setup:** `SoundPreference.InitializeFrom` gives Music its own key,
  `Match3.MusicMuted.v1`, set up once from Sound:
  - fresh installation, or Sound On: Music On;
  - Sound Off: Music Off;
  - a valid saved Music value (0 or 1) is kept.
- **Invalid values:**
  - an invalid Music value, or a non-integer one, counts as missing: it is set
    up from Sound and overwritten;
  - an invalid Sound value keeps its existing meaning (On) and is never
    rewritten.
- **Independence:** the result is always saved, so afterwards the two settings
  are independent.
- **Unchanged keys:** the Sound key, the progression keys and `SaveMuted` are
  unchanged.

**GameMusic.**
- **The source:** one looping 2D AudioSource on the existing audio owner,
  `GameRoot`: gain 0.35, priority 0, Play On Awake off.
- **When music starts:** music is set up and may start only in
  `Initialize`. Production calls it from `Start`; tests call it from
  `sceneLoaded` with isolated keys, before `Start` runs. This addresses Codex's
  P2 finding on test isolation.
- **Runtime checks:** on enable, `GameMusic` checks that a music source and a
  clip are assigned, and that the source holds no other clip. A readiness flag,
  set only after those checks pass while enabled, means a disabled or
  misconfigured component cannot set itself up or play.
- **Not checked at runtime:** `GameMusic` does not check whether its source is
  also used by `GameSoundEffects`. The production-scene test checks that
  SampleScene has exactly three distinct AudioSources (special, shared and
  music) and that only the music loops.
- **Mute and lifecycle:**
  - mute pauses only the music; unmute resumes it, or starts it the first
    time;
  - disabling pauses it and re-enabling resumes it.
- **Continuity:** the flow never calls it, so navigation, outcomes, Settings
  and celebration Skip never restart it. There is no `DontDestroyOnLoad` or
  singleton.

**GameSoundEffects.**
- **Removed:** Sound mute no longer touches `AudioListener.volume`, and the
  stored previous volume is gone.
- **Kept:**
  - the gating;
  - stopping both sources on mute;
  - the lifecycle guard (renamed `canPlay` from `ownsListener`);
  - the source arbitration;
  - the temporary suppression;
  - the victory sound at the reveal.

**Settings.** A Music row directly under Sound, using the same button style.
- **Card heights:** 596 (Main Menu) and 752 (gameplay).
- **Labels:** "Music: On" or "Music: Off" from the actual state.
- **The toggle:** it plays the usual tick, which follows the Sound setting.

**Decoded playback (Codex P1).** `GetData` is not used on the Streaming clip.
- **Import checks (EditMode):** the source hash, the WAV header (PCM, 2
  channels, 48 kHz, 16-bit, 3,921,702 frames), the importer settings and the
  clip properties.
- **Real playback measurement:** a temporary harness recorded the final
  AudioListener output for 88 s during Editor Play Mode, with only the music
  playing.
  - **Validity:** a capture counted only with Unity focused throughout and no
    silent callback. The first attempt lost focus, was detected and was
    rejected.
  - **Result:** the valid capture aligns with the reference one DSP block
    after the logged position, with a fitted gain of 0.35059. The decode error
    is −30.1 dB relative to the signal, and there are no silent runs.
  - **Output peak:** 0.17337 FS, which is 0.4953 FS at unity gain (source
    0.4924).
  - **Loop boundary:** the capture covers the whole loop and crosses its
    boundary once. Near the wrap, the decode error (0.00126 FS RMS) and the
    sample step (0.0021 FS) are within the file's normal range.
  - **Harness removed:** the harness was removed afterwards.

**Headroom.**
- **Combined bound:** the SFX budget of 0.592133 FS plus the measured output
  peak of 0.1733658 FS gives **0.765499 FS** at gain 0.35, within the 0.80
  target with 0.0345 to spare. Codex verified this value independently.
  - The output peak already includes the source gain, because it was measured
    after the source volume.
  - Equivalently, the decoded peak of about 0.4953 FS at unity gain is below
    the 0.5939 FS limit for gain 0.35.
- **Repeated loop:** offline, two back-to-back passes of the loop are
  bit-identical. The continuous render matches the loop start for 8 s past the
  end, and the loop end within 1 LSB for 4 s before the start. In real decoded
  playback, the boundary was crossed with no gap or step outside the normal
  range.
- **Decision:** gain 0.35 stays. No compressor, limiter or ducking.
- **No speaker claim:** phone-speaker balance is not established by Editor
  measurement.

**Tests.**
- **EditMode, 34/34:** `SoundPreferenceTests` 14 (10 new), `MusicImportTests` 3
  (new), `SfxImportTests` 17.
  - The original 2026-12-22 run survives only as its MCP job summary (34/34,
    no failures). Its result XML was overwritten by the later PlayMode run
    (Codex P2).
  - One authorized focused repeat on 2026-12-23 passed 34/34, with 0 failures
    and 0 skips.
  - Its XML, log slice and tested-source hashes are in
    `tests/editmode_repeat/`. `SfxImportTests` and the SFX assets equal HEAD.
- **PlayMode, 345/345** (101.8 s, Unity focused):
  - BoardBootstrap 143, BoardViewResolution 56, CelebrationResolution 11;
  - CompactHudView 10, RegularHudView 11, TallHudView 7;
  - GameMusic 5 (new), GameSoundEffects 14, SceneTouchInput 88 (4 new).
- **Restart WatchList:** all four cases passed at positions 274–275 and
  311–312, so the `ba282de` trigger did not fire.
- **Changed listener checks:** assertions that expected Sound mute to silence
  the listener now check that the listener is never changed. Their mute, stop
  and lifecycle checks are kept.
- **Scene geometry:** the Settings check covers the Music row in eight
  distinct Compact, Regular and Tall safe areas, across nine layout
  applications. The final, repeated Compact layout checks the change back from
  Tall.
  - The card stays inside the safe area; for example, in Compact 1080×1200 the
    gameplay card spans y 224–976.
  - Every hit target is 480×144, or 432×144 when the safe area is 544 wide.
- **Projected full regression:** 932 EditMode and 599 PlayMode passes (1,531)
  plus three expected skips. The official Release D baseline stays 1,398.

**Real Unity evidence** (Unity focused):
- the menu toggles change only their own setting; Music Off pauses at a sample
  and Music On resumes from it;
- the music played without a restart through Play, gameplay Settings, a lost
  level and Retry, a win with the real Skip (SFX suppressed, music playing),
  Next Level and Main Menu;
- screenshots of Main Menu Settings in Regular, Compact and Tall, and of
  gameplay Settings in Regular and Compact.

**Privacy (local draft only).** `Docs/Release/PrivacyPolicy/index.html` now
describes:
- the separate Music setting;
- its automatic first save (Off if Sound is Off, otherwise On, unless a valid
  choice exists);
- the two settings' independence;
- older versions having only Sound;
- backup and restore;
- both retention references.

Not published. No Data Safety decision was made.

**Evidence.** `Builds/Validation/Phase18_6/`:
- `step4a_music_audition/`;
- `step4b_cosmic_cruise_loop/`, manifest `ba342bd9…`;
- `step4b_integration/`: 38 files, manifest SHA-256
  `27676b09e987f1a648f6f635c9fc27b8f62d7499e808db7748e00969c0f3e1bb`.
  - The original 34-entry manifest (`42e299e9…3400db`) is kept unchanged as
    `MANIFEST-original-34.sha256`.
  - The new entries are the EditMode repeat and the updated README.

**Remaining.**
- The owner's personal listening and visual acceptance (not yet given), then
  the approved commits.
- **Release E, physical S23:**
  - the loop seam;
  - the music and SFX balance on phone speakers;
  - mute combinations;
  - pause and resume after Home, the lock screen and the notification shade;
  - the victory sound and the earlier unconfirmed Editor interruption;
  - streaming decode cost;
  - the stencil and batching checks.
- **Phase 19 profiling:** the packaged size.
- Publishing the privacy update.

### 18.6 Step 5 — Idle move hint (2026-12-23)

The human approved this as the fifth and final Phase 18.6 improvement, a
narrow exception to the technical feature freeze. After five idle seconds the
game highlights one legal swap. It never selects, swaps, scores or plays a
sound. Codex reviewed it independently: APPROVED WITH RECOMMENDATIONS.
Implementation commit: `7f70b96`.

**Ranking.** `MoveHintPlanner` (Core) checks all 112 adjacent swaps and gives
each legal one the highest category it reaches:

1. completes the goal through its immediate resolution;
2. swaps two specials together;
3. creates a Spectrum;
4. creates a Nova;
5. creates a Wisp;
6. creates a Beam;
7. activates one special;
8. matches goal tiles;
9. any other legal match.

Ties go to more goal tiles (capped at what is still needed), then more normal
tiles cleared, then the lowest Y, then X, with the right neighbour before the
upper one. The result is deterministic. The planner uses no random numbers and
works on scratch copies, so the board and the gameplay RNG streams are never
touched.

**Estimation boundaries.** The planner counts only what is certain, so it can
undervalue a move but not promise too much:
- **Immediate results only:** no refill, gravity or cascade.
- **Order:** as in the game, special effects clear first, then surviving
  matches are read before gravity. Overlapping effects count once.
- **Chains:** if an effect hits another special, only the direct clears count.
  Surviving matches and new specials get no credit.
- **One Wisp:** its remote flight counts as one goal tile only when the
  targeting rules guarantee it. Goal-coloured matches then get no credit.
- **Two Wisps, or a Wisp with another special:** no remote tile and no match
  credit.

**Timing.** First hint after 5 s, a 1.5 s animation, then 5 s of quiet before
it repeats. Repeats reuse the cached move, so one idle period costs one scan.
Measured in Play Mode: 5.058 s, 1.503 s and 5.00 s.

**Presentation and invalidation.** `MoveHintView` sits on the `BoardBootstrap`
object and only reads the board, the input controller and the goal.
- **Drawing:** two cyan-white rings and one moving glow, using three reused
  renderers that are not parented to tiles. Tile transforms and colliders are
  never touched.
- **When it checks:** in `LateUpdate`, after input and UI clicks, so a hint
  that has just become stale is not drawn.
- **What cancels it:** a press, held gesture, selection, input lock, disabled
  input (Settings, prompts, outcomes, celebration), board re-render, new
  session, pause or focus loss. Each one discards the cached move and starts a
  fresh 5 s.
- **Supporting changes:** two read-only properties on `BoardInputController`
  (`InteractionCount`, `HasHeldGesture`) and an optional reference on
  `BoardBootstrap`.

**Planner cost (Editor, Mono).** These are not mobile measurements.

| Board | Legal moves | Median | p95 | Allocations per scan |
|---|---:|---:|---:|---|
| Ordinary, seed 42 | 16 | 0.52 ms | 0.55 ms | 3,232, about 128 KB |
| 13 specials | 48 | 0.44 ms | 0.46 ms | 3,087, about 122 KB |

**Tests.**
- **EditMode `Match3.Core.Tests`: 582/582**, 18 of them new.
  - The first run was 581/582: one new test board had rows of unequal length.
    The fixture was corrected and the planner was not changed. The first XML is
    kept.
  - A 60-seed test plays each hint through the real rules and checks that it
    delivers at least what was promised.
- **Focused PlayMode: 357/357** (148.5 s, Unity focused): SceneTouchInput 95
  (7 new), BoardBootstrap 143, BoardInputController 119.
- **Restart WatchList:** all four cases passed at positions 286–287 and
  330–331, so the `ba282de` trigger did not fire.
- **Seeded equivalence, actual coverage:** one test plays four moves from the
  same seed with the hint view on and off. The board, score, moves, goal and
  the next refill, targeting and celebration RNG values are identical.
  - The test picks its moves with the planner in both runs. It therefore shows
    that the hint view changes nothing, but its disabled run is not free of
    planner calls.
- **Projected full regression:** 932 + 18 = 950 EditMode and 599 + 7 = 606
  PlayMode passes (1,556), plus three expected skips. The official Release D
  baseline stays 1,398.

**Deferred observations (Codex P3, not blocking).**
- **Held touch after a swipe:** a finger kept down after a swipe may outlive
  the tracked gesture, so a hint could appear while it is still down. This was
  read from the code and is not confirmed. It is on the S23 checklist.
- **Equivalence test:** a stronger version would record the moves once and
  replay them in the disabled run without calling the planner. The current test
  stays as it is.

**Evidence.** `Builds/Validation/Phase18_6/step5_move_hint/` (ignored): 22
entries, manifest SHA-256
`07c20f824d62b76da690caf8343fbd21a0d4556485eb6eaeaebf77ecfeab677b`. It holds
the tested source, test results, log, a recording of a real-time hint and
stills.

**Remaining.**
- The owner's personal visual acceptance (not yet given).
- **Release E, physical S23:**
  - hint visibility and timing;
  - cancellation, including the held touch above;
  - visible hitching when a hint is calculated;
  - pause and focus behaviour.
- **Phase 19 profiling:** planner CPU time, managed allocations and possible
  GC spikes.

### 18.6 — Final technical feature freeze (2026-12-23)

All five approved improvements and the refill-clipping correction are
technically complete:
1. objective-aware targeting;
2. special-item visual effects;
3. the Victory Celebration, with board refill clipping (3f);
4. background music;
5. the idle move hint.

No further features are authorized. Only concrete defects, release blockers
and required release-readiness work may justify changes. The outstanding
personal acceptances, S23 checks and Phase 19 profiling items above and in the
earlier steps stay open.

**Push record.** On 2026-12-23 at 02:18:13 (UTC+3) a push moved `origin/main`
to `61988c4`. Who ran it is unconfirmed. The Step 5 commits are local.

### 18.6 Step 6 — Full regression at `ef12ca4` (2026-12-23)

**Official baseline: 950 EditMode passes, 606 PlayMode passes, three expected
Explicit skips and zero failures, for 1,556 passes.** The human accepted it on
2026-12-23 after Codex's final independent APPROVED verdict. The Release D
baseline of 1,398 passes at `9e91bc8` stays as historical evidence.

Tested commit: `ef12ca434894115b2fdf9b895dc594e92d2d01c0`, with a clean tree.
Each suite ran once, EditMode first, without reruns, on Unity 6000.5.10f1 at
Android/1080×1920. Each XML file and log slice was saved before anything could
overwrite it. PlayMode ran with Unity in front.

| Suite | Window (UTC) | Total | Passed | Failed | Skipped | Inconclusive | Duration |
|---|---|---:|---:|---:|---:|---:|---:|
| EditMode | 10:56:38–10:56:48 | 950 | 950 | 0 | 0 | 0 | 10.4 s |
| PlayMode | 10:59:23–11:02:19 | 609 | 606 | 0 | 3 | 0 | 176.2 s |

The skips are the expected `[Explicit]` `FrameRateTimingTests` cases:
- `Animations_AtReal30Fps` and `Animations_AtReal60Fps`: "Real-time
  hardware-dependent validation; select this test explicitly."
- `Animations_AtReal120Fps`: "Requires an Editor/display that can actually
  deliver 120 fps."

**Case reconciliation** against the Release D XML, by full name and
multiplicity:
- **EditMode:** 858 − 0 + 92 = 950 (947 unique names). The three known
  duplicate `System.String[]` pairs are unchanged.
- **PlayMode:** 543 − 3 + 69 = 609, a net gain of 66. The three removed cases
  are approved renames in `GameSoundEffectsTests` (`6be4004`), made when Sound
  mute became SFX-only:
  - `InvalidConfiguration_IsRejectedBeforeListenerOwnership` (`sharedSource`
    and `victory`) is now `InvalidConfiguration_IsRejectedBeforePlaybackIsAllowed`;
  - `InitialPreferenceAndReenable_ApplyMuteAndRestoreTheVolumeOnRelease` is
    now `InitialPreferenceAndReenable_ApplyMuteWithoutTouchingTheListener`.

**Restart WatchList.** `GameplayConfirmation_…(Restart, False/True)` passed at
positions 515–516 of 609, and `Restart_HeldAcrossTierSwitch_…(False/True)` at
559–560. The trigger did not fire, so no `ba282de` comparison was made. It
remains in force if the assertion recurs.

**Seed-93 recovery.**
`Seed93Swipes_RecoveryFinishesInsideTheLockedProductionCallback`, which failed
once in Phase 18.4.3, passed at position 118.

**Console.** It was not free of warnings or errors:
- **14 deliberate validation exceptions (PlayMode).** Each was traced to a
  passing fault-injection or invalid-configuration test: `SafeAreaLayoutTests`
  9, `GameSoundEffectsTests` 2, `GameMusicTests` 1 and the `BoardBootstrap`
  celebration tests 2.
- **24 "There are no audio listeners in the scene" warnings (PlayMode).** They
  are associated with isolated test fixtures. No production audio defect was
  identified.
- **2 expected camera-fitting warnings (PlayMode):** "Board camera fitting
  paused".
- **1 Unity MCP WebSocket warning (EditMode).** It comes from Editor tooling,
  not game code.
- **No known Input System error or crash signature** in either log slice:
  `statePtr`, `KEYS`/`TSCR`, `Cached unprocessed value`, `PlayModeRunTask`,
  `NullReferenceException` or FMOD. All WatchList entries stay open.

**Tested source.** All 667 Git entries under `Assets`, `Packages` and
`ProjectSettings` at the tested commit are listed in `tested-tree.txt`. Codex
verified them independently.

**Editor and preferences.** The run started from the state the owner left, not
from the older eleven-value baseline, and ended in the same state:
- **Editor:** Play Mode off, SampleScene unmodified, Run In Background off,
  Android target.
- **Preferences:** `Match3.MusicMuted.v1` = 0, `Match3.Progression.v2` = 2,
  `Match3.Progression.v1` = 1, no Sound key, 13 registry values.

**Evidence.** The ignored
`Builds/Validation/Phase18_6/step6_full_regression/` has 18 entries, all
verified. The 22 Step 5 entries also still verify.
- `SHA256SUMS.txt`: `f1906fad03d4c2922911375ce2ecbdca50b1d0d934a589a2a058d9e8c3950f12`
- `EditMode.xml`: `a7131e38f3028ed60c3735a7a78afc604f9193dd49b0936448a134073faa80b9`
- `PlayMode.xml`: `09ccebfcac5c9bbe8862615c9e2027f4ab2aef50dbc929d5dd831f8eb8bff0b2`

**Feature freeze confirmed.** Phase 18.6 engineering and regression validation
are complete. No feature may be added before Release E; new requests go to the
post-release backlog. Both Step 5 P3 observations stay deferred.

**Remaining Release E gates.** Each needs separate human approval.
1. The owner's personal visual and listening acceptance (pending).
2. A push of the local commits after `61988c4`.
3. **Release E `0.2.0 (6)`, proposed:**
   - confirm in Play Console that version code 6 is unused;
   - approve the version change;
   - build and verify the signed AAB.
4. Internal Testing upload, then the in-place S23 update and the physical
   checks listed in Steps 2–5.
   - Progress stays in `Match3.Progression.v2`. The code 4 → 5 reset was the
     only one; this release must not add another.
5. Publication of the local privacy-policy update.
6. The Data Safety decision, with the Play protection and telemetry readback.
7. Updated store listing and screenshots.
8. Closed Testing promotion of the same verified artifact.
9. Phase 19 performance profiling.

### 18.6 — Owner's personal acceptance (2026-12-23)

The owner explicitly accepted Phase 18.6 on December 23, 2026, after
completing all 13 items of the personal acceptance checklist in the Editor.
Personal visual and listening acceptance is complete. It covers:
- the move hint: timing, visibility and cancellation;
- the Victory Celebration: special-item conversions, visual effects and Skip;
- board refill clipping and progressive tile entry;
- Cosmic Cruise at gain 0.35, and the music and SFX balance;
- the independent Sound and Music controls, and the updated Settings;
- the victory stinger and music continuity.

The owner also explicitly accepted the 1,556-pass baseline (Step 6). This
entry is the record of that acceptance.

**Status.** It supersedes the pending personal acceptances in Steps 2–6 and
closes the first two Step 6 gates. The physical S23 acceptance is still
pending, along with the other Step 6 gates. The feature freeze stays active.

**Push record.** The owner confirmed making both pushes to `origin/main` on
2026-12-23 (UTC+3): 02:18:13 to `61988c4`, and 15:16:00 to `f68231b`. This
resolves the unconfirmed operator noted under the feature freeze.

## 5. Parallel Phase 17 work (independent of Phase 18)

- Recruit **12 or more** independent eligible testers each continuously opted in for **14 days** before production-access application; prefer 15–20 for buffer and real feedback. Current checkpoint from the handoff: **1 non-owner opt-in**. Count is a time-sensitive operational fact and must be rechecked, not assumed unchanged.
- Complete Step 17: a second-device Closed-track install (LG G7 if compatible), using a distinct account that has never joined Internal. This is also the G7's code 4 baseline for 18.5. The S23 stays on Internal. Installer/certificate checks support but do not alone prove track eligibility.
- Review Play pre-launch report availability, Android vitals and Policy status. Report absent code-4 pre-launch report as `EXTERNAL / DEFER`; do not imply an unrun report passed. The earlier idea of uploading the next build straight to Closed for a report is superseded by the Internal-first rule in 18.5.
- Capture feedback themes anonymously; only bring new work into Phase 18 after scope/priority approval. Preserve confidential tester identities outside the repository.
- Phase 17 stays open until its documented milestones and `PHASE17_SUMMARY.md` are complete. Test submission/approval/publication/opt-in/14-day qualification are separate milestones.

## 6. Step report format and approval checklist

Every step ends with:

1. **Changes and rationale** — exact files/scene, what/why; or `no edits` for audit.
2. **Evidence** — test counts and known skips; screenshots with screen profile/insets; device route when applicable.
3. **Git** — focused commit hash(es), working-tree state, whether pushed (default no).
4. **Risks and rollback** — residual issues and cheapest safe revert.
5. **Human decisions required** — design choices or next-phase/build/Console gates; stop rather than assume approval.

**Review status for this file:** Claude's repository review and corrections applied and human-accepted 2026-11-22; Codex's independent assessment approved it with no blocking issues, and its two execution reminders (S23 progression record before the code 5 rollout; cue readability at actual rendered sizes) are included above. Approval covers executing the steps with their stops, not builds, uploads, installs or pushes.
