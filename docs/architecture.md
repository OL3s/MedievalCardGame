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
| Persistence | `MedievalCardGame.Persistence` | Primitive save DTOs, validation, and stable-ID restoration |
| Application | `MedievalCardGame.Application` | Select interactive or CLI startup mode |
| UI | `MedievalCardGame.UI` | Presentation, input, feedback, and scene wiring |

Dependencies point inward: UI and effects coordinate through `GameSession`; data resources do not query controls; domain state does not depend on the scene tree.

## Runtime Ownership

`KingdomState` owns resources, faction vectors, active deck references, the follow-up queue, and the current turn. Faction Power and Loyalty intentionally have no gameplay minimum or maximum. Resource values also remain unclamped while their target ranges and overflow policy are undecided. The player-facing HUD never displays exact faction or resource numbers; exact values remain available to rules, saves, diagnostics, and autoplay.

`GameSession` owns one run. It coordinates selection and resolution, tracks event appearance turns/counts, records the current event and active choices, counts reigns, owns game-over status, and retains the event RNG seed/state. Its between-turn snapshots are consumed by `SaveManager`; the session itself performs no filesystem work, so autoplay remains side-effect free.

`DeckResource`, `EventAbstract`, `EventChoice`, conditions, weight modifiers, and effects are Godot resources. The concrete MVP event type is `SingleEvent`.

`scenes/main.tscn` is the application entry point. `Main` parses only user arguments after Godot's `--` separator. It either runs `AutoplayRunner` without constructing UI or persistence, or creates one `ContentCatalog` and displays `main_menu.tscn`. New Run creates and immediately saves a fresh between-turn session. Continue validates and restores the autosave before constructing `game_screen.tscn`. The game header can return through `Main` to that same menu and its Options view; it does not serialize the currently displayed card.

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

A one-choice event uses the same `SingleEvent` and `EventChoice` resources as every other event. Runtime layout assigns its only choice to Up. Content that has already happened places its mutation in `OnDrawEffects`; the upward choice merely acknowledges it.

Filtering empty decks before the weighted draw is a defensive refinement of the concept's pseudocode. It prevents a selected empty deck from stalling a turn while preserving separate deck and event probability.

## Choice Resolution Flow

1. `ChoiceLayoutResolver` distributes valid choices around the card in source order.
2. Godot maps touch to mouse input for the GUI, while mouse-to-touch emulation remains disabled. `EventCard` therefore handles one mouse-event stream for either device, starts every press in a neutral state, and tracks pointer displacement in canvas space.
3. Inside `CommitDistance`, the original event body remains visible and no choice is armed.
4. Crossing `CommitDistance` while meeting `MinimumDirectionAlignment` arms the closest direction, replaces only the card body with `PreviewText`, and asks `GameScreen` to project that choice's numeric effects onto the HUD.
5. Returning inside `CommitDistance` restores the event body and clears every projected consequence without mutating runtime state.
6. Releasing beyond the threshold commits that active-choice index; releasing inside it cancels.
7. `EventResolver` applies effects in authored order.
8. `EventChoice.NextEvent`, when present, enters the follow-up queue.
9. `KingdomState` advances the turn and the HUD refreshes from actual state.
10. The same card keeps its title, changes to a sealed outcome state, and displays `ResultText` in its body.
11. The next event is drawn after a short feedback delay unless the dynasty ended.

Directions are runtime-only and never stored on `EventChoice`. Alignment gating prevents perpendicular drags from arming a direction; critically, a one-choice event accepts an upward swipe rather than every drag direction.

## Faction Calculations

`FactionState` remains one `Vector2I`: `X = Power`, `Y = Loyalty`. Rules that need a faction's practical pressure use the derived metric `Influence = (long)Power × Loyalty`. This is calculated by `KingdomState.GetFactionMetric()` and is never persisted as duplicate state. A weak hostile faction therefore produces less negative Influence than an equally hostile powerful faction.

`FactionCondition` and `FactionWeightModifier` select `Power`, `Loyalty`, or `Influence` through `FactionMetric`. `FactionEffect` continues to mutate only the real vector components through `FactionProperty`; derived Influence cannot be directly set.

## State Visualization

`FactionIndicator` receives the existing `Vector2I` values without storing another copy. `X`, named Power in the domain and presented as Strength in the HUD, uses `0.5 + 0.5 * tanh((Power - 50) / 50)` before interpolation to `50..200%` portrait scale. Only the SVG portrait uses that scale; control bounds, accent background, and loyalty-ring radius remain fixed. `Y` remains unbounded backend Loyalty, but presentation maps it to five levels: Hostile below `-60`, Opposed below `-20`, Uncertain below `20`, Supportive below `60`, and Devoted otherwise. The fixed ring contains five separated blocks and fills one through five blocks for those levels. Block count and discrete crimson-to-gold-to-green color communicate the same qualitative level without exposing progress inside a band.

