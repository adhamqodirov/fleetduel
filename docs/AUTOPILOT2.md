# AUTOPILOT 2 — polish + online PvP → final APK

Continue autonomously from the current state (read `CLAUDE.md`, `docs/HANDOFF.md`, `docs/PROGRESS.md`, `docs/AUTOPILOT.md` first — all hard rules from AUTOPILOT.md still apply). Do not ask for confirmation between steps. Record decisions in PROGRESS.md, keep HANDOFF.md current so a new session can resume. Commit and push after each step that leaves the project compiling.

The owner played Phase A vs Bot on a real Android phone: gameplay works. Feedback to address is in Part 1. Then finish online PvP (Part 2). The goal is **one final APK** the owner installs and tests.

## Part 1 — Polish (do this first, it is independent of the owner)

### 1.1 Localization: Russian + English
- Implement a lightweight `LocalizationService` (no Unity Localization package): string keys → RU/EN tables in code or a JSON/ScriptableObject, `Language` enum, `LanguageChanged` event.
- Default language: Russian if `Application.systemLanguage` is Russian, Uzbek or another CIS language; otherwise English. Persist the choice in settings.
- Language switch in Settings (RU / EN segmented toggle) and a small RU/EN button on the Main Menu. Switching must update every visible text immediately (screens subscribe to `LanguageChanged`).
- Translate ALL user-facing text: menus, buttons, placement hints, turn indicator, toasts, result screen, statistics, settings, pause, online/matchmaking/errors. No hard-coded strings left in Presentation — grep to verify.
- **Cyrillic must render.** The default TMP font atlas may only contain ASCII. Create a TMP font asset from a font with Cyrillic glyphs (LiberationSans.ttf from TMP essentials has them) with **Dynamic** atlas population, set it as the default/fallback, and verify Russian text renders in Play Mode and in the APK (no squares).
- Write clear, natural Russian (short, game-like wording: «Расставьте корабли», «Готово», «Ваш ход», «Ход соперника», «Мимо», «Попадание!», «Потоплен!», «Победа», «Поражение», «Реванш», «Играть с ботом», «Играть онлайн»).

### 1.2 Better ship graphics
- Replace the current ship visuals with clearly ship-like top-down sprites: pointed bow, rounded stern, deck with details proportional to length (cabin/bridge, turrets or masts), subtle shading and outline, soft drop shadow on the water. Distinct look per ship size (2, 3, 4, 5). Rotate correctly when vertical.
- Hit cells on a ship show damage (burn mark + small looping fire/smoke); a sunk ship darkens/tilts and fades slightly.
- Option: if downloading works, you may use free CC0 assets from kenney.nl (e.g. Pirate Pack) for ships/explosions instead — record the source and license in README. Otherwise keep generating sprites in code/script. Either way the result must look consistent with the UI palette.
- Also refresh the app icon to match.

### 1.3 Sea effect on the board
- The board must look like **sea**, not a table of cells: an animated water background under each grid — gradient deep-to-lighter blue, slowly moving wave/noise pattern or caustics, gentle shimmer. Grid lines thin and semi-transparent on top; coordinates A–J / 1–10 readable.
- Miss: water splash + expanding ripple ring that fades. Hit: explosion + fire. Optional: subtle idle bobbing of own ships.
- Implement with a lightweight URP 2D-compatible shader (Shader Graph or hand-written unlit shader with scrolling noise) or animated UV on a tiling generated texture. Must stay at 60 FPS on a mid-range phone; no per-cell Update loops.

### 1.4 App name and icon
- Rename the game for players: display name **«Морской бой»** on Russian-language devices and **«Sea Battle»** otherwise. Do it with Android string resources (an `.androidlib` with `res/values/strings.xml` and `res/values-ru/strings.xml` overriding `app_name`, or the approach Unity 6.3 supports). If localized labels turn out problematic, use `Sea Battle` as Product Name and note it. Update all in-game titles/logos (main menu title in RU/EN via LocalizationService). Keep the package id `com.adhamqodirov.fleetduel` and repo/folder names unchanged.
- New, more "store-like" app icon in the style of popular casual mobile games: rounded-square, vivid saturated blue sea gradient with light rays, a bold chunky cartoon battleship (3/4 or side view) in the foreground, a red/orange explosion or target crosshair accent, thick outline, strong contrast, readable at 48 px, no text. Provide Android **adaptive icon** layers (foreground + background) plus legacy icons in all required sizes. Use the same ship style on the main menu as a hero image.

### 1.5 Small UX pass
- Make sure drag-to-place works comfortably with a finger (ship lifted above the finger while dragging, snap preview), and that tapping cells in battle has good hit areas.
- Build a test APK after Part 1, commit and push (`feat: localization, ship art, sea effect`).

## Part 2 — Online PvP to the end

### 2.1 Check B1 status
- Check whether the Unity project is linked to a UGS project and whether Authentication (anonymous), Lobby, Cloud Code and Cloud Save are usable (try an anonymous sign-in and a hello-world module call).
- If anything is missing, send the owner ONE message in Russian with exact click-by-click steps for only the missing items (Project Settings → Services linking; cloud.unity.com → Products → enable each service; Window → Unity Gaming Services → Deployment sign-in), then wait. After "готово", verify everything yourself.

### 2.2 Implement online (per ARCHITECTURE.md §7)
- Spike first (sign-in + deploy hello-world module + call it). Then:
- Pairing via Lobby quick-join (create if none), plus **"Play with a friend"**: create a private lobby and show a short room code; the other player enters the code.
- Cloud Code C# module endpoints: CreateMatch, SubmitFleet, Fire, GetMatchView, ClaimTimeout, Forfeit. Server-only match state (Cloud Save custom/game data, not player data) with optimistic concurrency. Caller-specific views — never send the enemy fleet except sunk ships. Validate participant, phase, turn, coordinates, duplicates; idempotent Fire by clientShotId. Lazy turn timeout (30 s), 3 timeouts = forfeit.
- `OnlineMatchSession` implementing `IMatchSession`, polling every ~2 s while waiting (push messages only if quick). Same Placement/Battle/Result screens as bot mode.
- Matchmaking screen with animated searching state, Cancel, room code display/entry. Resume an active match from the Main Menu. Friendly localized errors and a "Reconnecting…" state; never a frozen screen. If UGS is unavailable, Play Online shows a clear message and bot mode still works.
- xUnit tests for the server logic (in-memory storage behind an interface). Deploy the module.

### 2.3 Test two players
- Use Unity Multiplayer Play Mode (virtual player) and/or Editor + APK. Play full matches: random pairing, friend code, win/lose, forfeit, timeout, app backgrounded and resumed. Fix every issue found.

## Part 3 — Final release
- Version `1.0.0`, bump bundle version code. Build `Builds/FleetDuel.apk` via `Tools/FleetDuel/Build Android APK`.
- Update README.md (features incl. online & RU/EN, how to build, architecture summary, tech stack, asset credits) and docs (PROGRESS, HANDOFF, ROADMAP).
- Final commit + push, and create a git tag `v1.0.0` and push it.
- **Final report to the owner in Russian:** what was done, where the APK is, how to test online with two phones (random match and friend code), known limitations.
