# Development Log

Append meaningful milestones in reverse chronological order. This is a handoff log, not a commit log.

## 2026-08-05: Structured Logs and Autoplay CLI

Scope:

- Added centralized `[GAME][CATEGORY]` terminal diagnostics.
- Logged event filtering, candidate weights, RNG rolls, active choices, effects, exact state deltas, full state snapshots, succession, and game over.
- Replaced the direct UI entry scene with an application dispatcher that keeps CLI runs independent of UI timing.
- Added `--autoplay <count>`, `--seed <number>`, and `--help` user arguments.
- Added random selection from currently valid choices and a final autoplay summary.
- Added exit codes for successful simulations, invalid no-event states, and argument errors.

Decisions:

- Debug interactive play and every autoplay run use verbose logs; release interactive play is quiet by default.
- The autoplay count measures successfully resolved events, including follow-ups.
- A legitimate game over exits successfully; inability to draw an event exits with code `2`.
- Event selection and random choice selection use separate deterministic random streams derived from one reported seed.
- Godot custom arguments must follow the standalone `--` separator.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --help
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --autoplay 0
```

The valid commands completed without build or runtime errors. The final command produced the expected argument error and exit code `64`.

Next recommended task: add assertion-based tests around command parsing and deterministic system behavior; retain seeded autoplay as an integration smoke test.

## 2026-08-05: Initial Playable Foundation

Scope:

- Bootstrapped a Godot 4.6.2 Mono project targeting .NET 8.
- Added repository ignores for Godot imports, C# output, IDE state, exports, logs, and OS metadata.
- Implemented kingdom resources, faction vectors, active decks, a follow-up queue, and turn progression.
- Added Resource-based decks, events, choices, conditions, weight modifiers, and effects.
- Added separate weighted deck/event selection, suppression, cooldowns, and appearance limits.
- Added automatic dynamic choice directions and closest-direction selection.
- Added a portrait-oriented game scene with mouse/touch card dragging and live state bars.
- Added code-authored seed events demonstrating war, peace, marriage, an heir, starvation, succession, and game over.

Decisions:

- The working title is `Crown and Consequence`; it can change without affecting stable content IDs.
- Numeric state is not clamped until target ranges are deliberately defined.
- Content remains in `DemoContent.cs` only for the prototype; production content should be `.tres` data.
- Selection excludes active decks with no valid event candidates to avoid dead turns.
- Two choices map left/right; other counts start at the top and distribute clockwise.
- Reign count and game-over status live in `GameSession`, not as duplicate kingdom-state flags.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
```

All commands completed without warnings or runtime errors on Godot `4.6.2.stable.mono`.

Next recommended task: add a deterministic automated test harness for state mutation, condition filtering, weighted selection boundaries, follow-up priority, and choice-direction layout before migrating content to `.tres` resources.
