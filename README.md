# Crown and Consequence

`Crown and Consequence` is the working title for a mobile-first medieval ruling game built with Godot and C#. Each turn presents an event card with a dynamic set of decrees. Drag the card toward a decree, accept its consequences, and keep the dynasty alive for as many reigns as possible.

The complete product concept is preserved in [`gameidea.md`](gameidea.md). That document defines the intended game. This README and the files under [`docs/`](docs/) describe what is implemented now.

## Current State

The repository contains an early playable vertical slice:

- Four kingdom resources: Food, Treasury, Stability, and Prestige.
- Six factions, each with independent Power and Loyalty values.
- Decks used as state, including Peace, War, Single, Married, Heir, and Starvation.
- Condition-driven events and choices.
- Resource, faction, deck, succession, queue, and game-over effects.
- Separate weighted selection of a deck and then an event.
- Follow-up event priority, cooldowns, appearance limits, and deck suppression.
- Runtime-generated choice directions for any number of valid choices.
- Mouse and touch card dragging with directional previews.
- A seed scenario covering war, marriage, an heir, starvation, succession, and dynasty loss.
- Structured terminal logs for selection, choices, effects, and state changes.
- A deterministic headless autoplay command for simulation and smoke testing.

Save data, editor-authored content files, final art, audio, accessibility settings, and production balancing are not implemented yet. See [`ROADMAP.md`](ROADMAP.md).

## Requirements

- Godot `4.6.x` Mono edition
- .NET SDK capable of targeting `.NET 8`

The project currently builds against `Godot.NET.Sdk/4.6.2`.

## Run

Open the project editor:

```bash
godot --editor --path .
```

Run directly:

```bash
godot --path .
```

Validate from the command line:

```bash
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
```

Run a random-choice simulation through 100 events:

```bash
godot --headless --path . -- --autoplay 100
```

Use a seed to reproduce the same event and choice sequence:

```bash
godot --headless --path . -- --autoplay 100 --seed 42
```

The standalone `--` separates Godot engine arguments from game arguments. Run `godot --headless --path . -- --help` for the complete CLI contract. See [`docs/cli-testing.md`](docs/cli-testing.md) for behavior, logs, and exit codes.

## Terminal Logs

Debug gameplay and autoplay print structured lines prefixed with `[GAME]`. The trace includes candidate filtering, weights, random rolls, presented events, valid choices, selected effects, numeric deltas, deck and queue changes, complete state snapshots, succession, and game over.

Release builds keep interactive logging disabled by default. Autoplay always enables verbose logging because its output is a test artifact.

## Controls

Press or touch the event card, drag it toward one of the surrounding decrees, and release after crossing the commit threshold. Releasing near the center cancels the choice.

For two choices, the first is placed left and the second right. Other choice counts are distributed evenly around the card in source order.

## Project Map

| Path | Purpose |
| --- | --- |
| `gameidea.md` | Original product and system specification |
| `project.godot` | Godot project settings and entry scene |
| `scenes/` | Godot scene files |
| `src/Domain/` | Runtime kingdom state and shared enums |
| `src/Data/` | Data-driven event, deck, condition, modifier, and effect resources |
| `src/Systems/` | Selection, resolution, deck, layout, and session rules |
| `src/Content/` | Temporary code-authored prototype content |
| `src/Application/` | Interactive/CLI startup dispatch |
| `src/Cli/` | Argument parsing and autoplay simulation |
| `src/Diagnostics/` | Structured terminal logging |
| `src/UI/` | Card interaction and game-screen presentation |
| `docs/` | Architecture, authoring, status, and contributor context |
| `ROADMAP.md` | Prioritized implementation plan |
| `AGENTS.md` | Short operating guide for future coding agents |

## Design Rules

- Active decks represent broad state. Do not add duplicate booleans such as `IsAtWar` or `HasHeir`.
- Resources and faction values carry long-term consequences.
- `EventChoice.NextEvent` and the follow-up queue carry immediate story continuity.
- Choices never store directions. Directions are calculated after conditions filter the active choices.
- Deck selection and event selection remain separate so larger decks gain no accidental probability advantage.
- An event with zero currently valid choices cannot be drawn.

Start with [`docs/README.md`](docs/README.md) for the maintained documentation index.
