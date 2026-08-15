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
| CLI | `MedievalCardGame.Cli` | Argument parsing, headless simulation, and developer command dispatch |
| Diagnostics | `MedievalCardGame.Diagnostics` | Cross-cutting structured terminal output |
| Persistence | `MedievalCardGame.Persistence` | Primitive save DTOs, validation, and stable-ID restoration |
| Application | `MedievalCardGame.Application` | Select interactive or CLI startup mode |
| UI | `MedievalCardGame.UI` | Presentation, input, feedback, and scene wiring |
| Developer | `MedievalCardGame.Dev` | Debug-only previews and future content-authoring workspaces |

Dependencies point inward: UI and effects coordinate through `GameSession`; data resources do not query controls; domain state does not depend on the scene tree.

## Runtime Ownership

`KingdomState` owns Food, Gold, four faction vectors, active deck references, the follow-up queue, and the current turn. Resources and faction Power are unbounded within the runtime integer representation, allowing debt below `0` and overcharge above `100`; Loyalty remains bounded to `-100..100`. The player-facing HUD never displays exact faction or resource numbers; exact values remain available to rules, saves, diagnostics, and autoplay.

`GameSession` owns one dynasty run. It coordinates selection and resolution, tracks event appearance turns/counts, records the current event and active choices, counts reigns, owns a stable run ID and completed ruler lifespans, owns typed game-over status, and retains the event RNG seed/state. Lifespans count resolved decrees. Its between-turn snapshots are consumed by `SaveManager`; the session itself performs no filesystem work, so autoplay remains side-effect free.

`DeckResource`, `EventAbstract`, `EventChoice`, conditions, weight modifiers, and effects are Godot resources. The concrete MVP event type is `SingleEvent`.

`scenes/main.tscn` is the application entry point. `Main` parses only user arguments after Godot's `--` separator. It can run `AutoplayRunner`, `ProgressionTestRunner`, reset settings, abandon the autosave, or start `AssetGalleryCaptureRunner` as exclusive CLI modes without constructing the interactive menu. Gallery capture and autoplay never touch saves or the player profile. Otherwise `Main` creates one `ContentCatalog`, loads the independent player profile, and displays `main_menu.tscn`. New Run creates and immediately saves a fresh between-turn session. Continue validates and restores the autosave before constructing `game_screen.tscn`. On a typed no-heir ending, `Main` atomically records the idempotent profile award before invalidating the autosave. Gameplay cancel returns through `Main` to that same menu and its Options view; it does not serialize the currently displayed card. The equivalent header menu button remains wired but hidden while platform cancel controls are the supported path. Main-menu Exit Game also routes through `Main` and quits the scene tree without mutating the between-turn autosave. Options emits a confirmed abandon intent, while `Main` owns deletion and menu reconstruction. Debug builds additionally expose a developer hub; `Main` owns transitions to its tools, and those screens remain independent of `GameSession` and save mutation.

`AssetGallery` recursively discovers image files below `res://assets`, checks presentation coverage, and routes known categories through production controls or exact BBCode dimensions. `HudAssets` is the shared source for faction, resource, and Loyalty paths/colors used by both `GameScreen` and the gallery. Resource sheets, consequences, persistent debt/overcharge, and overflow previews use real `ResourceIndicator` instances; factions, Loyalty faces, consequences, persistent debt/overcharge, and overflow previews use real `FactionIndicator` instances. Deck previews read `DeckResource.Icon` from the actual `ContentCatalog` and share `DeckIconBadge` with `GameScreen`. Unknown future images remain visible as unclassified assets until a semantic presenter is added. See [`developer-tools.md`](developer-tools.md).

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

A one-active-choice event uses the same `SingleEvent` and `EventChoice` resources as every other event. Runtime layout assigns that choice to Up and uses a generic proceed prompt because it may be an acknowledgement, the only available decree, or a conditional succession outcome. Content that has already happened places its mutation in `OnDrawEffects`; its upward choice merely acknowledges it.

