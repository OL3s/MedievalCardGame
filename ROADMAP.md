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
- [x] Keep event draws mutation-free and apply every gameplay effect through a committed choice.
- [x] Keep deck selection separate from event selection.
- [x] Implement suppression, cooldowns, and maximum appearances.
- [x] Implement automatic direction layout and closest-choice resolution.
- [x] Implement snap-free mouse and touch card dragging through one touch-to-mouse GUI event stream.
- [x] Display factions, active decks, resources, turns, and reigns.
- [x] Add enough seed content to exercise state transitions and follow-up events.
- [x] Add structured terminal diagnostics for gameplay state and selection decisions.
- [x] Add seeded headless autoplay using random currently valid choices.
- [x] Support one-choice upward flow for acknowledgements and mandatory outcomes.
- [x] Add derived faction Influence using normal-range effective Power multiplied by Loyalty.
- [x] Keep marriage and heir state in decks rather than a duplicate Family faction meter.
- [x] Reduce kingdom state to Food/Gold and Military/Nobility/Church/Peasantry, with bounded Power and Loyalty.
- [x] Hide unavailable choices and seed a conditional three-choice Border Invasion with an unconditional fallback.
- [x] Expand prototype content with faction-specific Power requirements, capacity losses, gains, and Loyalty consequences.
- [ ] Add automated tests for deterministic selection and resolution rules.

## Active MVP: Dynasty Progression

- [x] Track every ruler's lifespan as the number of decrees resolved during that reign.
- [x] Preserve faction Power and Loyalty, resources, and relevant kingdom state across succession.
- [x] Guarantee that ruler death with an active Heir deck causes succession rather than game over.
- [x] Finalize a dynasty only when a ruler dies without an active Heir deck.
- [x] Calculate dynasty XP as five XP per resolved decree multiplied by the number of rulers reached.
- [x] Add a stable run ID and persist completed reign lifespans in the between-turn autosave.
- [x] Add a separate versioned player profile containing every completed dynasty and its awarded XP.
- [x] Make completed-run awards idempotent so one run ID can grant XP only once.
- [x] Derive player level from lifetime XP with a 100-XP first level and 35-percent compounding level costs.
- [x] Show turn/reign context, projected dynasty XP inside the level bar, and projected level progress during play.
- [x] Show an ordered ruler breakdown, final multiplier, awarded XP, and lifetime level progress at dynasty end.
- [x] Add a main-menu lifetime level bar and browsable completed-dynasty history.
- [x] Generate and persist a high-variety dynasty shield identity across Continue, gameplay, run end, and History.
- [x] Keep settings reset, content stalls, and autoplay from granting or deleting profile progression; confirmed abandonment awards the current projected dynasty XP.
- [x] Add deterministic tests for reign boundaries, scoring, levels, save/profile validation, duplicate-award prevention, and heir-safe death.
- [ ] Validate the complete new run -> heir -> succession -> no-heir death -> XP award -> history flow through the interactive UI.

## Phase 2: Content Pipeline

