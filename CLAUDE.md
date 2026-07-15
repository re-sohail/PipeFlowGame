# PipeFlowGame — Claude Code Project Context

## Project Overview
A grid-based pipe-connection puzzle game for mobile. Player rotates pipe tiles
to route water from a source tile to a goal tile within a limited number of
moves. Inspired by games like Infinity Loop / Zen Flow / Plumber-style puzzles.

## Tech Stack
- **Engine:** Unity 2022.3 LTS
- **Language:** C#
- **Render Pipeline:** 2D (URP or 2D Core — whichever the project was created with)
- **Target Platform:** Android (Google Play), built with React Native/Play
  Console publishing pipeline separately — this project is Unity-only
- **Version Control:** Git

## Current Build Phase
> Update this line as we progress so every session starts with the right context.

**Phase 3 — Win/lose loop** (core gameplay playable; art/juice, data-driven
level pipeline beyond the one test level, and power-ups are still todo)

Roadmap:
0. Environment setup
1. Single tile prototype (rotate on tap)
2. Full grid + flow logic (flood-fill water path)
3. Win/lose loop (moves counter, win/lose screens)
4. Level content pipeline (data-driven levels, not hand-coded)
5. Power-ups (Shovel, Water Drop, Hint)
6. Art & juice (real sprites, animation, sound, particles)
7. Monetization (ads / IAP)
8. Publish to Google Play
9. Post-launch (analytics, live-ops)

## Core Architecture (established in Phase 1–2)

- `PipeTile.cs` — single tile component. Holds a `PipeDir` flags bitmask of
  open sides (N/E/S/W), rotates 90° clockwise on tap, exposes
  `isSource` / `isGoal` / `isBlocked` flags.
- `FlowSolver.cs` — static flood-fill algorithm. Given the tile grid and the
  source tile, returns the set of tiles currently receiving water.
- `GridManager.cs` — builds/holds the `PipeTile[,]` grid, listens for tile
  rotation events, re-runs `FlowSolver` after every move, updates visuals.
- `LevelController.cs` — tracks moves remaining, win/lose state, and
  power-up counts (Shovel, Water Drop, Hint).

Keep new systems consistent with this event-driven pattern: tiles fire
events, the grid manager reacts and recalculates, the level controller owns
game state. Avoid tightly coupling gameplay logic directly into UI scripts.

## Coding Conventions
- PascalCase for public members and methods, camelCase for private fields.
- Prefer `[SerializeField] private` over public fields for Inspector-exposed
  values that shouldn't be set from other scripts.
- Use events (`Action`) for cross-system communication instead of direct
  references where possible, to keep systems decoupled.
- Comment *why*, not *what*, for anything non-obvious (e.g. why a flood-fill
  treats the source tile as emitting in all directions).
- No magic numbers for grid size, move counts, etc. — pull from
  `LevelController` / level data, not hardcoded.

## Folder Structure (target)
```
Assets/
  Scripts/
    Core/        <- PipeTile, FlowSolver, GridManager, LevelController
    UI/
    Levels/      <- level data assets, once Phase 4 starts
    PowerUps/
  Prefabs/
  Sprites/
  Scenes/
```

## What NOT to do
- Don't add Unity Editor-only setup steps to scripts that need to run at
  runtime (scene wiring, Inspector references) — flag those as manual steps
  for the human instead.
- Don't introduce a new grid/pathing algorithm without checking `FlowSolver.cs`
  first — extend it rather than duplicating logic elsewhere.
- Don't hardcode level content in code — Phase 4 will move this to data.
