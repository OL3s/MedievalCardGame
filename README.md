# Feudal Simulator

`Feudal Simulator` is a mobile-first medieval ruling game built with Godot and C#. Each turn presents an event card with a dynamic set of decrees. Drag the card toward a decree, accept its consequences, and keep the dynasty alive for as many reigns as possible.

The complete product concept is preserved in [`gameidea.md`](gameidea.md). That document defines the intended game, while [`EVENT.md`](EVENT.md) is the canonical event and choice authoring contract. This README and the files under [`docs/`](docs/) describe what is implemented now.

## Current State

The repository contains an early playable vertical slice:

- Two kingdom resources: Food and Gold.
- Four political and social factions: Military, Nobility, Church, and Peasantry.
- Resources, faction Power, and faction Loyalty accumulate debt below `0` and overcharge above `100`; both faction values use a normal `0..100` scale and start at `50`.
- Named five-band resource, Power, and Loyalty metrics share exact domain thresholds with the HUD; event and choice availability uses these tags instead of raw thresholds.
- Decks used as state, including Peace, War, Single, Married, Heir, Starvation, Plague, and Bankruptcy.
- Condition-driven events and choices.
- One or two unconditional Default responses plus teal-accented special responses whose left-side glyphs identify the resource, faction, Loyalty, or deck conditions that unlocked them.
- Six consistent signed change tags for additive resource and faction effects, plus deck, succession, queue, and game-over effects.
- Separate weighted selection of a deck and then an event.
- Current-card provenance using the icon of the deck actually selected, with queued continuations labeled as follow-ups.
- Follow-up event priority, cooldowns, appearance limits, and deck suppression.
- Runtime-generated radial directions for one through nine valid choices.
- A narrow `675x1200` portrait reference layout that opens in a standard `1280x720` desktop window and expands responsively across either aspect.
- Upward one-choice flow for acknowledgements and mandatory outcomes.
- Mouse and touch card dragging with reversible, threshold-gated directional previews.
- Two-step desktop arrow-key swipes for up to four choices, numbered selection for five through nine, analog-stick card dragging, and context-sensitive cancel navigation.
- BBCode event descriptions with bold text and inline SVG icon support.
- Five reusable qualitative arrow glyphs for icon-based consequence prose.
- Auto-switching SVG control hints for the last meaningful pointer, touch, keyboard, or gamepad input.
- Shared three-tier directional segment overlays plus persistent red debt and green overcharge wraps for resource and faction Power changes, persistent Loyalty expressions with direction-and-magnitude arrow markers, and animated transient deck-addition/removal previews.
- In-card outcomes with a circular auto-advance timer and an optional tap-to-continue mode.
- Four fixed-size SVG faction portraits with faction-colored four-segment Strength rings, persistent Loyalty faces, and optional indicator names.
- Five-frame, simplified SVG realm sheets paired with thick four-segment resource rings that reinforce the same qualitative value, including persistent debt and overcharge outside the normal zero-through-four blocks.
- Nine dedicated SVG deck icons shown as rounded square tiles without text labels, with compact Food and Gold indicators sharing their row and footprint.
- A scenario graph covering war, marriage, an heir, starvation, plague, bankruptcy, succession, and dynasty loss.
- Derived faction Influence using normal-range Power and Loyalty sentiment centered on `50`.
- A main menu that shows Continue and confirmed Abandon Run for an active save, or New Run when no active save exists, alongside Options and Exit Game.
- A debug-only developer hub with a complete semantic gallery for every discovered image asset.
- Versioned between-turn autosaves with stable content IDs and exact RNG continuation.
- Structured terminal logs for selection, choices, effects, and state changes.
- A deterministic headless autoplay command for simulation and smoke testing.
- Standalone CLI actions for resetting settings, abandoning the current run, and capturing the complete production asset gallery.
- Per-ruler reign lifespans measured in resolved decrees, with faction Power and Loyalty preserved through succession.
- Dynasty XP calculated as five XP per resolved decree multiplied by the number of rulers reached.
- A persistent player profile with idempotent completed-dynasty awards and full dynasty history.
- A derived lifetime level using 35-percent compounding XP costs, with live projected progress and a dedicated run-end screen that animates awards across level thresholds.
- A persistent generated dynasty shield drawn from 98,304 readable shape, pattern, color, and charge combinations and reused across Continue, gameplay, run end, and History.
- A portrait branded boot splash and legacy/adaptive Android launcher icons derived from the menu's crowned ruler mark.
- Deterministic progression assertions for succession, scoring, levels, saves, profiles, and heir-safe game over.