Choice conditions hide unavailable choices before layout, input mapping, and HUD previews. `border-invasion` is the seed example: Attack requires Military Power `>= 30`, Hire mercenaries requires Gold `>= 25`, and Accept their demands is unconditional. The fallback keeps the event drawable when the other choices are hidden; no border-invasion boolean or stored choice direction exists.

Filtering empty decks before the weighted draw is a defensive refinement of the concept's pseudocode. It prevents a selected empty deck from stalling a turn while preserving separate deck and event probability.

## Choice Resolution Flow

1. `ChoiceLayoutResolver` distributes valid choices around the card in source order.
2. Godot maps touch to mouse input for the GUI, while mouse-to-touch emulation remains disabled. `EventCard` therefore handles one mouse-event stream for either device, starts every press in a neutral state, and tracks pointer displacement in canvas space.
3. Inside `CommitDistance`, the original event body remains visible and no choice is armed.
4. Crossing `CommitDistance` while meeting `MinimumDirectionAlignment` arms the closest direction, replaces only the card body with `PreviewText`, and asks `GameScreen` to project that choice's numeric and deck effects onto the HUD.
5. Returning inside `CommitDistance` restores the event body and clears every projected consequence without mutating runtime state.
6. Releasing beyond the threshold commits that active-choice index without first broadcasting a cancellation-style neutral preview; releasing inside it cancels and clears the preview.
7. `EventResolver` applies effects in authored order.
8. `EventChoice.NextEvent`, when present, enters the follow-up queue.
9. A succession finalizes the current ruler's inclusive decree lifespan, consumes Heir, preserves all faction Power/Loyalty and resources, and starts the next reign. A no-heir game over finalizes the last lifespan.
10. `KingdomState` advances the turn and the HUD refreshes from actual state.
11. The same card keeps its title, changes to a sealed outcome state, and displays `ResultText` in its body.
12. By default, `GameScreen` advances one elapsed-result value for `1.65` seconds; `EventCard` renders that normalized value as a circular filling line, holds the complete ring for one rendered frame, and then begins the next event.
13. When the persisted tap-to-advance option is enabled, result processing remains paused with no timer circle until the player taps the card or presses Enter/Space. The same completion path then draws the next event or presents dynasty loss.

Directions are runtime-only and never stored on `EventChoice`. Alignment gating prevents perpendicular drags from arming a direction; critically, a single active choice accepts an upward swipe rather than every drag direction. `ContentCatalog` rejects events with more than nine authored choices, guaranteeing that the condition-filtered active list also fits the supported presentation.

On desktop, `EventCard._UnhandledKeyInput` uses arrows when there are at most four active choices. The first arrow applies the pointer path's closest-direction and alignment rules, then animates the card for `0.11` seconds toward the selected choice's exact radial direction. This makes Right and Left visibly diagonal in a three-choice layout. Repeating that arrow enters the shared guarded commit path; its opposite returns to neutral. Five through nine active choices instead map clockwise display numbers to the number row and numpad. The first number holds its exact direction, the same number commits, another number changes the held preview, and Backspace returns to neutral. Reduced motion skips keyboard tweens, while key releases and echoes never resolve choices. Pointer dragging remains available for every layout. Escape is reserved for screen navigation.

`EventCard._Input` maps the left gamepad stick to the same bounded card offset, commit distance, alignment test, and preview path as pointer dragging. A `0.22` radial deadzone is removed before scaling the remaining stick travel to `MaximumDragDistance`. The south face button (`A`/Cross) acts as pointer release and commits only while an aligned preview is armed; the east face button (`B`/Circle) cancels an active controller drag. Returning the stick to its deadzone also restores neutral presentation. When no controller drag is active, the east face button remains the built-in `ui_cancel` path to the menu. The south face button also advances a tap-to-continue result.

