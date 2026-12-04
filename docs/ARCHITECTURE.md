# Architecture — Fleet Duel

> Status: **Draft v0.1**. Items marked _(verify)_ must be checked against current Unity / UGS documentation during implementation.

## 1. Principles

- **Rules live in pure C#.** No `UnityEngine` in game rules → unit-testable and reusable on the server.
- **One rule set, two runtimes.** The same rules code runs in the Unity client (bot mode, placement hints) and in the Cloud Code module (authoritative online play).
- **Server is the source of truth online.** The client sends intents ("fire at C7"), the server decides outcomes.
- **Thin MonoBehaviours.** Views display state and forward input; they don't contain rules.
- **No overengineering.** No DI framework, no ECS, no generic event bus. Manual composition root and plain C# events.

## 2. Tech stack

| Area | Choice |
|---|---|
| Engine | Unity 6.3 LTS (6000.3.x), Universal 2D (URP) |
| Input | Input System package (touch) |
| UI | uGUI + TextMeshPro |
| Tweening | DOTween (free) |
| Async | `async`/`await` (`Task` / Unity `Awaitable`) instead of coroutines for service calls |
| Backend | Unity Gaming Services: Authentication (anonymous), Lobby (pairing), Cloud Code C# module, Cloud Save |
| Tests | Unity Test Framework (EditMode) for client; xUnit for the Cloud Code module |
| VCS | Git + GitHub, Git LFS for binary assets |

## 3. High-level structure

```
┌──────────────────────── Unity client ────────────────────────┐
│ Presentation  (MonoBehaviours: screens, BoardView, CellView)  │
│        ▲ events / state            │ user intents              │
│ Application   (GameFlow state machine, IMatchSession)         │
│        │                                                       │
│        ├── LocalMatchSession  ── Bot ──┐                       │
│        └── OnlineMatchSession ─────────┼── UGS SDKs ──────────►│── Cloud Code module
│ Core (shared, pure C#): Board, Fleet, ShotResolver, Rules ◄────┘        (uses the same Core)
│ Infrastructure: SaveService, AudioService, HapticsService     │
└───────────────────────────────────────────────────────────────┘
```

### Key abstraction: `IMatchSession`

The battle screen talks to one interface and doesn't know whether the opponent is a bot or a remote player.

```csharp
public interface IMatchSession
{
    event Action<MatchView> StateChanged;      // player-specific view of the match
    Task SubmitFleetAsync(FleetLayout layout);
    Task<ShotOutcome> FireAsync(Coord target);
    Task ForfeitAsync();
}
```

- `LocalMatchSession` — runs Core rules in-process; the opponent is a `IBotStrategy`.
- `OnlineMatchSession` — calls Cloud Code endpoints and listens for server updates.

