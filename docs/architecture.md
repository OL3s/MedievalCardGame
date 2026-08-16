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

`KingdomState` owns Food, Gold, four faction vectors, active deck references, the follow-up queue, and the current turn. Resources, faction Power, and faction Loyalty are unbounded within the runtime integer representation. Power and Loyalty share a normal `0..100` range and start at `50`, allowing persistent debt and overcharge without adding state fields. The player-facing HUD never displays exact faction or resource numbers.

`GameSession` owns one dynasty run. It coordinates selection and resolution, tracks event appearance turns/counts, records the current event and active choices, counts reigns, owns a stable run ID, immutable generated shield design, and completed ruler lifespans, owns typed game-over status, and retains the event RNG seed/state. Lifespans count resolved decrees. The shield is generated from the run ID without consuming event RNG, then persisted as identity so future generator revisions cannot alter an existing dynasty. Its between-turn snapshots are consumed by `SaveManager`; the session itself performs no filesystem work, so autoplay remains side-effect free.

While a card is presented, `GameSession` also retains transient draw provenance. Normal weighted selection returns the exact selected deck with the event; queued events carry no source deck and present as follow-ups. Provenance is cleared with the current event after resolution and is never saved or inferred from catalog membership, because one canonical event may belong to multiple decks and follow-up-only events belong to none.

`DeckResource`, `EventAbstract`, `EventChoice`, conditions, weight modifiers, and effects are Godot resources. The concrete MVP event type is `SingleEvent`.

`scenes/main.tscn` is the application entry point. `Main` parses only user arguments after Godot's `--` separator. It can run `AutoplayRunner`, `ProgressionTestRunner`, reset settings, finalize an abandoned autosave, or start `AssetGalleryCaptureRunner` as exclusive CLI modes without constructing the interactive menu. Gallery capture and autoplay never touch saves or the player profile. Otherwise `Main` creates one `ContentCatalog`, loads the independent player profile, and displays `main_menu.tscn`. New Run creates and immediately saves a fresh between-turn session. Continue validates and restores the autosave before constructing `game_screen.tscn`. `RunFinalizer` is the shared GUI/CLI source of truth for no-heir game over and abandonment: it derives the finished summary, atomically records the idempotent profile award, and only then invalidates the autosave. Gameplay cancel returns through `Main` to that same menu; it does not serialize the currently displayed card. The equivalent header menu button remains wired but hidden while platform cancel controls are the supported path. Main-menu Exit Game also routes through `Main` and quits the scene tree without mutating the between-turn autosave. Confirmed abandonment restores the valid between-turn session, finalizes its current partial reign, and routes to `run_end.tscn`. Debug builds additionally expose a developer hub; `Main` owns transitions to its tools, and those screens remain independent of `GameSession` and save mutation.

`AssetGallery` recursively discovers image files below `res://assets`, checks presentation coverage, and routes known categories through production controls or exact BBCode dimensions. `HudAssets` is the shared source for faction, resource, and Loyalty paths/colors used by both `GameScreen` and the gallery. Resource sheets, consequences, persistent debt/overcharge, and overflow previews use real `ResourceIndicator` instances; factions, Loyalty faces and consequences, plus persistent Power debt/overcharge and previews, use real `FactionIndicator` instances. Deck previews read `DeckResource.Icon` from the actual `ContentCatalog` and share `DeckIconBadge` with `GameScreen`. Generated heraldry uses the same production `DynastyShield` control for all 24 charges, every shape/pattern pairing, and compact/large run contexts. Unknown future images remain visible as unclassified assets until a semantic presenter is added. See [`developer-tools.md`](developer-tools.md).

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

A one-active-choice event uses the same `SingleEvent` and `EventChoice` resources as every other event. Runtime layout assigns that choice to Up and uses a generic proceed prompt because it may be an unavoidable outcome, the only available decree, or a conditional succession outcome. Drawing and presentation are mutation-free; even an unavoidable occurrence places its effects on the upward choice and applies them only after commitment.

Choice conditions hide unavailable choices before layout, input mapping, and HUD previews. `border-invasion` is the seed example: Attack requires Military PowerBand at least Weak, Hire mercenaries requires GoldBand at least Scarce, and Accept their demands is unconditional. The fallback keeps the event drawable when the other choices are hidden.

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
13. When the persisted tap-to-advance option is enabled, result processing remains paused with no timer circle until the player taps the card or presses Enter/Space. The same completion path then draws the next event or requests the dedicated run-end scene.
14. `RunEndScreen` presents game-over or abandonment context, ruler lifespans, the multiplier, and the award. Its lifetime XP bar interpolates from the prior profile total to the awarded total and recalculates level progress while crossing thresholds; reduced motion snaps to the final state.

