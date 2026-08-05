# Architecture

## Product Model

The game deliberately has three forms of memory:

| Memory | Representation | Example |
| --- | --- | --- |
| Numeric kingdom condition | Resources and faction values | Low Food or hostile Nobility |
| Broad ongoing situation | Presence of an active deck | `war`, `married`, or `heir` |
| Immediate narrative continuity | Follow-up event queue | A wedding directly follows accepting a marriage |

This separation is an invariant. A new `IsAtWar`, `HasHeir`, or similar state flag would duplicate deck state and should not be added.

## Layers

| Layer | Namespace | Responsibility |
| --- | --- | --- |
| Domain | `MedievalCardGame.Domain` | Mutable runtime state, IDs, operations, and comparisons |
| Data | `MedievalCardGame.Data` | Godot `Resource` definitions authored as game data |
| Systems | `MedievalCardGame.Systems` | Selection, conditions, effects, choice layout, and turn flow |
| Content | `MedievalCardGame.Content` | Temporary seed scenario construction |
| CLI | `MedievalCardGame.Cli` | Argument parsing and headless run simulation |
| Diagnostics | `MedievalCardGame.Diagnostics` | Cross-cutting structured terminal output |
| Application | `MedievalCardGame.Application` | Select interactive or CLI startup mode |
| UI | `MedievalCardGame.UI` | Presentation, input, feedback, and scene wiring |

Dependencies point inward: UI and effects coordinate through `GameSession`; data resources do not query controls; domain state does not depend on the scene tree.

## Runtime Ownership

`KingdomState` owns resources, faction vectors, active deck references, the follow-up queue, and the current turn. Resource and faction values are intentionally not clamped in the domain layer because final legal ranges have not been decided. Current progress bars visualize only the `0..100` portion while labels show the real value.

`GameSession` owns one run. It coordinates selection and resolution, tracks event appearance turns/counts, records the current event and active choices, counts reigns, and owns game-over status. Reign count and game-over status are runtime additions needed by the playable slice; persistence is not implemented.

`DeckResource`, `EventAbstract`, `EventChoice`, conditions, weight modifiers, and effects are Godot resources. The concrete MVP event type is `SingleEvent`.

`scenes/main.tscn` is the application entry point. `Main` parses only user arguments after Godot's `--` separator. It either runs `AutoplayRunner` without constructing the UI or instantiates `game_screen.tscn` for interactive play.

## Event Draw Flow

1. `GameSession` checks the follow-up queue.
2. A valid queued event is presented before normal selection.
3. `DeckManager` removes decks suppressed by any active deck.
4. `EventSelector` excludes decks that currently contain no valid drawable event.
5. One deck is selected using its base weight.
6. Event conditions, cooldown, maximum appearances, and valid choices are checked.
7. Event weight modifiers are added to the event base weight.
8. One event is selected by weighted random.
9. On-draw effects run.
10. Conditions filter choices again and the resulting choices are presented.

Filtering empty decks before the weighted draw is a defensive refinement of the concept's pseudocode. It prevents a selected empty deck from stalling a turn while preserving separate deck and event probability.

## Choice Resolution Flow

1. `ChoiceLayoutResolver` distributes valid choices around the card in source order.
2. `EventCard` tracks pointer displacement and previews the direction with the highest dot product.
3. Releasing beyond the threshold commits that active-choice index.
4. `EventResolver` applies effects in authored order.
5. `EventChoice.NextEvent`, when present, enters the follow-up queue.
6. `KingdomState` advances the turn.
7. The UI displays result text and refreshes all state indicators.
8. The next event is drawn after a short feedback delay unless the dynasty ended.

Directions are runtime-only and never stored on `EventChoice`.

## Diagnostics

`GameLog` is the single terminal-output boundary. Normal messages use `[GAME][CATEGORY]`; failures use `[GAME][ERROR:CATEGORY]`. Debug interactive runs and all autoplay runs enable verbose output.

State mutation logs are emitted where the mutation is owned: resource, faction, deck, queue, and turn deltas come from `KingdomState`; draw, choice, result, succession, and snapshot logs come from `GameSession`; candidate weights and random rolls come from `EventSelector`. This avoids reconstructing behavior from UI callbacks.

## Autoplay Flow

1. `Main` parses `--autoplay <count>` and an optional unsigned `--seed`.
2. `AutoplayRunner` creates the same demo state and `GameSession` as interactive play.
3. `GameSession` draws with its seeded event-selection random stream.
4. A separate derived random stream selects an index from `ActiveChoices` only.
5. The choice resolves through the normal `EventResolver`; no gameplay rule is bypassed.
6. The loop stops at the requested resolved-event count, a valid game over, or an invalid no-event state.
7. `AUTOPLAY_SUMMARY` records the outcome, counts, final turn/reign, and reproducible seed.

Using a separate choice stream prevents the number of choices from consuming event-selection random values. A seed reproduces a run while content order and random-call behavior remain unchanged.

## Deck Rules

Deck IDs are stable, lowercase, kebab-case strings and comparisons are ordinal/case-sensitive. Presence in `KingdomState.ActiveDecks` means active; `DeckResource` has no separate active flag.

`DeckEffect` supports add, remove, and replace. Replacement is used for exclusive state pairs such as `peace`/`war` and `single`/`married`. `KingdomState.AddDeck` rejects duplicate IDs.

Suppression is directional. Each active deck contributes IDs to a suppression set, and matching active decks are excluded from selection but remain visible and active.

## Current Content Boundary

`src/Content/DemoContent.cs` constructs Resource instances in code so the first slice is playable without committing to an editor asset layout too early. Production content should move to `.tres` files behind a validated content catalog in Roadmap Phase 2. Game rules must not become coupled to the demo factory during that migration.

## Known Gaps

- No save/load layer exists.
- No automated test project or content validator exists.
- Autoplay provides integration coverage but does not replace assertion-based unit tests.
- Deck weights only use `DeckResource.BaseWeight`; event weights support modifiers.
- Weight modifiers provide conditional flat adjustments, not continuous curves.
- Succession cleanup is supplied by each `SuccessionEffect`; deck lifecycle metadata is not finalized.
- Icons, artwork, audio, haptics, and accessibility controls are placeholders or absent.
- UI has a portrait reference resolution and scales on desktop, but device safe-area testing is pending.
