# Roadmap — Fleet Duel

Milestones in order. Tick items when done; details live in PROGRESS.md.

## M0 — Project setup
- [x] Git, LFS, .gitignore, CLAUDE.md, doc skeletons
- [x] MCP for Unity package (pinned v10.3.0)

## M1 — Core rules + tests (AUTOPILOT A1)
- [x] Pure C# Core (`noEngineReferences`): Coord, ShipType, Ship, FleetLayout, RulesSettings, PlacementValidator, Board, ShotResolver, MatchRules
- [x] Seeded RandomFleetGenerator, ShotKnowledge
- [x] Bots: Easy (random), Normal (hunt & target with parity)
- [x] EditMode tests: placement incl. no-touch, hit/miss/sunk, already-shot, extra shot, win, bots finish games

## M2 — vs Bot (offline playable) (AUTOPILOT A2–A6)
- [x] Application layer: IMatchSession, LocalMatchSession, GameFlow, settings & statistics models (+ tests)
- [x] Infrastructure: Settings (PlayerPrefs), Statistics (JSON), synthesised SFX, Android haptics
- [x] Boot scene built by an Editor script; all UI built in code (uGUI + TMP)
- [x] Screens: Menu, Placement, Battle, Result; Settings, Statistics, Pause popups
- [x] Juice: transitions, press feedback, ship snap, projectile, splash, explosion + shake, sunk reveal + auto-marking
- [x] Android APK via `Tools/FleetDuel/Build Android APK` (`Builds/FleetDuel.apk`, 37.5 MB, arm64, minSdk 25)
- [x] README

## M3 — UGS spike (auth + hello-world Cloud Code)
- [x] B0: .NET 8 SDK, UGS packages, `server/` module compiling shared Core + xUnit tests
- [x] B1: project linked, Auth/Lobby/Cloud Code/Cloud Save usable (verified from the Editor and the scripted client)
- [x] B2: anonymous sign-in, module deployed, `Ping` and match endpoints called

## M4 — Online PvP
- [x] Server: MatchService, Cloud Save state, lazy timeouts, 59 xUnit tests, deployed (module SeaBattle)
- [x] Client: OnlineMatchSession, Lobby quick match + friend room code, resume, reconnecting state
- [x] Two-player test matrix against the real services with the scripted second player (quick match, friend code, win, lose, forfeit, timeout, resume); real-phone background test pending

## M5 — Polish (animation, VFX, SFX, haptics)
- [ ] _TBD_ (most juice landed in M2)

## M6 — Release (APK, demo video, README)
- [x] v1.0.0 APK, README, tag `v1.0.0`
- [x] v1.0.1: player names, cleanup, screenshots, README, interview notes
- [ ] Demo video (needs the Unity Recorder package, not added)
