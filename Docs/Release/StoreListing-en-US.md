# Galaxplode store listing — en-US (default)

Source of truth for Play Console → Grow users → Store presence → Main store listing (Phase 17 Step 14). Copy each field exactly. Every claim was checked against shipped Release C `0.1.0 (4)`; change the text here first if the game changes.

Phase 18.5 update (2026-12-17): the level-count wording now describes the twenty-level code-5 candidate. The live Play Console listing still shows the code-4 text ("six"). Update it there only after code 5 is available to testers, under the store-listing accuracy check that gates Closed promotion.

Phase 19 note (2026-12-24): Release E `0.2.0 (6)` is published to Closed testing, as confirmed by the owner. The repository does not record whether the live listing text was updated. The four screenshots listed below still show Release C `0.1.0 (4)` and no longer match the game.

## App name (30 max)

```text
Galaxplode
```

## Short description (80 max; 77 used)

```text
Match colorful gems, unleash cosmic powers and complete 20 fun puzzle levels!
```

## Full description (4000 max)

```text
Galaxplode is a casual match-3 puzzle game. Swap neighboring gems to line up three or more of the same color, and collect the gems each level asks for before you run out of moves.

What's in the game
• Twenty levels, each with its own gem goal and move limit
• Four special gems made from bigger matches:
  – Beam Crystal (four in a line) clears a full row or column
  – Wisp (a 2×2 square) clears a cross around itself, then flies to another target
  – Nova Gem (an L or T shape) clears a 5×5 area
  – Spectrum Core (five in a line) clears every gem of one color
• Your level progression is saved on your device, so you can continue from your next unlocked level.
• Offline gameplay: no account, no ads and no in-app purchases

Galaxplode is an early version and is still in development.
```

## Graphics

| Asset | File |
| --- | --- |
| App icon, 512 × 512 | `Docs/Art/Store/PlayStoreIcon-512.png` |
| Feature graphic, 1024 × 500 | `Docs/Art/Store/FeatureGraphic-1024x500.png` |
| Phone screenshots, 1350 × 2400 (9:16), upload in this order | `Docs/Art/Store/Screenshots/01-SpecialGems.png`, `02-LevelStart.png`, `03-AllLevelsComplete.png`, `04-MainMenu.png` (provenance in `Docs/Art/README.md`) |

## Claim evidence

| Claim | Evidence in Release C |
| --- | --- |
| Twenty levels, each with a gem goal and move limit (code-5 candidate) | `Assets/Levels/InitialLevelCatalog.asset`: twenty entries, each with `goalTileType`, `goalTarget`, `startingMoveCount`; `LevelCatalogTests` pins the count and values |
| Special gems and their shapes | `SpecialCreationRules`: 2×2 square → Propeller (Wisp); run of 5+ → LightBall (Spectrum Core); run of 4 → Rocket (Beam Crystal); crossing runs → TNT (Nova Gem) |
| Special gem effects | `SpecialEffects.GetFootprint`: Rocket full row/column; TNT 5×5; Propeller cross-shaped footprint plus a remote target; LightBall every gem of one color |
| Level progression saved on the device | `ProgressionStore`: saves only the next unlocked level (or "all complete") in `PlayerPrefs` after an accepted win; no in-level session is saved. After all twenty levels the menu offers "Play Again". Code 5 saves under `Match3.Progression.v2`; code-4 progress (`v1`) is not carried over (one-time tester reset), and later updates keep v2 |
| Offline gameplay; no account, ads or purchases | Step 9 / Step 13 records: no account, no ads SDK, Ads/Purchasing disabled. Offline gameplay was verified on Release B; Release C has no runtime code changes. The Privacy link and Google Play checks can use the network. |

Deliberately absent: rankings, awards, multiplayer, leaderboards, daily content, larger level counts, device-support claims, future-content promises and child-directed wording (the declared audience is 13+).
