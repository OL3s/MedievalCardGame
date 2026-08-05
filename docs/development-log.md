# Development Log

Append meaningful milestones in reverse chronological order. This is a handoff log, not a commit log.

## 2026-08-05: Five-Block Loyalty Auras

Scope:

- Replaced continuous sigmoid loyalty-aura completion with five separated qualitative blocks.
- Unified block fill, discrete aura color, tooltip labels, and projected block changes behind one loyalty-level calculation.
- Added a separate qualitative change glyph beside the loyalty ring so same-band effects remain visible without exposing hidden progress.
- Kept cross-band gains and losses visible as translucent gained blocks or crimson blocks expected to disappear.

Decisions:

- Backend Loyalty remains an unbounded integer and is not rounded, clamped, or duplicated in state.
- Hostile, Opposed, Uncertain, Supportive, and Devoted map to one through five filled blocks using the existing `-60`, `-20`, `20`, and `60` boundaries.
- Values and projections within one band render identically; only the broad single/double direction glyph communicates their effect.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary loyalty-block smoke scene checked every threshold edge, same-band and cross-band level deltas, identical qualitative tooltips within a band, and redraws for same-band and whole-block consequence previews. The temporary scene was removed after passing.

Next recommended task: visually tune block spacing and loyalty-glyph placement on representative phone and tablet captures.

## 2026-08-05: Added In-Game Menu Access

Scope:

- Added a compact `MENU` button to the top-right game header beside the turn and reign display.
- Routed the button through `GameScreen.MenuRequested` and `Main` to the existing main menu and Options view.
- Kept navigation aligned with the between-turn autosave boundary rather than persisting displayed-card UI state.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary navigation smoke scene started a saved run, pressed the in-game `MENU` button, and confirmed that the existing main menu returned with Continue available. The temporary scene was removed after passing.

Next recommended task: add direct keyboard/controller access to the in-game menu and its Options controls.

## 2026-08-05: Fixed Pointer Drag Snapping and Flicker

Scope:

- Routed physical mouse and touch card interaction through one mouse-event path.
- Kept touch-to-mouse GUI emulation enabled and disabled the reverse mouse-to-touch emulation.
- Read mouse positions from each event's canvas-space `GlobalPosition` instead of polling a separate viewport coordinate source.

Decisions:

- Touch-generated mouse events remain compatible with standard Godot GUI controls and are the only touch events consumed by `EventCard`.
- Native screen-touch events are not handled by the card, so they cannot alternate with emulated mouse updates during one drag.
- A drag uses one event family and one coordinate space from press through release.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary headless interaction scene interleaved deliberately different screen-touch and emulated-mouse coordinates. Only the mouse-event path moved the card, and both physical-mouse and touch-emulated drags preserved their exact requested deltas. The temporary scene was removed after passing.

Next recommended task: retain this native-versus-emulated regression case when the automated test harness is added.

## 2026-08-05: Fixed Faction Indicator Geometry

Scope:

- Decoupled Power-driven SVG portrait scale from the faction block, accent background, and loyalty aura.
- Fixed every loyalty ring to the same radius so Loyalty remains directly comparable across different faction strengths.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary geometry smoke scene assigned six deliberately different Power values while keeping Loyalty equal. All faction controls retained identical dimensions, and a `675x900` capture confirmed equal backgrounds/rings with only the inner portraits changing size. The temporary scene was removed after passing.

## 2026-08-05: Feudal Simulator Menu, Saves, and Faction Influence

Scope:

- Renamed the game and all current player/developer-facing title surfaces to `Feudal Simulator`.
- Added a portrait main menu with conditional primary Continue, New Run, and Options views.
- Persisted fullscreen and reduced-card-motion settings; reduced motion removes the card return tween.
- Added a validated code-authored `ContentCatalog` with stable deck/event lookup.
- Added a versioned primitive autosave containing resources, faction vectors, ordered deck/queue IDs, turn/reign, appearance tracking, and exact event RNG state.
- Autosaved only between events, restored content from stable IDs, paused gameplay visibly on write failure, and invalidated terminal saves before deletion.
- Added `market-town-founded`, whose on-draw effects happen immediately and whose only choice is an upward acknowledgement.
- Added direction-alignment gating so one-choice events cannot be accepted with sideways/downward drags.
- Added authored faction Power effects so portrait arrows and post-resolution resizing are exercised.
- Added derived `FactionMetric.Influence = Power × Loyalty` for conditions and weight modifiers; the bread-riot rules now account for Peasantry size and hostility together.

Decisions:

- Events that simply happen remain `SingleEvent` resources with one choice; no static-event subclass or stored direction was added.
- Influence is calculated in 64-bit arithmetic and is never stored, saved, or directly mutated.
- Continue is shown only for a fully validated save; invalid files surface recovery text and New Run atomically replaces them.
- New Run never deletes a valid previous run before its replacement save succeeds.
- A terminal tombstone replaces valid state before deletion so a delete-specific failure cannot revive a finished dynasty.
- CLI autoplay constructs a fresh catalog/session and never touches interactive save files.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --help
godot --headless --path . -- --autoplay 10 --seed 42
```

Temporary smoke scenes were removed after passing. They verified stable-ID round trips, ordered queues/decks, exact RNG continuation, post-choice autosave, required-field/null-ID/corrupt-version rejection, impossible appearance-history rejection, conditional Continue sizing, Options navigation, static-event on-draw effects, and Up-only acknowledgement alignment. Portrait captures at `675x900` confirmed no-save, Continue, Options, sideways-neutral static-event, upward-armed static-event, and resolved-card states. A focused persistence review was repeated until no actionable save-revival or validation finding remained; the physically unavoidable total-filesystem-write failure is surfaced directly in terminal run UI.

## 2026-08-05: Independent Power and Loyalty Previews

Scope:

- Restricted faction arrow glyphs to Power/Strength effects.
- Added translucent positive and negative projected segments to the loyalty aura.
- Replaced fixed faction display clamps with sigmoid mappings over unbounded Power and Loyalty values.
- Kept scalar resource previews arrow-only.

Decisions:

- Faction Power and Loyalty have no gameplay minimum or maximum.
- Power uses a sigmoid centered at `50` with response scale `50`, preserving the previous midpoint sensitivity while approaching `50..200%` portrait scale asymptotically.
- Loyalty uses a sigmoid centered at `0` with response scale `100`, preserving the previous midpoint sensitivity while approaching empty/full aura completion asymptotically.
- Projected loyalty uses the same curve as current loyalty so the visible segment reflects both the effect and the current position on the curve.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary C# smoke scene verified monotonic sigmoid output at representative low/high values and exercised authored Loyalty projection plus isolated Power and negative-Loyalty previews. The scene was removed after passing. A `675x900` movie capture confirmed that Loyalty changed only the aura, Power changed only the portrait arrow, resources retained arrows, and positive/negative aura segments remained legible.

## 2026-08-05: Reversible Choice and In-Card Results

Scope:

- Unified choice activation and release around the card's configurable commit distance.
- Kept the original event body while neutral, replaced it with `PreviewText` only while a direction is armed, and restored it when the card returned to center.
- Projected resource and faction effects onto their HUD indicators using qualitative change glyphs without mutating kingdom state.
- Replaced the normal per-turn result panel with a sealed result state on the returning event card.
- Retained the separate panel only for terminal run summaries and restart controls.

Decisions:

- A choice is neither previewed nor committed inside `EventCard.CommitDistance`.
- Preview projection evaluates add/set operations in authored order and is cleared before actual effects refresh the HUD.
- Absolute numeric changes of `10` or more use double arrows; smaller nonzero changes use single arrows.
- The event title remains unchanged while the body moves through event, choice, and result states.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary touch-driven smoke scene asserted neutral behavior inside the threshold, choice-body replacement beyond it, restoration after returning to center, cancellation on neutral release, and the sealed result state after committed release. The temporary scene was removed after passing. A `675x900` movie capture was inspected across neutral, armed, restored, and resolved frames; faction/resource glyph placement and result-card readability were correct.

## 2026-08-05: Change Glyphs and HUD Layering

Scope:

- Added really-negative, negative, neutral, positive, and really-positive SVG glyphs.
- Defined identity-icon plus change-glyph BBCode for future consequence descriptions.
- Raised persistent HUD canvas order above the draggable event card.
- Kept drag reordering local to the event area so the card cannot obscure state indicators.

Decisions:

- Single arrows communicate direction; double arrows communicate stronger magnitude.
- Neutral uses an equal sign and does not imply an exact zero unless the content rule says so.
- Change glyphs are presentation vocabulary, not additional kingdom state.
- Header, factions, active decks, results, and realm indicators must remain visible during card dragging.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Godot imported all five change SVGs without warnings, and a portrait frame was rendered for visual inspection.

## 2026-08-05: Rich Event Descriptions

Scope:

- Replaced the plain event-description `Label` with a centered `RichTextLabel`.
- Enabled Godot BBCode for bold, italic, color, and inline `res://` images.
- Added standalone resource icons and bold lead sentences to the four initially drawable demo events.
- Preserved plain-text compatibility for all existing and future descriptions.

Decisions:

- `EventAbstract.Description` stores semantic BBCode; `EventCard` supplies outer centering.
- Inline images use local repository assets and default to approximately `32x32`.
- Event titles, choice previews, and result text remain plain text for now.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A portrait movie frame was rendered to verify centered wrapping, bold text, and inline SVG placement.

## 2026-08-05: Icon-Based Kingdom HUD

Scope:

- Replaced faction labels, exact loyalty numbers, and power bars with six original SVG portraits.
- Mapped faction Power/Strength to `50..200%` portrait scale.
- Mapped faction Loyalty to a color-and-completion aura with qualitative tooltips.
- Created five-frame SVG sheets for Food, Treasury, Stability, and Prestige.
- Replaced exact resource labels, numbers, and progress bars with atlas-selected imagery.
- Created seven deck SVGs, populated `DeckResource.Icon`, and replaced active-deck text chips.
- Added standalone reusable SVG identities for all four realm resources.
- Fixed oversized directional hint panels and removed redundant instruction text.
- Rebalanced the portrait card position and verified a wide desktop layout through captured renders.

Decisions:

- Exact faction/resource values remain backend-only and continue to appear in developer terminal logs.
- Loyalty uses both arc completion and color so the primary signal is not color-dependent.
- Resource atlases are horizontal `640x128` SVGs containing five `128x128` frames.
- Deck icons are content-owned and use `DisplayName` only as a tooltip.
- Values outside the current visual `0..100` range clamp only for presentation; domain state remains untouched.
- Food uses apples, Treasury uses coin stores, Stability uses fortifications, and Prestige uses crowns.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Godot imported all twenty-one SVG assets without warnings. Portrait `675x900` and temporary desktop `1200x900` movie frames were rendered and inspected for overlap and readability.

Next recommended task: add keyboard/controller access to qualitative HUD tooltips, then replace prototype SVGs with final production art.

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