`InputMethodTracker` keeps one presentation-only last-input category: Pointer, Touch, Keyboard, or Gamepad. Initialization chooses Touch on mobile, Gamepad on desktop when `Input.GetConnectedJoypads()` is nonempty, and Keyboard on other desktop starts. A click or held-button mouse drag selects Pointer; touch events select Touch and suppress their synthetic mouse event for `400` milliseconds; non-echo key presses select Keyboard; deliberate gamepad button presses or axis motion of at least `0.35` select Gamepad. Passive mouse motion does not replace a gamepad/keyboard hint. `Input.JoyConnectionChanged` selects a newly connected controller and tracks the latest gamepad device ID; disconnecting another controller has no effect, while disconnecting the active one retains Gamepad if a replacement remains or falls back to Touch/Keyboard. The static change signal updates the current menu or card immediately and persists naturally across screen replacement without entering game state or saves.

`InputGlyphs` owns BBCode references to reusable SVGs for pointer drag, touch drag, left stick, keyboard arrow keys, gamepad directional controls, number keys, south/east face-button positions, Enter, and Escape. Keyboard arrows use the familiar inverted-T PC key cluster, while gamepad navigation retains a separate generic directional pad. `EventCard` renders its two prompt rows as `RichTextLabel`s and combines only the active input category's glyphs with short text for neutral, armed, and result states. Armed prompts continue to follow the gesture actually in progress. The icons describe physical control position rather than a controller brand; text remains present for recognition and accessibility. Main-menu actions remain text-first, with an auto-switching glyph legend beneath them.

`GameScreen` positions each choice panel along its runtime direction. For three-choice layouts, the two lower diagonal runtime directions retain their drag and keyboard behavior while their panels align with the card's vertical center as Left/Right decrees. The distance is the larger of the established ellipse radius and the distance needed for the panel rectangle to clear the centered card on either axis. Panels remain inside the hint layer except for the explicit narrow-width horizontal SafeArea allowance. This keeps panels visible without changing authored directions.

The project uses a `675x1200` logical portrait reference and opens desktop at `1280x720`. `canvas_items` stretching with `expand` keeps phone-shaped windows on the portrait contract while a desktop aspect exposes additional logical width around the same reference height. At the reference width, the event card is `364x460`, decree panels are `175x78`, and panels may bleed `22` logical pixels into the SafeArea margin so Left/Right retain readable width with only about `20` pixels beneath the card. From an event-area width of `631` through `856`, card and panel widths interpolate back to `460` and `205`, while margin bleed falls to zero. Resizing neutralizes an in-progress card gesture before applying new offsets.

Enter and Space do not choose decrees. They call `ResultAdvanceRequested` only while a tap-to-advance result is actively waiting, sharing the existing click/tap path. Timed outcomes ignore those keys and retain their normal `1.65`-second progression.

`GameScreen` handles unconsumed Escape before emitting its existing menu request, so gameplay returns to the main menu without writing the displayed card. Android's Back notification is deferred through the same request after Godot's default Back-to-quit behavior is disabled. `MainMenu` applies Escape or Android Back from deepest to shallowest presentation state: close the abandon confirmation, close Options or History, then request application exit. Desktop input is marked handled before screen replacement, and Android notification handling is deferred, so one action cannot return to the menu and immediately exit it.

`MainMenu` gives initial focus to Continue or New Run, moves focus into Options and the abandon confirmation when they open, and restores focus to the control that opened each layer when it closes. The confirmation temporarily removes its underlying Options controls from focus navigation. A shared high-contrast gold focus outline makes keyboard and gamepad navigation visible; Godot's built-in `ui_up`, `ui_down`, `ui_left`, `ui_right`, and `ui_accept` actions provide arrow-key and D-pad behavior.

## Faction Calculations

