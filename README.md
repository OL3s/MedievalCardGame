# Feudal Simulator

`Feudal Simulator` is a mobile-first medieval ruling game built with Godot and C#. Each turn presents an event card with a dynamic set of decrees. Drag the card toward a decree, accept its consequences, and keep the dynasty alive for as many reigns as possible.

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
- One-choice events for things that simply happen, acknowledged with an upward swipe.
- Mouse and touch card dragging with reversible, threshold-gated directional previews.
- BBCode event descriptions with bold text and inline SVG icon support.
- Five reusable qualitative change glyphs shown for resource and faction Power/Loyalty changes while previewing a decree.
- Five-block loyalty auras showing qualitative current and projected faction Loyalty changes.
- In-card outcome presentation between a committed decree and the next event.
- Six SVG faction portraits whose size communicates strength and whose segmented aura communicates loyalty.
- Five-frame SVG realm sheets that show qualitative resource levels without numbers or bars.
- Seven SVG deck icons shown in the active-deck row without text labels.
- A seed scenario covering war, marriage, an heir, starvation, succession, and dynasty loss.
- Derived faction Influence (`Power × Loyalty`) for consequences where sentiment matters in proportion to faction size.
- A main menu with conditional Continue, New Run, and functional Options views.
- Versioned between-turn autosaves with stable content IDs and exact RNG continuation.
- Structured terminal logs for selection, choices, effects, and state changes.
- A deterministic headless autoplay command for simulation and smoke testing.

Editor-authored content files, final art, audio, complete accessibility settings, and production balancing are not implemented yet. See [`ROADMAP.md`](ROADMAP.md).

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

Press or touch the event card, then drag it toward one of the surrounding decrees. The card remains neutral until it crosses the commit threshold. Beyond that threshold, the card body shows the decree and affected faction/resource indicators show qualitative expected changes. Dragging back to the center restores the event and clears every preview.

Release beyond the threshold to commit the highlighted decree, or release near the center to cancel. A committed card returns to the center and shows its result before the next event appears.

For two choices, the first is placed left and the second right. Other choice counts are distributed evenly around the card in source order.

An event with one valid choice represents something that has already happened. Swipe up to acknowledge it. Off-axis drags do not arm that choice.

## Project Map

| Path | Purpose |
| --- | --- |
| `gameidea.md` | Original product and system specification |
| `project.godot` | Godot project settings and entry scene |
| `scenes/` | Godot scene files |
| `assets/icons/factions/` | Source SVG portraits for the six factions |
| `assets/icons/decks/` | Source SVG symbols for active deck states |
| `assets/icons/resources/` | Standalone SVG identities for realm resources |
| `assets/icons/changes/` | Qualitative direction and magnitude glyphs |
| `assets/sprites/resources/` | Five-frame SVG sheets for realm values |
| `src/Domain/` | Runtime kingdom state and shared enums |
| `src/Data/` | Data-driven event, deck, condition, modifier, and effect resources |
| `src/Systems/` | Selection, resolution, deck, layout, and session rules |
| `src/Content/` | Temporary code-authored prototype content |
| `src/Application/` | Interactive/CLI startup dispatch |
| `src/Cli/` | Argument parsing and autoplay simulation |
| `src/Diagnostics/` | Structured terminal logging |
| `src/Persistence/` | Versioned autosave DTO validation and stable-ID restoration |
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
- Faction Influence is derived as `Power × Loyalty`; it is never stored as a third faction value.
- Autosaves contain primitive state and stable IDs only, never live Godot resources or card directions.

Start with [`docs/README.md`](docs/README.md) for the maintained documentation index.
