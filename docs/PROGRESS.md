# Progress Log — Fleet Duel

Newest entries first.

## Template

```
### YYYY-MM-DD
- Done:
- Decisions:
- Problems:
```

## Log

### 2026-12-05 — AUTOPILOT Phase A (offline game vs Bot)
- Done:
  - **A1 Core** (`Assets/_Project/Scripts/Core`, `noEngineReferences`). Coord, ShipType, Ship, FleetLayout, RulesSettings, PlacementValidator, Board, ShotResolver, MatchRules, RandomFleetGenerator and ShotKnowledge, plus bots Easy (random) and Normal (hunt & target with parity sized to the smallest remaining ship).
  - **A2 Application** (engine-free asmdef). IMatchSession, MatchView, LocalMatchSession (bot thinks for 0.6–1.0 s and can be paused), GameFlow state machine, GameSettings and PlayerStatistics.
  - **Infrastructure.** SettingsService (PlayerPrefs JSON), StatisticsService (JSON file in persistentDataPath, atomic write), synthesised SFX (SoundSynth + AudioService, 6 voices), HapticsService (Android VibrationEffect, no-op elsewhere).
  - **A3/A4 Presentation.** Bootstrapper composition root, App (canvas, navigation, popups, toasts, Android back button), screens (Menu, Placement, Battle, Result) and popups (Settings, Statistics, Pause). Also BoardView/ShipView, a tween runner, pooled effects (projectile, splash, explosion, confetti) and screen shake.
  - **Editor tools** (`Assets/_Project/Editor`). `Tools/FleetDuel/Rebuild Scenes`, `Apply Player Settings` (including a generated app icon) and `Build Android APK`.
  - TMP Essential Resources imported (`Assets/TextMesh Pro`).
  - **Tests:** 77 EditMode tests (63 Core and bots, 14 Application), all green via MCP.
  - **Play-mode check via MCP.** Menu → Placement (auto-place) → Battle. A scripted autoplayer used the real tap handler against the Normal bot. Screenshots verified hits, misses, sunk reveal, auto-marking and the HUD.
- Decisions:
  - **One scene (`Boot`) instead of Boot/Menu/Game.** Every screen is built from code at runtime, which is simpler and avoids prefab and scene YAML entirely. Screens fade between each other inside one canvas.
  - **No tween package.** A ~150-line `TweenRunner` (one Update loop, owner-bound tweens) covers our needs, so DOTween/PrimeTween were not added.
  - **No packages added in Phase A.** Input System, uGUI and TMP were already in the template.
  - **Sounds are synthesised at startup** (`SoundSynth`) instead of shipping WAV files. Sprites are generated procedurally (`Sprites`).
  - **`RulesConfig` ScriptableObject skipped for now.** `RulesSettings.Default` matches GAME_DESIGN §3. Layout constants live in the screens, and colours in `Palette`.
  - `IMatchSession.FireAsync` returns `bool`, not `ShotOutcome`. Results arrive via the `ShotResolved` event so bot and online flows animate identically. `SubmitFleetAsync` returns `bool`.
  - **Cells around a sunk ship** are returned in `ShotResult.SurroundingCells` (no-touch rule) and shown as "cleared". They are not recorded as shots.
  - Canvas: 1080×1920 reference, `Expand` match mode, inside a `SafeAreaFitter`.
- Problems:
  - `GetComponent<T>() ?? AddComponent<T>()` broke on Unity's fake-null and froze the battle after the first sinking. Fixed with `TryGetComponent`. The battle's animation queue now always continues even if an effect throws.
  - Overlapping colour/scale tweens on the same target could finish in the wrong order (turn pill showed teal on "ENEMY TURN"). Fixed by killing the previous tween handle.
  - The Editor throttles play mode when unfocused. For MCP play tests, set `Application.runInBackground = true` at runtime; this is not a project setting.
  - `git push` was blocked by the Claude Code permission classifier in this session. Commits are local and the owner needs to push (see HANDOFF).
  - **A5 APK:** the first build succeeded in ~6 min (`Builds/FleetDuel.apk`, 37.5 MB). Verified with `aapt`: package id, version, arm64-v8a, minSdk 25, and the VIBRATE permission. Unity's `summary.totalSize` (909 MB) is not the file size, so the builder now logs the real size.
  - Not yet tested on a physical device. The APK has only been inspected, not installed.

### 2026-12-04
- Done: repository setup (git, LFS, .gitignore/.gitattributes), CLAUDE.md, doc skeletons; ARCHITECTURE.md layout updated (Unity project at repo root).

## Manual test checklist

_TBD (two-device online checklist goes here)._

### Offline smoke test (bot)
1. Launch → menu animates in; Settings toggles persist after restart.
2. Play vs Bot → drag each ship; invalid spot shows red and snaps back; tap rotates; Auto/Clear work; READY only when all 5 placed.
3. Battle → tap fires; repeated cell is refused; hit keeps the turn; bot replies after ~1 s; sunk ship revealed with surrounding cells marked.
4. Pause → Resume continues; Surrender shows DEFEAT.
5. Result → Rematch starts a new placement; Statistics counts the game.