`FactionState` remains one `Vector2I`: `X = Power`, `Y = Loyalty`. Power is unbounded and Loyalty is constrained to `-100..100`. `FactionBands` is the single threshold owner for the five named Power bands (Frail, Weak, Established, Strong, Dominant) and Loyalty bands (Hostile, Opposed, Uncertain, Supportive, Devoted). PowerBand clamps conceptually rather than mutating state: all debt remains Frail/block `0`, and all overcharge remains Dominant/block `4`; no negative or fifth tag exists. `KingdomState.GetFactionMetric()` derives these ordinals from raw values so conditions, weight modifiers, and HUD presentation cannot drift. Rules that need practical pressure use `Influence = (long)clamp(Power, 0, 100) × Loyalty`, preventing debt from inverting Influence and overcharge from exceeding normal maximum capacity. None of these derived metrics are persisted as duplicate state.

The numeric factions are Military, Nobility, Church, and Peasantry. Family composition and merchants are not constituencies with Power or Loyalty: the `single`, `married`, and `heir` decks already own broad household and succession state, while trade consequences use Gold or relevant existing factions. Family-themed events may still change concrete resources or the response of an actual political faction, but must not add a parallel family-status meter.

`FactionCondition` and `FactionWeightModifier` select `Power`, `Loyalty`, `Influence`, `PowerBand`, or `LoyaltyBand` through `FactionMetric`. Band metrics consume their typed enum target fields instead of a raw numeric `Value`, making an authored check such as Peasantry `LoyaltyBand == Hostile` exactly match the angry HUD face. `FactionEffect` continues to mutate only the real vector components through `FactionProperty`; derived metrics cannot be directly set.

Power requirements do not consume Power. Content lowers Power only for real losses of soldiers, estates, religious institutions, or workers, while funding and organization may raise it. Loyalty determines whether that capacity aids or threatens the ruler; it does not replace Power as a prerequisite.

## State Visualization

`FactionIndicator` receives the existing `Vector2I` values without storing another copy. Power maps to five levels at `20`, `40`, `60`, and `80`, emphasizing zero through four segments on a four-part ring. Power below `0` retains level zero and fills that ring backward with a red debt wrap over `-100..0`; Power above `100` retains level four and fills forward with a green overcharge wrap over `100..200`. The overflow display saturates outside those visual ranges while raw state continues accumulating. Loyalty remains bounded to `-100..100` and independently selects the persistent expression badge. These presentation values are derived and never duplicate faction state.

Faction controls always use `ExpandFill`, so their row naturally distributes available width without a breakpoint. Their `116`-pixel minimum and smoothly calculated separation provide the narrow-width constraint; separation interpolates from `-2` to `2` pixels and may tighten as far as `-8` only when needed to fit. Resource controls are fixed `54x54` peers of active-deck tiles, grouped at the right edge of the shared `64`-pixel state row. Indicator art and ring geometry remain fixed, preserving qualitative readability.

`ResourceIndicator` divides each resource's normal `0..100` display range into five equal bands and selects one frame from its SVG atlas. The same frame index emphasizes zero through four segments on a fixed four-part ring. Values below zero keep the first frame/zero block and fill a red debt wrap over `-100..0`; values above `100` keep the final frame/four blocks and fill a green overcharge wrap over `100..200`. Both wraps reuse the original ring, saturate visually after one complete wrap, and leave raw state unchanged.

During an armed choice, `GameScreen` computes projected effects in authored order without mutating state. Resource and Power projections remain unbounded, while Loyalty projections retain the `-100..100` clamp. The existing neutral-light gain and neutral-dark loss overlays still communicate direction and broad magnitude. A projected value below zero or above `100` additionally draws the same red debt or green overcharge wrap used by resolved state. Loyalty previews keep the current expression and add one through three directional markers. Focused, unfocused, reduced-motion, and preview-clearing behavior remain shared across both indicator types.