Directions are runtime-only and never stored on `EventChoice`. Alignment gating prevents perpendicular drags from arming a direction; critically, a single active choice accepts an upward swipe rather than every drag direction. `ContentCatalog` rejects events with more than nine authored choices, guaranteeing that the condition-filtered active list also fits the supported presentation.

On desktop, `EventCard._UnhandledKeyInput` uses arrows when there are at most four active choices. The first arrow applies the pointer path's closest-direction and alignment rules, then animates the card for `0.11` seconds toward the selected choice's exact radial direction. This makes Right and Left visibly diagonal in a three-choice layout. Repeating that arrow enters the shared guarded commit path; its opposite returns to neutral. Five through nine active choices instead map clockwise display numbers to the number row and numpad. The first number holds its exact direction, the same number commits, another number changes the held preview, and Backspace returns to neutral. Reduced motion skips keyboard tweens, while key releases and echoes never resolve choices. Pointer dragging remains available for every layout. Escape is reserved for screen navigation.

`EventCard._Input` maps the left gamepad stick to the same bounded card offset, commit distance, alignment test, and preview path as pointer dragging. A `0.22` radial deadzone is removed before scaling the remaining stick travel to `MaximumDragDistance`. The south face button (`A`/Cross) acts as pointer release and commits only while an aligned preview is armed; the east face button (`B`/Circle) cancels an active controller drag. Returning the stick to its deadzone also restores neutral presentation. When no controller drag is active, the east face button remains the built-in `ui_cancel` path to the menu. The south face button also advances a tap-to-continue result.

`InputMethodTracker` keeps one presentation-only last-input category: Pointer, Touch, Keyboard, or Gamepad. Initialization chooses Touch on mobile, Gamepad on desktop when `Input.GetConnectedJoypads()` is nonempty, and Keyboard on other desktop starts. A click or held-button mouse drag selects Pointer; touch events select Touch and suppress their synthetic mouse event for `400` milliseconds; non-echo key presses select Keyboard; deliberate gamepad button presses or axis motion of at least `0.35` select Gamepad. Passive mouse motion does not replace a gamepad/keyboard hint. `Input.JoyConnectionChanged` selects a newly connected controller and tracks the latest gamepad device ID; disconnecting another controller has no effect, while disconnecting the active one retains Gamepad if a replacement remains or falls back to Touch/Keyboard. The static change signal updates the current menu or card immediately and persists naturally across screen replacement without entering game state or saves.

`InputGlyphs` owns BBCode references to reusable SVGs for pointer drag, touch drag, left stick, keyboard arrow keys, gamepad directional controls, number keys, south/east face-button positions, Enter, and Escape. Keyboard arrows use the familiar inverted-T PC key cluster, while gamepad navigation retains a separate generic directional pad. `EventCard` renders its two prompt rows as `RichTextLabel`s and combines only the active input category's glyphs with short text for neutral, armed, and result states. Armed prompts continue to follow the gesture actually in progress. The icons describe physical control position rather than a controller brand; text remains present for recognition and accessibility. Main-menu actions remain text-first, with an auto-switching glyph legend beneath them.

`GameScreen` positions each choice panel along its runtime direction. For three-choice layouts, the two lower diagonal runtime directions retain their drag and keyboard behavior while their panels align with the card's vertical center as Left/Right decrees. The distance is the larger of the established ellipse radius and the distance needed for the panel rectangle to clear the centered card on either axis. Panels remain inside the hint layer except for the explicit narrow-width horizontal SafeArea allowance. Conditional panels derive a compact left requirement rail from the filtered `EventChoice.Conditions`: faction, resource, and deck identity sit above the relevant Power/resource direction, Loyalty face, or deck-presence glyph; two requirement pairs sit side by side in authored order. `Main` supplies the existing `ContentCatalog` to `GameScreen` only so inactive deck IDs can resolve their canonical icon; the rail remains presentation-only and stores no availability state. This keeps panels visible and explanatory without changing authored directions or condition evaluation.

