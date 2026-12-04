# CLAUDE.md — Fleet Duel

Mobile turn-based naval battle (Battleship) with offline vs-Bot and server-authoritative online PvP.
Design: `docs/GAME_DESIGN.md` · Architecture: `docs/ARCHITECTURE.md`.

## Engine

- Unity **6000.3.30f1** (6.3 LTS), target **Android**, template **Universal 2D (URP)**.
- Do not upgrade the editor or packages, and do not add packages, without asking first.

## Repository layout

The Unity project **is** the repo root. `server/` and `docs/` sit next to `Assets/`.

```
/ (repo root = Unity project)
├── Assets/_Project/     all our game content (Scripts/Core, Application, Infrastructure, Presentation, Tests, …)
├── Packages/  ProjectSettings/
├── server/              Cloud Code C# module + xUnit tests (its .csproj/.sln files ARE committed)
└── docs/                GAME_DESIGN, ARCHITECTURE, ROADMAP, PROGRESS, HANDOFF
```

Full tree: `docs/ARCHITECTURE.md` §10. Put new game files under `Assets/_Project/`, not loose in `Assets/`.

## Hard rules

1. **Core is pure C#.** `Assets/_Project/Scripts/Core/` must not reference `UnityEngine` (asmdef has `noEngineReferences: true`).
   Keep it C# 9 / .NET Standard 2.1 compatible — the server compiles the same files.
2. **Never hand-edit `.unity`, `.prefab` or `.asset` YAML.** Make scene/prefab/asset changes via the Unity Editor
   (give the user step-by-step instructions) or via an Editor script.
3. **`.meta` files** are committed together with their asset; never delete, rename or regenerate them by hand.
   Move/rename assets inside the Editor, or move the asset and its `.meta` together.
4. **Thin MonoBehaviours**, no DI framework / ECS / event bus — see ARCHITECTURE.md §1.
5. Server is the source of truth online; client-side validation is for UX only.

## Language

- Code, comments, commit messages and all docs: **English**.
- When explaining Unity concepts to the user: **Russian**.

## Conventions

- C# style, namespaces, commit format (`feat:`, `fix:`, …): ARCHITECTURE.md §12.
- Binary assets go through Git LFS (see `.gitattributes`).
- Optional: configure Unity Smart Merge locally (`git config merge.unityyamlmerge.driver …`) for scene/prefab conflicts.

## Workflow

- Check `docs/HANDOFF.md` at the start of a session; update it and `docs/PROGRESS.md` at the end.
- `docs/ROADMAP.md` holds milestones; tick them off there.
- Commit only when the user asks.