The combined state row renders `DeckResource.Icon` in rounded square `54x54` tiles from the left and Food/Gold indicators at the right edge. Armed choices simulate ordered `DeckEffect` and `SuccessionEffect` changes only in this presentation layer: additions enter as transparent enlarged tiles with a green `+`, removals remain as full-opacity enlarged tiles with a rust `-`, replacements and succession show every outgoing and incoming deck, and unaffected tiles use the same unfocused state as other realm indicators. Every tile owns a reversible transition that restarts from its current scale and opacity, so returning to neutral animates existing deck tiles back to default even during rapid direction changes. The fixed-size HBox child owns layout only; its inner visual owns scale and opacity so container sorting cannot reset an active tween. State refresh reconciles active deck IDs while preserving matching badge instances instead of rebuilding the HBox; committed additions therefore animate from preview to neutral, outgoing badges fade on the non-layout layer, and unchanged badges reverse smoothly. Commitment preserves the armed preview until effects have resolved, preventing a projected addition from being discarded and recreated as an already-default tile. Returning to neutral reparents uncommitted transient additions to that same non-layout layer, so they fade out at their current position while the HBox immediately restores the actual active-deck count without state mutation. When `GameSettings.ShowIndicatorNames` is enabled, the deck section shows one uppercase `ACTIVE DECKS` label beneath the tiles, aligned with the first tile, and both deck and resource sections use matching `70`-pixel named heights. The row grows to `84` pixels for focused previews. When names are hidden, the heading is hidden and only the square/icon footprint remains. Deck icons remain content data rather than being inferred from deck IDs, while resources remain views over numeric `KingdomState` values rather than becoming decks. Deck display names and resource bands are retained as qualitative tooltips; presence in `ActiveDecks` remains the sole source of active-state truth. The compact state row leaves the expanding deck container more room before it approaches the fixed resource group.

Event descriptions render through a centered, BBCode-enabled `RichTextLabel`. `EventAbstract.Description` may contain semantic formatting and inline `res://` images; `EventCard` owns alignment and presentation. Choice previews and result text are escaped and shown as plain text in that same body control, while the title remains stable across event, preview, and result states.

Persistent HUD controls use a higher canvas z-index than `EventArea`. `EventCard.MoveToFront()` may reorder the card within its event area while dragging, but it must never render above the header, faction row, combined state row, or run-end panel.

The HUD mapping is deliberately lossy. UI controls may derive a frame, scale, arc, color, or qualitative tooltip from runtime values, but must not write those derived values back into `KingdomState` or introduce duplicate state fields.

## Diagnostics

`GameLog` is the single terminal-output boundary. Normal messages use `[GAME][CATEGORY]`; failures use `[GAME][ERROR:CATEGORY]`. Debug interactive runs and all autoplay runs enable verbose output.

State mutation logs are emitted where the mutation is owned: resource, faction, deck, queue, and turn deltas come from `KingdomState`; draw, choice, result, succession, and snapshot logs come from `GameSession`; candidate weights and random rolls come from `EventSelector`. This avoids reconstructing behavior from UI callbacks.

## Persistence Flow

1. `Main` creates one code-authored `ContentCatalog`, which validates stable deck/event IDs and owns the resource graph used by the run.
2. New Run constructs the catalog's initial state and atomically replaces the autosave before the first draw. A failed write leaves the previous valid run intact and does not enter gameplay.
3. `GameScreen` emits `BetweenTurnsReached` immediately after a nonterminal choice resolves and advances the turn, before the feedback delay draws another event.
4. `SaveManager` writes a versioned primitive DTO through `autosave.json.tmp` and atomically replaces `user://autosave.json`.
5. Continue validates the complete DTO, bounded Loyalty values, complete faction/resource sets, base-deck pairs, referenced content IDs, event tracking, and queue order before restoring state from the same catalog. Power and resources may contain valid debt or overcharge.
6. Exact RNG seed/state is restored, so quitting on a displayed card and continuing reproduces the same next draw from the saved between-turn boundary.
7. A no-heir game over records its idempotent profile award before deleting the autosave; an invalid stalled run deletes the autosave without awarding progression. Terminal UI state is not persisted.