`ResourceIndicator` divides each resource's current `0..100` display range into five equal bands and selects one `128x128` frame from a horizontal `640x128` SVG atlas. Values outside the range use the first or last frame, but the domain value remains unchanged. Food uses an apple lifecycle, Treasury uses growing coin stores, Stability uses a repaired and expanded fortress, and Prestige uses an increasingly ornate crown.

During an armed choice, `GameScreen` reads `ResourceEffect` and `FactionEffect` data and computes projected values in authored order without applying them. Resource, faction Power, and faction Loyalty changes receive temporary qualitative arrow glyphs. An absolute delta of `10` or more uses a double arrow; smaller nonzero deltas use a single arrow, and an authored set to the current value uses the neutral glyph. Loyalty uses its own glyph beside the segmented ring. If the projection crosses a loyalty level, gained whole blocks appear translucently or blocks expected to disappear receive a crimson overlay; movement within one hidden band shows only the broad arrow. Returning to neutral or resolving the choice clears every preview channel.

The active-deck row renders `DeckResource.Icon` in fixed-size medallions. The icon is content data, not inferred from a deck ID by the UI. Deck display names are retained only as qualitative tooltips; presence in `ActiveDecks` remains the sole source of active-state truth.

Event descriptions render through a centered, BBCode-enabled `RichTextLabel`. `EventAbstract.Description` may contain semantic formatting and inline `res://` images; `EventCard` owns alignment and presentation. Choice previews and result text are escaped and shown as plain text in that same body control, while the title remains stable across event, preview, and result states.

Persistent HUD controls use a higher canvas z-index than `EventArea`. `EventCard.MoveToFront()` may reorder the card within its event area while dragging, but it must never render above the header, faction row, active-deck row, run-end panel, or realm tray.

The HUD mapping is deliberately lossy. UI controls may derive a frame, scale, arc, color, or qualitative tooltip from runtime values, but must not write those derived values back into `KingdomState` or introduce duplicate state fields.

## Diagnostics

`GameLog` is the single terminal-output boundary. Normal messages use `[GAME][CATEGORY]`; failures use `[GAME][ERROR:CATEGORY]`. Debug interactive runs and all autoplay runs enable verbose output.

State mutation logs are emitted where the mutation is owned: resource, faction, deck, queue, and turn deltas come from `KingdomState`; draw, choice, result, succession, and snapshot logs come from `GameSession`; candidate weights and random rolls come from `EventSelector`. This avoids reconstructing behavior from UI callbacks.

## Persistence Flow

1. `Main` creates one code-authored `ContentCatalog`, which validates stable deck/event IDs and owns the resource graph used by the run.
2. New Run constructs the catalog's initial state and atomically replaces the autosave before the first draw. A failed write leaves the previous valid run intact and does not enter gameplay.
3. `GameScreen` emits `BetweenTurnsReached` immediately after a nonterminal choice resolves and advances the turn, before the feedback delay draws another event.
4. `SaveManager` writes a versioned primitive DTO through `autosave.json.tmp` and atomically replaces `user://autosave.json`.
5. Continue validates the complete DTO, base-deck pairs, referenced content IDs, event tracking, and queue order before restoring resources from the same catalog.
6. Exact RNG seed/state is restored, so quitting on a displayed card and continuing reproduces the same next draw from the saved between-turn boundary.
7. Game over or an invalid stalled run deletes the autosave; terminal UI state is not persisted.

Current event, active choices, calculated directions, drag state, result presentation, derived Influence, and live Godot resources are never saved. See [`persistence.md`](persistence.md).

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

`src/Content/DemoContent.cs` constructs Resource instances in code so the first slice is playable without committing to an editor asset layout too early. `ContentCatalog` validates stable IDs, supplies initial deck references, and resolves save IDs against that one resource graph. Production content should move to `.tres` files behind the same catalog boundary in Roadmap Phase 2.

## Known Gaps

- No automated test project or content validator exists.
- Autoplay provides integration coverage but does not replace assertion-based unit tests.
- Deck weights only use `DeckResource.BaseWeight`; event weights support modifiers.
- Weight modifiers provide conditional flat adjustments, not continuous curves.
- Succession cleanup is supplied by each `SuccessionEffect`; deck lifecycle metadata is not finalized.
- Current faction, deck, and resource SVGs are prototype art; event artwork, audio, haptics, and most accessibility controls remain absent.
- UI has a portrait reference resolution and scales on desktop, but device safe-area testing is pending.