(Analogy: a `PaymentGateway` interface with Stripe and PayPal implementations — the checkout page doesn't care which one is used.)

## 4. Shared Core (client + server)

Pure C# (C# 9, .NET Standard 2.1 compatible — the lowest common denominator of Unity and Cloud Code).

| Type | Responsibility |
|---|---|
| `Coord` | Immutable cell coordinate (record struct-like value type) |
| `ShipType`, `Ship`, `FleetLayout` | Ship definitions and a placed fleet |
| `RulesSettings` | Grid size, fleet, touching rule, extra-shot rule (plain data; filled from `RulesConfig` SO on the client, from constants on the server) |
| `PlacementValidator` | Validates a layout; returns a list of errors |
| `Board` | One player's grid state: ships + received shots |
| `ShotResolver` | Applies a shot → `Miss / Hit / Sunk(ship) / AlreadyShot / Invalid` |
| `MatchRules` | Turn order, extra-shot rule, win detection |
| `BotStrategy` (`Random`, `HuntTarget`) | Bot shot selection (client only, but kept pure for tests) |

How it is shared: the code lives once in `Assets/_Project/Scripts/Core/` with an assembly definition that has **No Engine References** enabled. The Cloud Code `.csproj` includes the same files via a `<Compile Include="…/Core/**/*.cs" />` glob. No copy-paste, no package publishing.

## 5. Unity concepts used — and why

| Concept | Used for | Analogy from web dev |
|---|---|---|
| **Scene** | `Boot`, `Menu`, `Game` | A route / page |
| **GameObject + Component** | Everything visible in a scene | A DOM node with attached behaviours |
| **MonoBehaviour** | Views, input handlers, the composition root | A Vue component with lifecycle hooks (`Awake`≈`created`, `OnEnable`≈`mounted`, `OnDestroy`≈`unmounted`) |
| **Prefab** | Cell, ship, screen panels, VFX | A reusable component template |
| **ScriptableObject** | `RulesConfig`, `ShipCatalog`, `AudioLibrary`, `BotConfig` | Typed config files / fixtures edited in the Inspector |
| **Assembly Definition (asmdef)** | Splitting Core / Application / Presentation / Tests | Separate packages/modules with explicit dependencies |
| **C# events** | Session → UI updates, settings changes | `EventEmitter` / Vue `emit` |
| **Coroutine** | Only for simple timed visual sequences, if any | `setTimeout` chains — replaced by async/await + DOTween sequences |
| **Object pooling** | Shot markers and VFX | Reusing DOM nodes instead of recreating them |

Rule of thumb: if something has no position on screen and no lifecycle tied to a scene, it is **not** a MonoBehaviour.

## 6. Client application layer

- **Composition root**: a `Bootstrapper` MonoBehaviour in the `Boot` scene constructs services once (`SaveService`, `AudioService`, `UgsService`, …), keeps them alive across scenes (`DontDestroyOnLoad`), then loads `Menu`. No service locator lookups from random places — dependencies are passed to screens explicitly on initialisation.
- **GameFlow**: a small explicit state machine — `Placement → WaitingForOpponent → MyTurn ⇄ OpponentTurn → Finished`. States are driven by `MatchView` updates from `IMatchSession`, so bot and online flows share the same screen logic.
- **Screens**: one MonoBehaviour per screen, receives dependencies through an `Init(...)` method.

## 7. Online flow

```
Client A                           UGS / Cloud Code                    Client B
   │ SignInAnonymously ──────────────►│◄──────────── SignInAnonymously │
   │ Lobby QuickJoin / Create ───────►│◄──────────────── QuickJoin     │
   │ (lobby full: host calls)         │                                │
   │ CreateMatch(lobbyId) ───────────►│ creates MatchState, picks       │
   │                                  │ first player, notifies both ───►│
   │ SubmitFleet(layout) ────────────►│ validates via PlacementValidator│
   │                                  │◄─────────────── SubmitFleet     │
   │                                  │ phase = Battle, notify both     │
   │ Fire(C7) ───────────────────────►│ check turn & deadline,          │
   │                                  │ ShotResolver, save, notify B ──►│
   │◄─────────────── ShotOutcome      │                                │
```

### Cloud Code endpoints (C# module)

| Function | Purpose |
|---|---|
| `CreateMatch(lobbyId)` | Only a lobby member may call; idempotent per lobby |
| `SubmitFleet(matchId, layout)` | Validate and store; start battle when both fleets are in |
| `Fire(matchId, coord, clientShotId)` | Validate turn, resolve shot, advance turn, detect win; idempotent by `clientShotId` |
| `GetMatchView(matchId)` | Returns the **caller-specific view** (own fleet + both shot histories, never the enemy fleet except sunk ships) |
| `ClaimTimeout(matchId)` | Lets the waiting player end an expired turn (lazy timeout — no server-side timers needed) |
| `Forfeit(matchId)` | Ends the match |

### Server state

- Stored in **Cloud Save** as server-only game data (custom items), not in player data, so clients cannot read it directly _(verify: custom items API and access rules)_.
- `MatchState { id, players[2], phase, currentTurn, boards[2], shotLog, winner, turnDeadlineUtc, version }`.
- Concurrent writes guarded with Cloud Save's optimistic write lock _(verify)_.
- Alternative to evaluate: Stateful Cloud Code. Default choice is Cloud Save because it is simpler to reason about and inspect.

### Notifying the opponent

- Primary: Cloud Code **push messages** to the other player _(verify: client subscription API)_.
- Fallback: poll `GetMatchView` every ~3 s while it is the opponent's turn. Push is an optimisation, not a dependency — the game must work with polling alone.

### Security checklist

- Every endpoint checks that the caller is a participant of the match.
- Turn ownership, phase, coordinates and duplicate shots are validated on the server.
- The client never receives the enemy layout; sunk ships are revealed by the server.
- Client-side validation exists only for UX (instant red highlight), never for trust.

## 8. Error handling

- Service calls return typed outcomes; expected failures (network, timeout, "not your turn") are handled without exceptions reaching the UI.
- Retries with exponential backoff for transient errors; user sees "Reconnecting…" instead of a frozen screen.
- Server logs unexpected exceptions; the client shows a generic error and returns to the menu safely.
- Offline mode (vs Bot) never depends on UGS initialisation succeeding.

## 9. Performance (mobile)

- Event-driven UI — no per-frame `Update` polling for state.
- Pool shot markers and VFX; sprite atlases for UI and board art.
- Target 60 FPS, `Application.targetFrameRate = 60`; profile on device with the Unity Profiler before release.
- Keep the build small: compressed textures, no unused packages.

## 10. Project layout

```
/ (repo root = Unity project)
├── Assets/_Project/
│   ├── Scripts/
│   │   ├── Core/                  pure C#, asmdef with No Engine References (shared with server)
│   │   ├── Application/           GameFlow, IMatchSession, LocalMatchSession, OnlineMatchSession
│   │   ├── Infrastructure/        UGS wrappers, Save, Audio, Haptics
│   │   └── Presentation/          screens, views, input
│   ├── ScriptableObjects/         RulesConfig, ShipCatalog, AudioLibrary, BotConfig assets
│   ├── Prefabs/  Scenes/  Art/  Audio/
│   └── Tests/EditMode/            Core and Application tests
├── Packages/                      Unity package manifest
├── ProjectSettings/               Unity project settings
├── server/
│   ├── FleetDuel.CloudCode/       Cloud Code C# module (.csproj includes ../../Assets/_Project/Scripts/Core/**/*.cs)
│   └── FleetDuel.CloudCode.Tests/ xUnit tests
├── docs/                          GAME_DESIGN, ARCHITECTURE, ROADMAP, PROGRESS, HANDOFF
├── CLAUDE.md
└── README.md
```

## 11. Testing strategy

| Layer | How |
|---|---|
| Core rules | EditMode tests (placement, shots, sinking, win detection, rule variants) |
| Bot | Deterministic tests with seeded randomness; "bot always finishes a game in ≤ 100 shots" |
| Server module | xUnit tests for endpoint logic with in-memory storage behind an interface |
| Integration | Manual two-device checklist (documented in PROGRESS.md) |

## 12. Conventions

- C#: `PascalCase` types/methods, `_camelCase` private fields, `[SerializeField] private` instead of public fields.
- One public type per file; namespaces mirror folders (`FleetDuel.Core`, `FleetDuel.Presentation.Battle`).
- No magic numbers in views — values come from config ScriptableObjects.
- Commits: small, conventional style (`feat:`, `fix:`, `refactor:`, `test:`, `docs:`).

## 13. Decisions & open questions

| # | Decision | Status |
|---|---|---|
| 1 | Shared Core compiled into both client and Cloud Code | Proposed |
| 2 | Lobby for pairing instead of a custom queue in Cloud Code | Proposed — avoids race conditions in a home-made queue |
| 3 | Cloud Save for match state (vs Stateful Cloud Code) | Proposed — revisit after a spike |
| 4 | Push messages + polling fallback | Proposed |
| 5 | No DI framework (manual composition root) | Accepted |
| 6 | uGUI instead of UI Toolkit | Accepted |

Before Day 1 of online work: a **2-hour spike** — anonymous sign-in + deploy a "hello world" C# module + call it from the client — to validate items 3 and 4.