The current event and deck graph contains 13 decks and exactly 2,000 standalone `.tres` events registered through one stable manifest. It preserves the reviewed 136-event foundation and adds 1,864 deterministic matrix-authored events across the existing broad states, a 108-event Plague deck, and a 100-event Bankruptcy deck. Starvation and Bankruptcy use authored Depleted-on, Steady-off event loops whose deck-plus-event weights exceed 99 percent while one transition is pending; no numeric threshold mutates a deck directly. Plague remains a separate low-likelihood random onset. The expanded prose and balance still require broad playtesting and editorial review. See [`ROADMAP.md`](ROADMAP.md).

## Requirements

- Godot `4.6.x` Mono edition
- .NET SDK capable of targeting `.NET 9`

The project currently builds against `Godot.NET.Sdk/4.6.2`.

The runnable Android debug preset uses the standard non-Gradle export path. Godot 4.6 requires the project to target `net9.0` and requires `MedievalCardGame.sln` beside the C# project when exporting.

The logical portrait reference remains `675x1200` (`9:16`) for phone-shaped displays. Desktop opens at up to `1280x720` (`16:9`); preview windows that exceed the current screen's usable area scale down without changing their aspect. `canvas_items` stretch with `expand` preserves the portrait contract and exposes additional horizontal room instead of changing the mobile layout rules.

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

Run deterministic assertion-based progression tests:

```bash
godot --headless --path . -- --run-tests
```

Reset player settings or finalize and abandon the current autosave without opening the GUI:

```bash
godot --headless --path . -- --reset-settings
godot --headless --path . -- --abandon-run
```

Capture the complete developer asset gallery as paginated PNGs and a manifest:

```bash
godot --path . -- --capture-asset-gallery captures/asset-gallery
```

Gallery capture requires a graphical renderer. On display-less CI, run the same command through a virtual display such as `xvfb-run`; true `--headless` uses Godot's dummy renderer and exits with an explanatory error rather than writing blank captures.

The standalone `--` separates Godot engine arguments from game arguments. Run `godot --headless --path . -- --help` for the complete CLI contract. See [`docs/cli-testing.md`](docs/cli-testing.md) for behavior, logs, and exit codes.

## Terminal Logs

Debug gameplay and autoplay print structured lines prefixed with `[GAME]`. The trace includes candidate filtering, weights, random rolls, presented events, valid choices, selected effects, numeric deltas, deck and queue changes, complete state snapshots, succession, and game over.

Release builds keep interactive logging disabled by default. Autoplay always enables verbose logging because its output is a test artifact.

## Controls

Press or touch the event card, then drag it toward one of the surrounding decrees. The card remains neutral until it crosses the commit threshold. Beyond that threshold, the card body shows the decree, affected faction/resource indicators show qualitative expected changes, and deck changes appear as transient tiles in the active-deck row. Dragging back to the center restores the event and clears every preview.

Release beyond the threshold to commit the highlighted decree, or release near the center to cancel. A committed card returns to the center and shows its result while a circular line fills toward the next event. Options can replace this default timer with a deliberate tap, Enter, or Space on the result card.

For two choices, the first is placed left and the second right. Other choice counts are distributed evenly around the card in source order, starting from Up. Events support at most nine authored choices.

An event with one active choice assigns it Up. Swipe up to proceed; the choice may acknowledge something that happened or represent the only currently valid decree or outcome. Off-axis drags do not arm it.

On desktop, events with up to four choices use arrows. Press once to swipe and hold toward the aligned decree, including its exact diagonal direction in a three-choice layout; press the same arrow again to commit, or press the opposite arrow to return to neutral. Events with five through nine choices show numbers clockwise from Up. Press a number-row or numpad key once to preview, the same number again to commit, another number to switch the preview, or Backspace to return to neutral. Reduced-motion mode changes held states without tweening.

