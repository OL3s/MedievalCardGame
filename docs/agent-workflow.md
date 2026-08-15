# Agent Workflow

This repository may be continued by humans or coding agents with no prior conversation context. Use this workflow to avoid architectural drift.

## Before Editing

1. Read `gameidea.md`, but treat it as intended scope rather than proof that a feature exists.
2. Read `EVENT.md` before changing event data or its runtime contract.
3. Read `README.md`, `ROADMAP.md`, and `docs/architecture.md`.
4. Read the latest entry in `docs/development-log.md`.
5. Inspect `git status` and preserve unrelated worktree changes.
6. Locate the current implementation before proposing new abstractions.

## Non-Negotiable Invariants

- Do not duplicate active deck state with booleans or history flags.
- Do not store choice directions in content.
- Do not merge deck and event weighted selection.
- Do not present events with zero valid choices.
- Do not make UI nodes the source of gameplay state.
- Do not serialize live Godot resources as future save data; persist stable IDs and primitive values.
- Do not edit or commit generated `.godot/`, `bin/`, or `obj/` output.

## Coding Conventions

- Target the Godot and .NET versions declared in `MedievalCardGame.csproj`.
- Use nullable reference annotations and keep builds warning-free.
- Put each `[GlobalClass]` resource in a matching C# file so Godot registers it predictably.
- Keep authored data classes passive; place orchestration in `Systems`.
- Mutate the run through `KingdomState` and `GameSession` methods.
- Use stable lowercase kebab-case content IDs and ordinal comparisons.
- Prefer a focused addition over a compatibility layer for behavior that has never shipped.
- Keep `gameidea.md` intact unless the product owner explicitly changes the concept.

## Validation

Run all commands from the repository root:

```bash
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
```

The first command checks C# and Godot source generators. The editor command imports resources and registers global classes. The runtime command instantiates the interactive main scene and catches `_Ready` failures. The seeded autoplay command exercises repeated selection, choice resolution, effects, follow-up queues, and state logging without UI timing. The progression test command runs deterministic assertions for dynasty lifecycle and persistence.

When an automated test suite is added, place its command here and in `README.md` in the same change.

## Handoff

- Mark only verified roadmap items complete.
- Update architecture notes if state ownership, dependencies, or runtime order changed.
- Update content authoring notes when resource fields or semantics changed.
- Append a dated development-log entry with scope, decisions, validation, and the next recommended task.
- Report any unrun validation and its reason.
