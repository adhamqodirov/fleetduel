# Handoff — Fleet Duel

Snapshot for the next session. Overwrite, don't append.

## Current state (2026-12-06)
- **Phase A (offline vs Bot), Part 1 polish (RU/EN, ship art, sea shader, icon) and the online PvP stack are implemented.** Code lives in `Assets/_Project/Scripts/{Core,Application,Infrastructure,Presentation}`; the Cloud Code module in `server/FleetDuel.CloudCode` (module name **SeaBattle**, net9.0).
- **Server is deployed** to the linked UGS project (environment `production`). Re-deploy after server changes with the Editor's Deployment API (see below). 74 xUnit tests: `cd server && dotnet test FleetDuel.Server.sln`.
- Online flow verified against the real services with `server/tools/second_player.py <PROJECT_ID> host|join CODE|quick [--mode play|idle|forfeit]` (scripted second player over REST).
- **v1.0.1 APK built**: `Builds/FleetDuel.apk` (versionCode 3, arm64-v8a, minSdk 25, labels Sea Battle / «Морской бой»). The build menu call times out over MCP but the build completes (~4 min).

## Next step
AUTOPILOT3 is complete (tag `v1.0.1`). Next: test on two real phones (random match, friend code, background/resume), then ranking, push, analytics.

## How to deploy the module
- `.ccmr` reference: `Assets/_Project/Server/FleetDuel.ccmr` -> `server/FleetDuel.CloudCode/SeaBattle.sln` (module-only solution; the editor publishes the whole solution, so the test project must stay out of it).
- Editor preference `DotnetPath` must be `/Users/adham/.dotnet/dotnet` (EditorPrefs key `DotnetPath`).
- The environment list must be loaded once per editor session: `Unity.Services.Core.Editor.Environments.EnvironmentsApi.Instance.RefreshAsync()`; otherwise the deploy fails with `Forbidden`.
- Deploy by running `DeployCommand.ExecuteAsync(items)` of the Cloud Code provider in `Unity.Services.DeploymentApi.Editor.Deployments.Instance.DeploymentProviders` (via MCP `execute_code`), or Window > Deployment. The new version needs a few seconds to take effect.
- After installing a new .NET SDK on macOS the `dotnet` muxer may be killed: `codesign --force -s - ~/.dotnet/dotnet`.

## Open issues
- Online matches were not yet tested on two real phones (background/resume).
- Demo video not recorded (needs the Unity Recorder package).
- Orphan module `FleetDuelModule` was deleted remotely; `SeaBattle` is the only module. Template `SampleScene` is gone.
- Removing assets via the Editor MCP `AssetDatabase.DeleteAsset` is blocked; use `git rm` for the file and its `.meta` together.

## How to resume
1. Read `CLAUDE.md`, `docs/AUTOPILOT2.md`, then this file.
2. Check `docs/ROADMAP.md` and `docs/PROGRESS.md`.
3. MCP play tests: enter play mode, `UnityEngine.Application.runInBackground = true` via `execute_code`, drive screens by reflection (`App.OpenOnline`, `MatchmakingScreen.CreateRoom`/`StartQuick`, `PlacementScreen.AutoPlace`/`OnReady`, `BattleScreen.OnEnemyCellTapped`). Use `FleetDuel.Presentation.UI.TweenRunner.Run(1e6f, …)` for an autoplayer.
