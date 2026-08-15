# Agent Guide

Read these files before changing code:

1. `gameidea.md` for the intended product rules.
2. `EVENT.md` for the canonical event and choice contract.
3. `README.md` for the current playable scope.
4. `ROADMAP.md` for priorities and completion status.
5. `docs/architecture.md` for runtime boundaries and invariants.
6. `docs/development-log.md` for recent decisions and validation results.
7. `docs/content-authoring.md` and `docs/planned-events.md` before adding or selecting content.

Preserve the central model: resources and factions hold numeric state, active decks hold broad state, and queued events hold immediate narrative continuity. Do not add duplicate state booleans or stored choice directions.

Keep changes small, run `dotnet build` and both documented Godot headless checks, then update `ROADMAP.md` and `docs/development-log.md` when behavior or project status changes. Full workflow and conventions are in [`docs/agent-workflow.md`](docs/agent-workflow.md).
