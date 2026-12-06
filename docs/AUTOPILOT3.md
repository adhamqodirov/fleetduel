# AUTOPILOT 3 — final cleanup, presentation materials, v1.0.1

Continue autonomously (read `CLAUDE.md`, `docs/HANDOFF.md`, `docs/AUTOPILOT.md` hard rules still apply). No confirmations between steps. Commit and push after each step. Keep HANDOFF.md/PROGRESS.md current.

## 1. Cleanup
1. **Player names.** Replace the generic "Opponent": each player gets an auto-generated nickname on first launch (e.g. «Капитан 4821» / "Captain 4821", localized prefix), editable in Settings (max 16 chars, trimmed, basic validation). Send it with the online match (store in the server match state, validate length server-side) and show both names on Placement/Battle/Result screens. Bot shows «Бот (лёгкий/умный)» / "Bot (Easy/Normal)". Update server tests, redeploy the module.
2. Delete the template leftover `Assets/Scenes/SampleScene.unity` (and its folder if empty) via the Editor/MCP, keep Build Settings correct.
3. Orphan Cloud Code modules (`FleetDuelModule`, `FleetDuel.CloudCode`): delete them if possible via the UGS CLI or Admin API with the existing credentials; otherwise add short click-by-click steps for the owner (in Russian) to the final report. Do not touch the live `SeaBattle` module.
4. Quick review pass over the whole codebase: remove dead code, TODOs that are done, unused usings; make sure no secrets/keys/project tokens are committed (check git history for anything sensitive and report it if found).

## 2. Presentation materials
1. **Screenshots** for README: in Play Mode at a phone resolution (1080×2400 portrait) capture main menu (RU), placement, battle mid-game with hits/misses on the sea, result screen, online room-code screen, settings with RU/EN. Save to `docs/screenshots/*.png` (LFS), embed in README.
2. **Demo video (optional, if quick):** use Unity Recorder (add package if needed) to record a ~60–90 s Play Mode session at 1080×1920 driven by the existing autoplayer: menu → auto-place → battle vs bot to the end → result. Save to `Builds/demo.mp4` (git-ignored). If it takes more than ~30 minutes of effort, skip it and say so.
3. **README polish:** short pitch, GIF/screenshot at the top, features (offline bot, online PvP with Cloud Code server authority, room codes, RU/EN), tech stack, architecture diagram (Mermaid: Core shared by client and Cloud Code module; IMatchSession with Local/Online implementations), how to build, how to deploy the module, tests (EditMode + xUnit counts), AI-assisted workflow note, credits.
4. **Interview notes for the owner — `docs/INTERVIEW_NOTES.md` in Russian**, 1–2 pages, plain language, with analogies to PHP/REST/Vue: what each layer does and why; why Core has no UnityEngine and is shared with the server; how the online match works step by step (auth → lobby → CreateMatch → SubmitFleet → Fire → polling); how cheating is prevented (server-only state, per-player views, validation); what MonoBehaviour/ScriptableObject/asmdef/Prefab are and where they are (or are not) used here and why UI is built from code; how tests are organized; known limitations and what I would do next (ranking, push notifications, ads/IAP, analytics). Add 10 likely interview questions with short answers.

## 3. Release v1.0.1
- Bump version to `1.0.1` (versionCode +1), build `Builds/FleetDuel.apk`, verify it exists and its size, update docs, commit, tag `v1.0.1`, push with tags.
- Final report in Russian: what changed, APK path, anything the owner must do manually (e.g. dashboard cleanup), where INTERVIEW_NOTES.md and the video are.