With a gamepad, tilt the left stick to drag the card and inspect the aligned decree. While holding the stick beyond the threshold, press the south face button (`A`/Cross) to release and commit, or the east face button (`B`/Circle) to cancel and return the card. Returning the stick to center also clears the preview. The south face button advances outcomes in tap-to-continue mode. When the card is neutral, the east face button returns to the menu.

Control hints show only the last meaningful input type and switch immediately after a click/drag, touch gesture, key press, or deliberate gamepad stick/button input. Mobile starts with Touch hints; desktop starts with Gamepad hints when a controller is already connected, otherwise Keyboard. Connecting a controller selects Gamepad, while disconnecting the active controller falls back only when no replacement remains. Hints pair short text with generic physical-position SVG glyphs instead of assuming one controller brand. Main-menu buttons, Options, and confirmations receive visible focus and support arrow-key or D-pad navigation plus the normal accept button. Escape, controller cancel, and Android Back return from gameplay; in the lobby they close the abandon confirmation, History, or Options first, then exit from the top level.

The gameplay header pairs the dynasty's generated shield with the current turn and reign above projected dynasty XP embedded in the projected lifetime level bar. The active-run menu repeats that shield beside Continue, while Dynasty History pairs every finished record with its permanent shield. A no-heir ending or confirmed abandonment makes the current projected XP permanent, then opens the dedicated shield-bearing run-end screen and animates the lifetime bar through any crossed levels.

## Project Map

| Path | Purpose |
| --- | --- |
| `gameidea.md` | Original product and system specification |
| `EVENT.md` | Canonical event and choice authoring contract and templates |
| `project.godot` | Godot project settings and entry scene |
| `scenes/` | Godot scene files |
| `assets/icons/factions/` | Source SVG portraits for the four factions |
| `assets/icons/decks/` | Source SVG symbols for active deck states |
| `assets/icons/resources/` | Standalone SVG identities for realm resources |
| `assets/icons/changes/` | Qualitative direction and magnitude glyphs |
| `assets/icons/input/` | Pointer, touch, keyboard, and gamepad control glyphs |
| `assets/icons/loyalty/` | Qualitative Loyalty expression glyphs |
| `assets/sprites/resources/` | Five-frame SVG sheets for realm values |
| `assets/branding/` | Boot splash source/PNG and Android launcher icon layers |
| `src/Domain/` | Runtime kingdom state and shared enums |
| `src/Data/` | Data-driven event, deck, condition, modifier, and effect resources |
| `src/Systems/` | Selection, resolution, deck, layout, and session rules |
| `src/Content/` | Manifest loading, stable-ID binding, and content validation |
| `content/` | Production deck/event `.tres` resources and stable manifest |
| `src/Application/` | Interactive/CLI startup dispatch |
| `src/Cli/` | Argument parsing and autoplay simulation |
| `src/Diagnostics/` | Structured terminal logging |
| `src/Persistence/` | Versioned autosave DTO validation and stable-ID restoration |
| `src/UI/` | Card interaction and game-screen presentation |
| `src/Dev/` | Debug-only preview and future authoring tools |
| `docs/` | Architecture, authoring, status, and contributor context |
| `docs/planned-events.md` | Foundation targets, faction programs, revolt slots, and prototype review |
| `ROADMAP.md` | Prioritized implementation plan |
| `AGENTS.md` | Short operating guide for future coding agents |

## Design Rules

- Active decks represent broad state. Do not add duplicate booleans such as `IsAtWar` or `HasHeir`.
- Resources and faction values carry long-term consequences.
- `EventChoice.NextEvent` and the follow-up queue carry immediate story continuity.
- Choices never store directions. Directions are calculated after conditions filter the active choices.
- Events may author at most nine choices; `ContentCatalog` rejects larger lists.
- Deck selection and event selection remain separate so larger decks gain no accidental probability advantage.
- An event with zero currently valid choices cannot be drawn.
- Faction Influence is derived from normal-range Power and Loyalty sentiment centered on `50`; it is never stored as a third faction value.
- Unavailable choices are hidden after their conditions are evaluated; every event needs an unconditional or otherwise guaranteed fallback.
- Autosaves contain primitive state and stable IDs only, never live Godot resources or card directions.

Start with [`docs/README.md`](docs/README.md) for the maintained documentation index.