`user://profile.json` is a separate versioned progression boundary owned by `ProfileManager`. Each completed record stores a stable run ID, UTC completion time, ordered ruler lifespans, scoring version, and awarded XP. Lifetime XP and level are derived. Awards are keyed by run ID, so replaying a retained terminal autosave cannot grant XP twice. Settings reset and run abandonment do not modify the profile.

Current event, active choices, calculated directions, drag state, result presentation, derived Influence, and live Godot resources are never saved. See [`persistence.md`](persistence.md).

Fullscreen, desktop preview resolution, indicator-name visibility, reduced motion, tap-to-advance, and tutorial enablement are player preferences in `user://settings.cfg`, separate from run persistence. Desktop preview resolution defaults to `1280x720` and can switch to the `675x1200` phone aspect; it resizes only windowed non-mobile builds. The requested client size is fitted proportionally to the current screen's usable area after accounting for window decorations, so short desktop displays retain the complete portrait preview instead of entering a renderer/window-manager size mismatch. A preview selection avoids reapplying an unchanged window mode, defers the root `Window.Size` update until the current GUI callback completes, and recenters an actual resize. Faction and resource names, plus tutorial enablement, default to visible/on; timed outcome advancement remains the default. Reduced motion disables card tweens and focus-state interpolation without removing the static 120%-focused, 80%-unfocused, direction, or magnitude cues. Tutorial enablement has no gameplay consumer yet. `GameSettings.ResetToDefaults` restores and writes every default in one operation for both Options and CLI.

## Autoplay Flow

1. `Main` parses `--autoplay <count>` and an optional unsigned `--seed`.
2. `AutoplayRunner` creates the same demo state and `GameSession` as interactive play.
3. `GameSession` draws with its seeded event-selection random stream.
4. A separate derived random stream selects an index from `ActiveChoices` only.
5. The choice resolves through the normal `EventResolver`; no gameplay rule is bypassed.
6. The loop stops at the requested resolved-event count, a valid game over, or an invalid no-event state.
7. `AUTOPLAY_SUMMARY` records the outcome, counts, final turn/reign, ruler count, eligible dynasty XP, and reproducible seed.

Using a separate choice stream prevents the number of choices from consuming event-selection random values. A seed reproduces a run while content order and random-call behavior remain unchanged.

## Deck Rules

Deck IDs are stable, lowercase, kebab-case strings and comparisons are ordinal/case-sensitive. Presence in `KingdomState.ActiveDecks` means active; `DeckResource` has no separate active flag.

`DeckEffect` supports add, remove, and replace. Replacement is used for exclusive state pairs such as `peace`/`war` and `single`/`married`. `KingdomState.AddDeck` rejects duplicate IDs.

Suppression is directional. Each active deck contributes IDs to a suppression set, and matching active decks are excluded from selection but remain visible and active.

## Current Content Boundary

`src/Content/DemoContent.cs` constructs Resource instances in code so the first slice is playable without committing to an editor asset layout too early. `ContentCatalog` validates stable IDs, supplies initial deck references, and resolves save IDs against that one resource graph. Production content should move to `.tres` files behind the same catalog boundary in Roadmap Phase 2.

## Known Gaps

- Focused progression assertions cover dynasty lifecycle, scoring, levels, save/profile restoration, duplicate awards, and heir-safe terminal handling; broader deterministic selection and content-validation coverage remains pending.
- Deck weights only use `DeckResource.BaseWeight`; event weights support modifiers.
- Weight modifiers provide conditional flat adjustments, not continuous curves.
- Succession cleanup is supplied by each `SuccessionEffect`; deck lifecycle metadata is not finalized.
- Current faction, deck, and resource SVGs are prototype art; event artwork, audio, haptics, and most accessibility controls remain absent.
- UI has a narrow 9:16 portrait reference and restores wider geometry responsively; tablet, landscape, unusually narrow device, and platform safe-area testing remain pending.