The project uses a `675x1200` logical portrait reference and opens desktop at `1280x720`. `canvas_items` stretching with `expand` keeps phone-shaped windows on the portrait contract while a desktop aspect exposes additional logical width around the same reference height. At the reference width, the event card is `364x460`, decree panels are `175x88`, and panels may bleed `22` logical pixels into the SafeArea margin so Left/Right retain readable width with only about `20` pixels beneath the card. From an event-area width of `631` through `856`, card and panel widths interpolate back to `460` and `205`, while margin bleed falls to zero. Resizing neutralizes an in-progress card gesture before applying new offsets.

Enter and Space do not choose decrees. They call `ResultAdvanceRequested` only while a tap-to-advance result is actively waiting, sharing the existing click/tap path. Timed outcomes ignore those keys and retain their normal `1.65`-second progression.

`GameScreen` handles unconsumed Escape before emitting its existing menu request, so gameplay returns to the main menu without writing the displayed card. Android's Back notification is deferred through the same request after Godot's default Back-to-quit behavior is disabled. `MainMenu` applies Escape or Android Back from deepest to shallowest presentation state: close the abandon confirmation, close Options or History, then request application exit. Desktop input is marked handled before screen replacement, and Android notification handling is deferred, so one action cannot return to the menu and immediately exit it.

The gameplay header keeps its center clear for phone camera cutouts. The dynasty shield and two-line `FEUDAL` / `SIMULATOR` title form a compact left lockup, while the run-progress group remains right-aligned; the expanding spacer between them owns the notch-safe center.

`MainMenu` gives initial focus to Continue or New Run, moves focus into Options and the abandon confirmation when they open, and restores focus to the control that opened each layer when it closes. The confirmation temporarily removes its underlying Options controls from focus navigation. A shared high-contrast gold focus outline makes keyboard and gamepad navigation visible; Godot's built-in `ui_up`, `ui_down`, `ui_left`, `ui_right`, and `ui_accept` actions provide arrow-key and D-pad behavior.

## Faction Calculations

`FactionState` remains one `Vector2I`: `X = Power`, `Y = Loyalty`. Both are unbounded, share normal boundaries at `20`, `40`, `60`, and `80`, and start at `50`. `FactionBands` is the single threshold owner for Power blocks Frail through Dominant and Loyalty blocks Hostile through Devoted. `ResourceBands` owns the same boundaries for Depleted through Overflowing. Values below normal remain block `0`; values above normal remain block `4`; no negative or fifth tag exists. Influence uses effective Power in `0..100` multiplied by effective Loyalty sentiment mapped from `0..100` to `-100..100`, preserving hostile, neutral, and supportive pressure without allowing overflow to invert or amplify the normal range.

The numeric factions are Military, Nobility, Church, and Peasantry. Family composition and merchants are not constituencies with Power or Loyalty: the `single`, `married`, and `heir` decks already own broad household and succession state, while trade consequences use Gold or relevant existing factions. Family-themed events may still change concrete resources or the response of an actual political faction, but must not add a parallel family-status meter.

`ResourceCondition` and `ResourceWeightModifier` evaluate only named resource bands. `FactionCondition` and `FactionWeightModifier` can evaluate raw values, Influence, or named bands, but `ContentCatalog` rejects raw Power/Loyalty metrics specifically in event and choice availability. Availability must use the visible resource, Power, or Loyalty tags. Raw integers remain authoritative state and diagnostics, while ordinary resource and faction effects resolve one of six signed `ValueChange` tags to `-20`, `-10`, `-5`, `+5`, `+10`, or `+20`.

Power requirements do not consume Power. Content lowers Power only for real losses of soldiers, estates, religious institutions, or workers, while funding and organization may raise it. Loyalty determines whether that capacity aids or threatens the ruler; it does not replace Power as a prerequisite.

## State Visualization

`FactionIndicator` receives the existing `Vector2I` values without storing another copy. Power maps to zero through four Strength segments on the normal ring and draws complete `25`-point debt/overcharge tiers on a separate thin concentric ring inside it. Red debt fills from the left and green overcharge fills from the right; a dark gap prevents either semantic color from blending into the faction accent. The display saturates beyond `-100` or `200` while raw state continues accumulating. Loyalty maps to five faces at the same boundaries but deliberately has no visible debt/overcharge cue.

Faction controls always use `ExpandFill`, so their row naturally distributes available width without a breakpoint. Their `116`-pixel minimum and smoothly calculated separation provide the narrow-width constraint; separation interpolates from `-2` to `2` pixels and may tighten as far as `-8` only when needed to fit. Resource controls are fixed `54x54` peers of active-deck tiles, grouped at the right edge of the shared `64`-pixel state row. Indicator art and ring geometry remain fixed, preserving qualitative readability.

