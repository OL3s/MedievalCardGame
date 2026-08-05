# Roadmap

This roadmap tracks delivery, not the full design vocabulary. The unchecked item nearest the top of the active phase should normally be the next unit of work.

Status: `[x]` implemented and validated, `[ ]` not yet complete.

## Phase 0: Repository Bootstrap

- [x] Add a Godot 4.6 Mono project and entry scene.
- [x] Add a Godot/C# `.gitignore`.
- [x] Establish domain, data, system, content, and UI folders.
- [x] Add contributor and future-agent documentation.
- [x] Verify C# build, editor import, and headless startup.

## Phase 1: Playable Rules Slice

- [x] Implement resources, factions, active decks, turn count, and follow-up queue.
- [x] Implement event and dynamic choice resources.
- [x] Implement resource, faction, and deck conditions.
- [x] Implement conditional event weight modifiers.
- [x] Implement resource, faction, deck, queue, succession, and game-over effects.
- [x] Keep deck selection separate from event selection.
- [x] Implement suppression, cooldowns, and maximum appearances.
- [x] Implement automatic direction layout and closest-choice resolution.
- [x] Implement snap-free mouse and touch card dragging through one touch-to-mouse GUI event stream.
- [x] Display factions, active decks, resources, turns, and reigns.
- [x] Add enough seed content to exercise state transitions and follow-up events.
- [x] Add structured terminal diagnostics for gameplay state and selection decisions.
- [x] Add seeded headless autoplay using random currently valid choices.
- [x] Support one-choice upward acknowledgements for events that happen without a decree.
- [x] Add derived faction Influence using Power multiplied by Loyalty.
- [ ] Add automated tests for deterministic selection and resolution rules.

## Phase 2: Content Pipeline

- [ ] Move prototype events and decks from `DemoContent.cs` into editor-authored `.tres` resources.
- [x] Add a validated runtime catalog for the current code-authored content.
- [ ] Add a content catalog loaded from stable resource paths.
- [ ] Add startup validation for duplicate IDs, missing deck references, invalid base-deck pairs, and zero-choice events.
- [ ] Add validation for unreachable conditional choices and non-positive effective weights.
- [ ] Decide whether deck weights need data-authored modifiers in the MVP.
- [ ] Add final deck icons and event illustrations with explicit import settings.
- [ ] Create a repeatable authoring and review workflow for narrative content.

## Phase 3: Persistence and Dynasty

- [x] Define a versioned save-data DTO containing only minimal runtime state.
- [x] Save resource values, faction vectors, active deck IDs, queued event IDs, turn, reign, RNG, cooldown timing, and appearance counts.
- [x] Load content references by stable ID rather than serializing live Godot resources.
- [x] Autosave after each resolved decree.
- [x] Add new-game, conditional continue, and invalid-save recovery flows.
- [ ] Expand ruler identity and succession rules without introducing duplicate kingdom flags.
- [ ] Define which situation decks survive succession and encode that in authored data.
- [ ] Add save round-trip and migration tests.

## Phase 4: Player Experience

- [x] Replace exact faction/resource bars with qualitative SVG indicators.
- [x] Replace active-deck text chips with SVG icons.
- [x] Add reusable standalone SVG icons for every realm resource.
- [x] Support BBCode formatting and inline icons in event descriptions.
- [x] Add five qualitative change glyphs for icon-based consequence descriptions.
- [x] Keep the draggable card beneath persistent HUD components.
- [ ] Replace prototype SVG art with final production iconography.
- [x] Show qualitative faction/resource consequence previews without revealing exact values.
- [x] Transform a committed event card into its result state before drawing the next event.
- [x] Map unbounded faction Power through a sigmoid curve and Loyalty through five qualitative blocks.
- [x] Add a main menu with primary Continue, New Run, and Options actions.
- [x] Add an in-game header button that returns to the main menu and Options.
- [x] Persist fullscreen and reduced-card-motion options.
- [ ] Add card art, transitions, screen shake, sound, and haptics.
- [ ] Improve layouts for narrow phones, tablets, landscape windows, and safe areas.
- [ ] Add keyboard/controller choice navigation.
- [ ] Add text-scale, contrast, and additional color-independent state options.
- [ ] Add pause, settings, credits, and run-summary screens.

## Phase 5: Content and Balance

- [ ] Establish target resource ranges and overflow policy; tune unbounded faction response curves.
- [ ] Build event sets for all base decks and the first temporary situations.
- [ ] Add multi-event narrative arcs using `NextEvent` sparingly.
- [ ] Add data-driven starvation, plague, rebellion, siege, intrigue, romance, and royal-ball loops.
- [ ] Simulate long runs to detect dead states, dominant choices, and probability spikes.
- [ ] Tune death pressure, heir availability, and average dynasty length.
- [ ] Add localization-ready strings before content volume grows.

## Phase 6: Release Readiness

- [ ] Configure Android and desktop export presets.
- [ ] Add release build automation and smoke tests.
- [ ] Profile startup, allocations, UI redraws, and mobile battery use.
- [ ] Add crash reporting and privacy-conscious diagnostics if required.
- [ ] Complete platform metadata, licensing, attribution, and store assets.

## MVP Exit Criteria

The MVP is complete when a fresh player can start, make touch-driven choices, experience changing resources/factions/decks, continue through at least one succession, lose a dynasty, close the game, and resume the same run without encountering an invalid event state.
