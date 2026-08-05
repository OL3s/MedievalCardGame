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
- [x] Implement mouse and touch card dragging.
- [x] Display factions, active decks, resources, turns, and reigns.
- [x] Add enough seed content to exercise state transitions and follow-up events.
- [x] Add structured terminal diagnostics for gameplay state and selection decisions.
- [x] Add seeded headless autoplay using random currently valid choices.
- [ ] Add automated tests for deterministic selection and resolution rules.

## Phase 2: Content Pipeline

- [ ] Move prototype events and decks from `DemoContent.cs` into editor-authored `.tres` resources.
- [ ] Add a content catalog loaded from stable resource paths.
- [ ] Add startup validation for duplicate IDs, missing deck references, invalid base-deck pairs, and zero-choice events.
- [ ] Add validation for unreachable conditional choices and non-positive effective weights.
- [ ] Decide whether deck weights need data-authored modifiers in the MVP.
- [ ] Add icons and event illustrations with explicit import settings.
- [ ] Create a repeatable authoring and review workflow for narrative content.

## Phase 3: Persistence and Dynasty

- [ ] Define a versioned save-data DTO containing only minimal runtime state.
- [ ] Save resource values, faction vectors, active deck IDs, queued event IDs, turn, reign, cooldowns, and appearance counts.
- [ ] Load content references by stable ID rather than serializing live Godot resources.
- [ ] Autosave after each resolved decree.
- [ ] Add new-game, continue, and explicit save-recovery flows.
- [ ] Expand ruler identity and succession rules without introducing duplicate kingdom flags.
- [ ] Define which situation decks survive succession and encode that in authored data.
- [ ] Add save round-trip and migration tests.

## Phase 4: Player Experience

- [ ] Replace text-only indicators with final faction, deck, and resource iconography.
- [ ] Show consequence previews without revealing unintended exact values.
- [ ] Add card art, transitions, screen shake, sound, and haptics.
- [ ] Improve layouts for narrow phones, tablets, landscape windows, and safe areas.
- [ ] Add keyboard/controller choice navigation.
- [ ] Add reduced-motion, text-scale, contrast, and color-independent state options.
- [ ] Add pause, settings, credits, and run-summary screens.

## Phase 5: Content and Balance

- [ ] Establish target value ranges and explicit overflow policy for resources and faction stats.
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