- [x] Move prototype events and decks from `DemoContent.cs` into editor-authored `.tres` resources.
- [x] Add a validated runtime catalog for manifest-authored content.
- [x] Centralize visible resource bands and six signed resource/faction change tags for consistent authoring.
- [x] Add a content catalog loaded from stable resource paths.
- [x] Add startup validation for duplicate IDs, missing deck references, and zero-choice events; base-deck-pair validation remains part of the broader content audit.
- [ ] Add validation for unreachable conditional choices and non-positive effective weights.
- [x] Add data-authored deck weight modifiers for faction Power-scaled revolt danger.
- [ ] Add final deck icons and event illustrations with explicit import settings.
- [x] Create a repeatable authoring and review workflow for narrative content.
- [x] Add a debug-only developer hub and complete semantic asset gallery, including production consequence states, as the foundation for future authoring tools.
- [x] Add a paginated CLI capture for the complete production asset gallery and its semantic-state manifest.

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
- [x] Preview deck additions and removals as animated transient active-deck tiles with smooth commit and cancellation transitions.
- [x] Distinguish every visible condition-gated choice with a persistent cool-teal special-choice treatment.
- [x] Explain each visible condition-gated choice with a compact icon rail derived from its authored requirements.
- [x] Transform a committed event card into its result state before drawing the next event.
- [x] Show the actual selected source deck icon on each decree and preserve it through result feedback.
- [x] Show timed outcome progress and support a persisted tap-to-continue alternative.
- [x] Map unbounded Power and Loyalty to shared zero-through-four tags, with a thin inner semantic Power ring and five Loyalty expressions without overflow decoration.
- [x] Keep faction portraits full-size while using a tighter Strength aura and a Loyalty badge centered between the portrait and faction name.
- [x] Pair five-frame resource art with matching four-segment value rings.
- [x] Preview Power/resource changes with shared directional neutral overlays plus projected debt/overcharge wraps, show Loyalty magnitude with one through three arrows, and interpolate between default, focused, and de-emphasized unfocused indicator states without a looping pulse.
- [x] Centralize the five resource, Power, and Loyalty bands as named derived metrics shared by HUD presentation, conditions, and weight modifiers.
- [x] Add a streamlined main menu with primary Continue, New Run, Options, and Exit Game actions.
- [x] Add in-game return-to-menu navigation through platform cancel controls; retain the header menu button implementation hidden for possible reuse.
- [x] Persist fullscreen, indicator-name visibility, reduced-motion, outcome-advance, and default-on tutorial options.
- [x] Add settings reset and confirmed scored run abandonment to the active-run menu, with matching CLI actions.
- [ ] Implement tutorial presentation using the existing default-on preference.
- [ ] Add card art, transitions, screen shake, sound, and haptics.
- [x] Add a narrow 9:16 portrait reference with responsive card/decree geometry and continuously expanding faction spacing.
- [x] Open desktop builds in a standard 16:9 window while preserving the portrait mobile reference through expanded canvas stretching.
- [ ] Improve layouts for tablets, mobile landscape, unusually narrow devices, and platform safe areas.
- [x] Add two-step animated arrow-key swipes and context-sensitive Escape behavior.
- [x] Center the side decree panels for three-choice events without changing their diagonal input directions.
- [x] Validate card-aware radial hints for one through nine choices and add numbered keyboard selection above four.
- [x] Add focused menu navigation and analog-stick card dragging with explicit controller release/cancel actions.
- [x] Pair controls with reusable text-plus-SVG hints that detect connected controllers and auto-switch to the last meaningful pointer, touch, keyboard, or gamepad input.
- [x] Refine resource progression art to match the faction portraits' bold outlined visual style.
- [x] Add the crowned ruler menu mark and simplify the mobile HUD's header and resource tray framing.
- [x] Reserve the in-game header center safe area with approximately balanced title and run-progress widths; keep the icon-only menu control hidden.
- [x] Add persisted desktop and phone preview-resolution options that fit the usable desktop while preserving aspect ratio.
- [x] Consolidate active decks and compact Food/Gold indicators into one balanced state row with heading-free rounded-square deck tiles.
- [ ] Add text-scale, contrast, and additional color-independent state options.
- [x] Add a dedicated scored run-summary screen for no-heir game over and confirmed abandonment.
- [ ] Add pause, in-run settings, and credits screens.

## Phase 5: Content and Balance

- [x] Establish unbounded resource, Power, and Loyalty debt/overcharge policy with faction availability restricted to tags `0..4`.
- [x] Define the 125-event foundation, faction Power/Loyalty programs, and four ten-event revolt decks in [`docs/planned-events.md`](docs/planned-events.md).
- [x] Author and catalog the complete 125-event foundation plus four faction-revolt onsets.
- [x] Expand the production catalog to exactly 2,000 standalone events through a reproducible reviewed matrix-authoring pipeline.
- [x] Add a kingdom-wide Plague deck with authored onset, pressure, recovery, succession, and no-heir death paths.
- [x] Add a Gold-driven Bankruptcy deck with authored low-Gold onset, debt pressure, restructuring exits, and succession persistence.
- [x] Prioritize event-driven Starvation and Bankruptcy onset at Depleted resources and recovery at Steady resources without threshold-triggered mutation.
- [ ] Tune faction response curves and debt/overcharge pressure.
- [x] Build event sets for all base decks and the first temporary situations.
- [ ] Add multi-event narrative arcs using `NextEvent` sparingly.
- [ ] Add further data-driven siege, intrigue, romance, and royal-ball loops.
- [ ] Simulate long runs to detect dead states, dominant choices, and probability spikes.
- [ ] Tune death pressure, heir availability, and average dynasty length.
- [ ] Add localization-ready strings before content volume grows.

## Phase 6: Release Readiness

- [x] Configure a runnable non-Gradle Android debug preset and verify APK export.
- [x] Add branded boot splash and legacy/adaptive Android launcher icons.
- [ ] Verify one-click deployment and launch on a physical Android device.
- [ ] Configure production Android and desktop release presets.
- [ ] Add release build automation and smoke tests.
- [ ] Profile startup, allocations, UI redraws, and mobile battery use.
- [ ] Add crash reporting and privacy-conscious diagnostics if required.
- [ ] Complete platform metadata, licensing, attribution, and store assets.

## MVP Exit Criteria

The MVP is complete when a fresh player can start, make touch-driven choices, experience changing resources/factions/decks, continue through at least one succession, lose a dynasty only after dying without an heir, receive the decree-lifespan XP award, review the completed dynasty, close the game, and resume the same active run without encountering an invalid event state.