`ResourceIndicator` divides each resource's normal `0..100` display range into five equal bands and selects one frame from its SVG atlas. The same frame index emphasizes zero through four segments on a fixed four-part ring. Values below zero keep the first frame/zero block and fill a red debt wrap over `-100..0`; values above `100` keep the final frame/four blocks and fill a green overcharge wrap over `100..200`. Both wraps reuse the original ring, saturate visually after one complete wrap, and leave raw state unchanged.

During an armed choice, `EffectProjection` computes fixed and Power-scaled numeric effects in authored order without mutating state; `GameScreen` only renders its result. Resource, Power, and Loyalty projections remain unbounded. A scaled effect reads projected Power at its exact position in the effect array, matching commitment order. Projected resource and Power values below zero or above `100` draw the same thin red debt or green overcharge inner ring used by resolved state. A dark loss stroke at block zero receives a slim pale keyline so entering or deepening debt remains visible against the depleted outer ring. Loyalty previews keep the current expression and add one through three directional markers without exposing overflow.

The combined state row renders `DeckResource.Icon` in rounded square `54x54` tiles from the left and Food/Gold indicators at the right edge. Armed choices simulate ordered `DeckEffect` and `SuccessionEffect` changes only in this presentation layer: additions enter as transparent enlarged tiles with a green `+`, removals remain as full-opacity enlarged tiles with a rust `-`, replacements and succession show every outgoing and incoming deck, and unaffected tiles use the same unfocused state as other realm indicators. Every tile owns a reversible transition that restarts from its current scale and opacity, so returning to neutral animates existing deck tiles back to default even during rapid direction changes. The fixed-size HBox child owns layout only; its inner visual owns scale and opacity so container sorting cannot reset an active tween. State refresh reconciles active deck IDs while preserving matching badge instances instead of rebuilding the HBox; committed additions therefore animate from preview to neutral, outgoing badges fade on the non-layout layer, and unchanged badges reverse smoothly. Commitment preserves the armed preview until effects have resolved, preventing a projected addition from being discarded and recreated as an already-default tile. Returning to neutral reparents uncommitted transient additions to that same non-layout layer, so they fade out at their current position while the HBox immediately restores the actual active-deck count without state mutation. When `GameSettings.ShowIndicatorNames` is enabled, the deck section shows one uppercase `ACTIVE DECKS` label beneath the tiles, aligned with the first tile, and both deck and resource sections use matching `70`-pixel named heights. The row grows to `84` pixels for focused previews. When names are hidden, the heading is hidden and only the square/icon footprint remains. Deck icons remain content data rather than being inferred from deck IDs, while resources remain views over numeric `KingdomState` values rather than becoming decks. Deck display names and resource bands are retained as qualitative tooltips; presence in `ActiveDecks` remains the sole source of active-state truth. The compact state row leaves the expanding deck container more room before it approaches the fixed resource group.

Event descriptions render through a centered, BBCode-enabled `RichTextLabel`. `EventAbstract.Description` may contain semantic formatting and inline `res://` images; `EventCard` owns alignment and presentation. Choice previews and result text are escaped and shown as plain text in that same body control, while the title remains stable across event, preview, and result states.

Persistent HUD controls use a higher canvas z-index than `EventArea`. `EventCard.MoveToFront()` may reorder the card within its event area while dragging, but it must never render above the header, faction row, combined state row, or run-end panel.

The HUD mapping is deliberately lossy. UI controls may derive a frame, scale, arc, color, or qualitative tooltip from runtime values, but must not write those derived values back into `KingdomState` or introduce duplicate state fields.

## Diagnostics

`GameLog` is the single terminal-output boundary. Normal messages use `[GAME][CATEGORY]`; failures use `[GAME][ERROR:CATEGORY]`. Debug interactive runs and all autoplay runs enable verbose output.

State mutation logs are emitted where the mutation is owned: resource, faction, deck, queue, and turn deltas come from `KingdomState`; draw, choice, result, succession, and snapshot logs come from `GameSession`; candidate weights and random rolls come from `EventSelector`. This avoids reconstructing behavior from UI callbacks.

## Persistence Flow

