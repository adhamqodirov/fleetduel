# Game Design — Fleet Duel (working title)

> Status: **Draft v0.1** — to be confirmed before implementation starts.
> Genre: turn-based naval battle (Battleship) · Platform: mobile, portrait · Engine: Unity 6.3 LTS (2D, URP)

## 1. Pitch

A polished, mobile-first Battleship with **online PvP** where the server is the referee.
Players place their fleet, then take turns firing at the opponent's hidden grid.
Short sessions (3–6 minutes), clear rules everyone already knows, satisfying feedback on every shot.

Why this game for a test assignment:
- Turn-based → online PvP is achievable in about a week without real-time netcode.
- **Hidden information** → a server-authoritative backend (Unity Cloud Code) is genuinely required, not decorative: the client must never know where enemy ships are.
- Simple 2D visuals that can still look premium with good animation and effects.

## 2. Game modes

| Mode | Purpose | Priority |
|---|---|---|
| **vs Bot** (offline) | Playable without network or opponent; demo-friendly; showcases an AI algorithm | Must |
| **Online PvP** | Core feature; showcases Cloud Code, auth, matchmaking | Must |
| Pass-and-play (same device) | Not planned — conflicts with hidden information | Out of scope |

Bot difficulty:
- **Easy** — random shots on untouched cells.
- **Normal** — "hunt & target": random (parity-based) hunting, then targets neighbours after a hit until the ship is sunk.

## 3. Rules

Defined in a `RulesConfig` ScriptableObject so variants can be changed without code.

| Rule | Default | Notes |
|---|---|---|
| Grid size | 10×10 | Columns A–J, rows 1–10 |
| Fleet | 5 ships: 5, 4, 3, 3, 2 | Fewer ships than the classic 10-ship fleet → faster placement on a phone |
| Ships may touch | **No** (1-cell gap, including diagonals) | Allows auto-marking cells around a sunk ship |
| Extra shot after a hit | **Yes** | Classic rule; keeps momentum |
| Turn timer | 30 s | On timeout the turn passes; 3 consecutive timeouts = forfeit |
| First turn | Random, decided by the server | |

Win condition: all enemy ships sunk. Lose condition: own fleet sunk, forfeit, or abandoning the match.

## 4. Core loop

```
Main Menu → (vs Bot | Find Match) → Fleet Placement → Battle → Result → Main Menu / Rematch (bot only)
```

### 4.1 Fleet placement
- Drag a ship from the dock onto the grid; tap a placed ship to rotate.
- Invalid positions are highlighted red while dragging; the ship snaps back on an invalid drop.
- **Auto-place** button (random valid layout) and **Clear** button.
- **Ready** is enabled only when the whole fleet is placed.
- Online: placement has a 60 s limit; on timeout the server auto-places.

### 4.2 Battle
- Portrait layout: enemy grid large (top), own grid small (bottom).
- Tap an enemy cell → shot is sent → result animates: **miss** (splash), **hit** (explosion + fire), **sunk** (ship revealed + surrounding cells auto-marked).
- Already-shot cells cannot be tapped.
- Turn indicator and countdown are always visible.
- While waiting for the opponent: own grid shows incoming shots as they arrive.

### 4.3 Result
- Win/lose banner, accuracy %, shots fired, match duration.
- vs Bot: Rematch button. Online: Back to menu / Find new match.

## 5. Screens

| Screen | Contents |
|---|---|
| Boot | Logo, service initialisation, anonymous sign-in (non-blocking for offline play) |
| Main Menu | Play vs Bot, Play Online, Statistics, Settings; resume banner for an active online match |
| Matchmaking | Searching animation, Cancel |
| Placement | Grid, ship dock, Auto/Clear/Ready |
| Battle | Two grids, turn indicator, timer, pause/menu (pause only vs bot; online offers Forfeit) |
| Result | Summary, actions |
| Settings | Sound, music, vibration, bot difficulty |
| Statistics | Wins, losses, accuracy (bot and online separately) |

## 6. Feedback (audio-visual)

- Animations: tweened UI transitions, cell press, ship snap, shot projectile, screen shake on hit.
- VFX: water splash, explosion, smoke on burning cells, sinking ship.
- SFX: tap, place, rotate, fire, miss, hit, sunk, win, lose. Optional ambient sea loop.
- Haptics: light on place, medium on hit, heavy on sunk.
- Art direction: clean, flat "naval map" style; free CC0 assets (e.g. Kenney) plus custom colour palette.

## 7. Persistence

| Data | Where |
|---|---|
| Settings | Local (PlayerPrefs) |
| Bot-mode statistics | Local JSON save file |
| Online statistics, active match id | Server (Cloud Save) — survives reinstall on the same anonymous account |
| In-progress bot match | Not saved (sessions are short) |

## 8. Network edge cases (online)

- App backgrounded / connection lost → the match continues on the server; reopening the app resumes it from the menu banner.
- Opponent disconnected → their turn timer keeps running; forfeit after repeated timeouts.
- Request failed → retry with backoff, then show a non-blocking "Reconnecting…" state.

## 9. Out of scope (for the prototype)

Chat, friends, ranked rating/ELO, leaderboards, cosmetics, IAP, ads, real-time play, special weapons.
Listed as possible extensions in the README.

## 10. Definition of done

- Both modes playable start to finish on a real device without errors.
- Online match cannot be cheated by a modified client (server validates every action, client never receives enemy ship positions).
- Stable 60 FPS on a mid-range phone; UI correct on different aspect ratios and notches (safe area).
- Android APK (and optionally an iOS build), demo video, README.

## 11. Open questions

1. Confirm with the employer: is online PvP required, or is vs Bot + online optional acceptable?
2. Rule variant: keep 5-ship international fleet or classic 10-ship (4-3-3-2-2-2-1-1-1-1)?
3. Matchmaking: random opponent only, or also "play with a friend via code"? (A room code is cheap to add with the Lobby service.)