1. `Main` loads `content/content_catalog.tres` into one `ContentCatalog`, which validates and binds stable deck/event IDs and owns the resource graph used by the run.
2. New Run constructs the catalog's initial state and atomically replaces the autosave before the first draw. A failed write leaves the previous valid run intact and does not enter gameplay.
3. `GameScreen` emits `BetweenTurnsReached` immediately after a nonterminal choice resolves and advances the turn, before the feedback delay draws another event.
4. `SaveManager` writes a versioned primitive DTO through `autosave.json.tmp` and atomically replaces `user://autosave.json`.
5. Continue validates complete faction/resource sets, base-deck pairs, referenced content IDs, event tracking, and queue order before restoring state. Resource, Power, and Loyalty debt/overcharge are valid.
6. Exact RNG seed/state is restored, so quitting on a displayed card and continuing reproduces the same next draw from the saved between-turn boundary.
7. A no-heir game over or confirmed abandonment records its idempotent profile award before deleting the autosave; an invalid stalled run deletes the autosave without awarding progression. Terminal UI state is not persisted.

`user://profile.json` is a separate versioned progression boundary owned by `ProfileManager`. Each finished record stores a stable run ID, immutable dynasty shield design, UTC completion time, typed game-over/abandonment ending, ordered ruler lifespans, scoring version, and awarded XP. A no-heir ending stores only positive lifespans. Abandonment may store a zero-length final reign when the current ruler resolved no decrees; earlier completed reigns remain positive. Lifetime XP and level are derived. Awards are keyed by run ID, so replaying a retained terminal autosave cannot grant XP twice. Settings reset, content stalls, and autoplay do not modify the profile.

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

Numeric bands never mutate deck state automatically. Authored onset and recovery events use conditions plus deck/event weight modifiers to become available and urgent, while committed `DeckEffect`s remain the only normal transition path. `ConditionalWeightModifier` supplies reusable AND-gated adjustments across resource, faction-band, and deck-presence conditions without crisis-specific runtime branches.

## Current Content Boundary

`content/content_catalog.tres` explicitly registers standalone deck and event resources in deterministic order. Choices, conditions, modifiers, and effects remain event-owned subresources. Cross-content fields store stable IDs; `ContentCatalog` binds them to canonical resources, validates references, supplies initial decks, and resolves save IDs against that one graph. Resource paths are loading metadata rather than persisted gameplay identity.

The catalog currently contains exactly 2,000 events. The reviewed 136-event foundation remains directly authored, while `tools/generate_event_portfolio.py` reproducibly emits 1,864 additional standalone resources and their deterministic deck/manifest registration. Generated resources cross the same loading and validation boundary as direct resources. `content/expanded_event_inventory.json` records generated ownership for review; it is not loaded as gameplay state.

The `plague` deck is the broad state that a kingdom-wide epidemic is active. Its Default-deck onset has a low fixed random likelihood while Plague is inactive and has no Food-based modifier. Authored onset choices add it, recovery choices remove it, and numeric pressure is represented through existing resources and factions rather than severity fields. Plague survives succession because it is omitted from ruler-specific cleanup; terminal plague events use the standard complementary heir-succession and no-heir-game-over choices.

The `starvation` and `bankruptcy` decks use authored hysteresis rather than threshold observers. Depleted Food or Gold, combined with the corresponding inactive deck, makes its Default-deck onset more than 99 percent likely through matching deck and event modifiers. Steady-or-better Food or Gold similarly prioritizes the active crisis deck and its recovery event. Every transition still occurs only after a committed choice, and exact numeric state remains solely in the resource. Both crises can recur because their onset events are not appearance-capped; Bankruptcy survives succession because obligations belong to the kingdom and crown rather than one ruler.

## Known Gaps

- Focused progression assertions cover dynasty lifecycle, scoring, levels, save/profile restoration, duplicate awards, and heir-safe terminal handling; broader deterministic selection and content-validation coverage remains pending.
- Deck and event weights both support ordered additive modifiers; broader validation of reachable worst-case effective weights remains pending.
- Weight modifiers provide conditional flat adjustments, not continuous curves.
- Succession cleanup is supplied by each `SuccessionEffect`; deck lifecycle metadata is not finalized.
- Current faction, deck, and resource SVGs are prototype art; event artwork, audio, haptics, and most accessibility controls remain absent.
- UI has a narrow 9:16 portrait reference and restores wider geometry responsively; tablet, landscape, unusually narrow device, and platform safe-area testing remain pending.
