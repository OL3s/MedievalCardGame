# Development Log

Append meaningful milestones in reverse chronological order. This is a handoff log, not a commit log.

## 2026-08-16: Native Huawei and Android Launcher Icon

Scope:

- Replaced the opaque-square classic icon with a generated `512x512` PNG containing a large royal-burgundy rounded tile, transparent outer corners, and the existing crowned king.
- Kept the adaptive king inside Android's official centered `264px` safe zone and changed its background to the same rounded timber tile.
- Added a dedicated monochrome king silhouette and configured it for Android 13+ themed icons.
- Switched both the Godot project icon and classic Android launcher icon to the generated PNG while retaining editable SVG sources.

Decisions:

- The tested Huawei/Honor launcher reads the adaptive resources but applies a square mask. Transparent rounded corners therefore belong on its adaptive background as well as the classic fallback; launchers with stronger native masks still crop the same artwork normally.
- The themed background is flat royal burgundy `#552c38`, complementing the purple cloak and aged-gold crown while separating the king's dark outline. No ring, border, or second emblem surrounds the king.
- Regenerate the classic icon after source edits with `inkscape assets/branding/app-icon.svg --export-type=png --export-filename=assets/branding/app-icon.png --export-width=512 --export-height=512`.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
godot --headless --path . --export-debug Android /tmp/opencode/medieval-burgundy-icon.apk
adb install -r /tmp/opencode/medieval-burgundy-icon.apk
```

The warning-free build, editor imports, signed Android export, seeded ten-decree autoplay, and all fifteen deterministic checks passed. The exported adaptive-icon XML contains background, foreground, and monochrome resources. Interactive startup reached the application before reproducing the known Godot/Mono signal-11 headless shutdown crash. Physical captures on Huawei/Honor device `A9VC6R5421000138` confirmed rounded launcher edges, the burgundy background, an unclipped king, the branded splash, the complete menu transition, and a live app process.

## 2026-08-16: Branded Splash and Android App Icon

Scope:

- Recreated the main menu's crowned ruler and two-line title as a clean `675x1200` portrait splash instead of cropping a device screenshot.
- Retained an editable SVG splash source and exported the exact startup PNG consumed by Godot.
- Added a full-frame legacy app icon plus adaptive foreground and plain background SVG layers derived from the same ruler artwork; the king fills most of the frame without a ring or decorative emblem.
- Configured the project icon, full-size boot splash, and Android launcher icon paths.

Decisions:

- The menu's existing `ruler.svg` remains the visual source; the branding variants duplicate its vector geometry only to provide platform-specific canvases and safe padding.
- The splash uses the logical portrait reference dimensions and menu background color so wider or taller phones can scale it without introducing a second layout system.
- The editable SVG is retained beside the generated PNG. Regenerate the PNG with `inkscape assets/branding/splash.svg --export-type=png --export-filename=assets/branding/splash.png --export-width=675 --export-height=1200` after source edits.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
godot --headless --path . --export-debug Android /tmp/opencode/medieval-branding.apk
adb install -r /tmp/opencode/medieval-branding.apk
```

The warning-free build, editor import, signed Android export, seeded ten-decree autoplay, and all fifteen deterministic checks passed. The export no longer emits the missing-project-icon error. Interactive startup reached the application before reproducing the known Godot/Mono signal-11 headless shutdown crash. Physical-device captures on `A9VC6R5421000138` confirmed the branded splash during catalog loading, the subsequent complete menu, and the crowned-ruler launcher icon; the app process remained alive.

## 2026-08-16: Notch-Safe Gameplay Title

Scope:

- Split the in-game `FEUDAL SIMULATOR` title into a compact two-line left-side lockup beside the dynasty shield.
- Increased the empty header center reserved for top-center phone camera cutouts without changing the right-aligned run progress or the main-menu title.

Decisions:

- Reused the existing expanding center spacer rather than introducing device-specific notch state or layout branches.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
godot --headless --path . --export-debug Android /tmp/opencode/medieval-notch-header.apk
```

The warning-free build, editor import, signed Android debug export, seeded ten-decree autoplay, and all fifteen deterministic checks passed. Interactive startup reached `[GAME][APP] Starting interactive game`, then reproduced the known Godot/Mono signal-11 shutdown crash. The connected phone disconnected before the revised APK could be installed, so physical notch review of this exact build remains pending.

## 2026-08-16: Android Content Manifest Loading

Scope:

- Removed the custom C# class hint from the content manifest's `ResourceLoader.Exists` check while retaining the typed `ResourceLoader.Load<ContentManifest>` call and complete catalog validation.
- Fixed exported Android builds incorrectly reporting that `res://content/content_catalog.tres` did not exist even though the manifest and all referenced content were packaged.

Decisions:

- File existence and resource type validation remain separate. Godot's untyped existence check confirms the exported remap path, while the typed load remains the authoritative `ContentManifest` check.
- The Android preset and manifest path are unchanged; package inspection confirmed that the existing `all_resources` export already includes the manifest and all 2,000 event resources.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore --include src/Content/ContentCatalogLoader.cs
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
godot --headless --path . --export-debug Android /tmp/opencode/medieval-content-fixed.apk
adb install -r /tmp/opencode/medieval-content-fixed.apk
```

Formatting and the warning-free build passed. Editor import completed with the known non-fatal Android `EditorSettings` shutdown diagnostic. Seeded autoplay resolved all ten decrees, and all fifteen deterministic checks passed. Interactive startup reached `[GAME][APP] Starting interactive game`, then reproduced the known Godot/Mono signal-11 shutdown crash. The signed arm64 debug APK exported successfully, installed on physical device `A9VC6R5421000138`, launched without the prior manifest error, remained alive, and reached a resumed activity with its first window drawn.

## 2026-08-16: Conditional Choice Requirement Glyphs

Scope:

- Added a compact left requirement rail to every visible condition-gated choice while retaining its cool-teal panel treatment.
- Paired faction portraits with Power direction glyphs or exact Loyalty faces, resource icons with comparison direction glyphs, and canonical deck icons with active/inactive glyphs.
- Stacked each requirement's identity above its reason glyph, placed two requirement pairs side by side, enforced that presentation limit at catalog validation, and kept exact band/comparison wording in pointer tooltips.
- Increased decree panels from `78` to `88` pixels high so the narrow `175`-pixel layout retains readable wrapped choice text beside the glyph rail.
- Injected the already-loaded `ContentCatalog` into `GameScreen` so inactive deck requirements resolve the canonical deck icon without deriving identity from paths or duplicating state.
- Added deterministic coverage for faction Power, faction Loyalty, resources, deck absence, combined requirements, narrow-panel styling, and selected-state retention.

Decisions:

- Requirement visuals are derived only from the filtered choice's existing `Conditions`; no availability labels, booleans, or saved presentation state were added.
- The rail communicates identity and reason at a glance, while tooltips preserve exact distinctions such as `Weak or better` that a compact arrow alone cannot encode.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
git diff --check
```

Formatting and the warning-free build passed. Editor import completed with the known non-fatal Android `EditorSettings` shutdown diagnostic. Seeded autoplay resolved all ten decrees, and all fifteen deterministic checks passed. Interactive startup reached `[GAME][APP] Starting interactive game`, then reproduced the known Godot/Mono signal-11 shutdown crash instead of exiting cleanly.

## 2026-08-16: Current Decree Source Deck

Scope:

- Retained the exact selected `DeckResource` alongside each normally drawn current event and cleared it after resolution.
- Kept queued events source-less and presented them as `FOLLOW-UP`, including events that also have ordinary deck membership.
- Reused the card ornament line for the selected deck icon beside `ROYAL DECREE` and `DECREE SEALED`, without printing the deck name or adding another row.
- Added deterministic coverage for one shared event registered in two decks, queue precedence, provenance clearing, deck-icon retention, and follow-up labels in both decree and result presentation.

Decisions:

- Source deck is transient draw provenance, not event content. No duplicate owner field was added to `EventAbstract`, and no save format changed.
- Catalog reverse lookup is intentionally not used because an event may belong to zero, one, or several decks; only the selector knows which deck produced a normal draw.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
git diff --check
```

Formatting and the warning-free build passed. Editor import completed with the known non-fatal Android `EditorSettings` shutdown diagnostic. Interactive startup reached the production application on each attempt, then hit the known Godot/Mono signal-11 shutdown crash instead of exiting cleanly. Seeded autoplay resolved all ten decrees and logged each normal event's selected source deck. All fifteen deterministic checks passed, including shared-event provenance, queued follow-up handling, source clearing, normal deck-icon and tooltip retention, and follow-up ornament text through result presentation.

## 2026-08-16: Authored Crisis Priority, Special Choices, and Five-XP Decrees

Scope:

- Added reusable `ConditionalWeightModifier` resources whose condition arrays use AND semantics across resource bands, faction bands, and deck presence.
- Made Starvation and Bankruptcy onset require the corresponding Depleted resource plus an inactive crisis deck, and made recovery require the corresponding resource to be Steady or better.
- Added matching `1,000,000` deck and event weight adjustments so one pending onset or recovery transition exceeds 99 percent probability across the complete production pools while retaining separate deck-first and event selection.
- Removed Plague's Food-based onset modifier so epidemic onset remains a separate low fixed random chance.
- Converted all 600 Default events to one or two unconditional choices plus optional choices carrying a resource, PowerBand, or LoyaltyBand requirement; structural deck requirements may accompany those visible gates.
- Gave every visible conditional choice a cool-teal panel/text palette and thicker border that persists through selection, without adding presentation state to content.
- Changed dynasty scoring from one to five XP per resolved decree while retaining the existing ruler multiplier and level curve. Scoring version `2` deliberately invalidates obsolete development profiles.
- Expanded production assertions for Default choice shape, combined weight conditions, exact Depleted/Steady boundaries, above-99-percent deck-plus-event probability, cooldown-free uncapped crisis recurrence, Plague Food independence, obsolete scoring rejection, and real-scene conditional-choice styling.

Decisions:

- Numeric thresholds never add or remove decks directly. Conditions and modifiers only select the lifecycle event; every state transition remains a committed authored `DeckEffect`.
- If Starvation and Bankruptcy transitions become eligible simultaneously, one transition resolves first and the other remains prioritized for the next decree. Two distinct events cannot each own more than 99 percent of one draw.
- Conditional-choice presentation is derived from `EventChoice.Conditions.Count > 0`; no duplicate `IsSpecial` flag is authored or persisted.
- Existing one-XP development profiles are invalidated as empty and atomically replaced on the next award rather than migrated, silently recalculated, or allowed to block future XP.

Validation completed:

```text
python3 -m py_compile tools/generate_event_portfolio.py
python3 tools/generate_event_portfolio.py
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
godot --path . --audio-driver Dummy --rendering-method gl_compatibility -- --capture-asset-gallery /tmp/opencode/medieval-gallery-conditional-choices
git diff --check
```

Generation retained exactly 1,864 generated files and 2,000 catalog events. Formatting and the warning-free build passed. Editor import completed with the known non-fatal Android EditorSettings shutdown diagnostic, interactive startup passed, and all fifteen deterministic checks passed. Seeded autoplay resolved ten decrees, then selected `starvation-begins` at event weight `1,000,000` after Depleted Food raised the Default deck to `1,000,005`; the ten decrees projected `50 XP`. The renderer-backed gallery wrote all eleven pages with `39/39` image coverage, then hit the known signal-11 Godot shutdown crash after publishing the valid manifest.

Next recommended task: run longer seeded simulations focused on simultaneous Food/Gold crisis transitions and visually review conditional-choice contrast on the real portrait card before broader balance tuning.

## 2026-08-16: Two-Thousand-Event Portfolio, Plague, and Bankruptcy

Scope:

- Preserved the reviewed 136-event foundation and added 1,864 standalone `.tres` events for an exact 2,000-event production catalog across 13 decks.
- Added `tools/generate_event_portfolio.py` as a deterministic large-portfolio authoring source, with 96 named settlements and dedicated civic, diplomacy, war, single, married, heir, starvation, disease, and insolvency subject programs.
- Added `content/expanded_event_inventory.json` as the machine-readable generated ownership record and rebuilt affected deck arrays plus the canonical manifest from the same source.
- Added the kingdom-wide `plague` deck, a compact afflicted-household SVG icon, a weighted Default-deck onset, 100 direct pressure events, six authored recovery events, and two heir/no-heir terminal events.
- Kept Plague active through succession and required explicit authored removal rather than severity, stage, ruler-illness, or history state.
- Added the Gold-driven `bankruptcy` deck, a crossed-out-ledger SVG icon, a Scarce-Gold onset, 94 direct debt-pressure events, and six restructuring events where every response removes the crisis.
- Kept Bankruptcy active through succession and retained exact debt solely in Gold rather than duplicating an amount, severity, stage, or ruler flag.
- Rebalanced generated Default-event weights below the reviewed foundation and gave the plague onset stronger relative weight so the much larger always-active pool does not hide existing state transitions.
- Standardized every generated description as a semantic icon, a bold immediate-event sentence, and a separate plain supporting sentence, and made that three-line format part of the canonical authoring contract.
- Expanded deterministic production assertions for exact catalog/deck counts, standalone paths, required text, kebab-case IDs, generated title uniqueness, plague and bankruptcy onset/removal behavior, terminal branching, and succession persistence.
- Updated the README, roadmap, architecture, authoring workflow, visual-language guide, and event portfolio documentation for the expanded catalog.

Decisions:

- Generated output remains ordinary canonical Godot content and crosses the same `ContentCatalog` validation boundary as directly authored events; there is no second runtime event model.
- The reviewed vocabulary and constructors in the generator are edited instead of generated output, because regeneration intentionally replaces all files under `content/events/expanded/`.
- Every ordinary generated event has two unconditional responses and may add one PowerBand, LoyaltyBand, or resource-band response. No generated event stores choice directions or duplicate kingdom state.
- `plague` represents an epidemic affecting the kingdom. Numeric consequences remain in resources and factions, and the active deck alone stores the broad situation.
- `bankruptcy` represents persistent crown insolvency. Gold remains the only exact debt value, while explicit settlements remove the broad crisis deck.

Validation completed:

```text
python3 tools/generate_event_portfolio.py
python3 -m py_compile tools/generate_event_portfolio.py
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
godot --path . --audio-driver Dummy --rendering-method gl_compatibility -- --capture-asset-gallery /tmp/opencode/medieval-gallery-2000-events
git diff --check
```

Generation produced exactly 1,864 files and a 2,000-event manifest. Formatting and the warning-free build passed. Editor import completed with the known non-fatal Android EditorSettings shutdown diagnostic, interactive startup passed, seeded autoplay resolved all ten decrees and exercised plague onset plus continued plague pressure, and all fifteen deterministic checks passed, including low-Gold Bankruptcy onset, universal restructuring exits, and succession persistence. The renderer-backed gallery wrote eleven pages with `39/39` image coverage; manual review confirmed the Plague and Bankruptcy tiles remain recognizable in the production deck badge. After writing the complete capture and summary, Godot hit a signal-11 shutdown crash, so the image evidence is valid but that capture command did not exit cleanly.

## 2026-08-16: Choice-Only Event Mutation

Scope:

- Removed `OnDrawEffects` from the event resource contract, runtime presentation, catalog reference binding, and effect validation.
- Moved the Market Town Gold gain onto its sole choice and rewrote that decree to make collecting the tolls explicit.
- Added a production-content regression proving that drawing the queued Market Town event leaves Gold unchanged and resolving its choice grants the tagged `+5` gain.
- Updated the product rules, canonical event contract, architecture, persistence, portfolio notes, and roadmap to define draw presentation as mutation-free.

Decisions:

- Drawing may consume selection RNG and record appearance history, but it cannot change resources, factions, active decks, queued events, succession, or game-over state.
- An unavoidable occurrence uses one unconditional choice carrying its ordered effects; it does not bypass player commitment through a separate mutation path.
- No save-version migration is required because event effect definitions are catalog content rather than serialized run state, and autosaves already occur between events.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
git diff --check
```

Formatting and the warning-free build passed. Editor import completed with the known non-fatal Android EditorSettings shutdown diagnostic. Interactive startup and seeded autoplay passed, and all fifteen deterministic checks passed, including the new choice-only event mutation regression.

## 2026-08-16: Persistent Generated Dynasty Heraldry

Scope:

- Added a version-1 dynasty heraldry generator seeded independently from the canonical stable run ID through SHA-256.
- Combined eight shield silhouettes, eight field patterns, twelve field colors, twenty-four bold charges, and sixty-four validated field/charge color pairs for `98,304` readable designs.
- Added the production `DynastyShield` vector control with clipped field geometry, coarse small-size charges, dark outer contour, aged-gold keyline, and pointer pass-through.
- Persisted the generated five-part design in `GameSession`, autosaves, run summaries, and completed profile records so later generator revisions cannot alter an existing dynasty's identity.
- Bumped autosaves to version `6` with deterministic version-5 shield migration, and profiles to version `3` with deterministic version-1/2 migration.
- Added validated Continue metadata so the active-run menu can show the saved shield, turn, and reign without constructing a session.
- Added the same shield at `50x50` in gameplay, `62x62` beside Continue, `64x64` in scrollable History cards, and `116x116` at run end.
- Replaced text-only Dynasty History with reverse-chronological shield-bearing cards while preserving ending, date, lifespans, multiplier, and XP.
- Added a generated Asset Gallery section covering all twenty-four charges, three production sizes, and the complete eight-by-eight shape/pattern matrix.
- Expanded deterministic tests for frozen GUID fixtures, canonical IDs, combination arithmetic, sampled distribution, color contrast, exact save/profile round trips, schema migration, Continue metadata, and all four UI bindings.

Decisions:

- Heraldry is immutable presentation identity, not kingdom state, and never affects event selection, scoring, or the gameplay RNG stream.
- Existing version-5 saves and version-1/2 profiles derive the frozen version-1 design from their run ID exactly once; current schemas persist the result explicitly.
- All sixty-four allowed ordered color pairs retain at least `3:1` contrast against both the base field and its pattern shade.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
godot --path . --audio-driver Dummy --rendering-method gl_compatibility -- --capture-asset-gallery /tmp/opencode/medieval-gallery-heraldry-final-2
git diff --check
```

Formatting and the warning-free build passed. Editor import completed with the known non-fatal Android EditorSettings shutdown diagnostic. Interactive startup and seeded autoplay passed, and all fourteen deterministic checks passed. The renderer-backed gallery produced eleven pages with `37/37` image coverage; manual review confirmed all charges, every shape/pattern pairing, compact readability, field clipping, border layering, and high-contrast color treatment.

## 2026-08-16: Scored Abandonment and Dedicated Run End

Scope:

- Changed the active-save main menu to show Continue Reign and Abandon Run while hiding New Run; a save-free menu shows New Run instead.
- Moved confirmed abandonment from Options into the main action stack while retaining its blocking confirmation and focused keyboard/gamepad navigation.
- Added `RunFinalizer` as the shared interactive and CLI boundary that awards profile XP before invalidating either a no-heir or abandoned autosave.
- Made abandonment finalize completed reigns plus the current partial reign and award the same dynasty XP already projected during play.
- Allowed only an abandoned final reign to contain zero decrees, preserving positive completed-reign validation and zero-turn abandonment safety.
- Added `run_end.tscn` and `RunEndScreen` for game-over and abandonment chronicles, with ruler lifespans, totals, multiplier, award status, warnings, and New Dynasty/Main Menu actions.
- Moved terminal XP animation out of gameplay and into the run-end scene; the bar recalculates its threshold and level throughout the fill, while reduced motion snaps to the final value.
- Kept the final game-over decree's ordinary result feedback before the scene transition and retained content stalls as unscored validation failures in gameplay.
- Changed `--abandon-run` from deletion-only maintenance to the non-interactive source-equivalent of scored abandonment, while preserving idempotent success when no autosave exists.
- Expanded deterministic checks for partial and zero-turn abandonment, post-succession scoring, duplicate awards, profile-failure save retention, active-menu controls and confirmation, run-end bindings, and multi-level XP completion.

Decisions:

- Confirmed abandonment makes projected XP permanent using the existing `resolved decrees × rulers reached` formula; it does not introduce a penalty or second scoring system.
- GUI and CLI finalization share one persistence order and stable run-ID idempotency contract.
- Profile format version advances to `2` to persist the typed ending and validate zero-length final reigns only for abandonment; version `1` records migrate as no-heir game-over endings.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
XDG_DATA_HOME=/tmp/opencode/medieval-cli-empty godot --headless --path . -- --abandon-run
git diff --check
```

Formatting and the warning-free build passed. Editor import completed with the known non-fatal Android EditorSettings shutdown diagnostic. Interactive startup loaded the production menu, seeded autoplay resolved all ten requested decrees, and all thirteen deterministic checks passed. The isolated missing-save CLI abandonment completed idempotently without touching the normal user profile or autosave.

## 2026-08-16: MVP Event Foundation Authored

Scope:

- Authored and cataloged 114 new standalone `.tres` events, bringing production content to 136 events across 11 decks.
- Completed the 25-event baseline allocation across Default, Peace, War, Single, Married, and Heir.
- Added 60 faction-program events: five High-Power, five Low-Power, and five High-Loyalty cards for each faction.
- Added `military-coup`, `noble-rebellion`, `church-interdict`, and `peasant-revolt` as persistent ten-event crisis decks with separate Hostile-Loyalty onset events.
- Applied the shared `2/4/6/8/10` deck and onset weight curve from Frail through Dominant Power.
- Gave every revolt broad pressure, weak-state opportunities, organized escalation, a Dominant terminal threat, and an always-drawable authored resolution.
- Preserved five situation events and two follow-up-only events outside the 125-event foundation count.
- Expanded the production manifest test to assert exact revolt resolutions, onset deck additions, all-band deck weights, all-band drawable coverage, and valid-choice fallbacks.
- Added the complete production inventory to `docs/planned-events.md` and updated README and roadmap status.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 100 --seed 42
godot --headless --path . -- --run-tests
git diff --check
```

Formatting and the warning-free build passed. Editor import completed with the known non-fatal Android EditorSettings shutdown diagnostic. Interactive startup loaded the 136-event manifest. The 100-turn request resolved 67 decrees before an authored no-heir starvation death, exercised low-band faction content, started a Noble Rebellion, and retained valid choices throughout. All twelve deterministic checks passed, including the production portfolio and revolt-band coverage assertions. Four independent faction-content reviews found no remaining content defects after correcting three Military prose/effect mismatches.

Next recommended task: run structured playtests across each faction band and revolt, then tune weights, cooldowns, outcome pressure, onset frequency, and dynasty length before promoting the portfolio from `Validated` to `Complete`.

## 2026-08-16: Tagged Event Schema and `.tres` Content Pipeline

Scope:

- Added shared Depleted-through-Overflowing resource bands and changed resource conditions and weight modifiers from raw thresholds to visible tags.
- Replaced 23 arbitrary resource/faction delta values with six signed `ValueChange` tags resolving consistently to `-20`, `-10`, `-5`, `+5`, `+10`, and `+20`.
- Removed unused absolute Set operations from ordinary resource and faction effects.
- Added ordered `EffectProjection` and `FactionPowerScaledResourceEffect`; faction Power bands resolve at `50%`, `75%`, `100%`, `150%`, and `200%` with deterministic rounding.
- Added deck-level weight modifiers and verified the planned revolt danger curve of weights `2`, `4`, `6`, `8`, and `10` across Power bands.
- Replaced live cross-content authoring references with stable deck/event IDs resolved and validated against one canonical catalog graph.
- Added `ContentManifest` and `ContentCatalogLoader`, migrated all seven decks and twenty-two events to standalone `.tres` resources, switched interactive startup, autoplay, tests, and developer tools to the manifest, and removed `DemoContent.cs`.
- Expanded catalog validation for resource tags, value-change tags, null entries/effects/modifiers, raw faction weighting, suppression IDs, deck conditions and weight modifiers, deck transitions, queues, follow-ups, and succession references. Deck events must be the canonical instances explicitly registered by the manifest.
- Corrected selection to choose a deck before evaluating that deck's event weights, so random event modifiers in unselected decks cannot perturb deck selection.
- Kept the Asset Gallery directly runnable by loading the production manifest when a parent scene has not injected its catalog.
- Expanded `docs/content-authoring.md` into the onboarding manual for deciding when to add decks, events, choices, conditions, and follow-ups.
- Added `docs/planned-events.md` with the 125-event foundation, 380-event long-term target, faction identity matrix, high/low Power and high-Loyalty slots, four ten-event revolt decks, onset rules, and migrated prototype review.

Decisions:

- Requirements and consequences are independent: a Scarce resource requirement may expose a MajorLoss choice that enters debt.
- Most decision events should provide two unconditional responses and one gated special response.
- Faction Power represents capacity and may scale outcome magnitude; Loyalty controls willingness and access.
- Hostile Loyalty enables an authored revolt-onset event. The resulting revolt deck persists until an authored resolution, may coexist with other revolts, and becomes both more frequent and more severe at higher Power.
- Stable IDs remain gameplay and save identity; `.tres` paths are loading metadata.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
git diff --check
```

Formatting and the warning-free build passed. Editor import completed with the known non-fatal Android EditorSettings shutdown diagnostic. Interactive startup and seeded autoplay loaded the production manifest and exercised deck-first selection, resource-band conditions, tagged effects, deck replacement, and the stable-ID wedding follow-up. All twelve deterministic checks passed, including resource boundaries, tag resolution, ordered Power scaling, deck weight bands, manifest serialization and registry enforcement, standalone production resources, canonical stable-ID binding, saves, progression, and UI binding.

Next recommended task: author the four revolt deck resources and their first vertical-slice onset, pressure, and resolution events from the slots in `docs/planned-events.md`.

## 2026-08-15: Thin Overflow Overlays and Undecorated Loyalty

Scope:

- Changed resource and Power debt/overcharge from strokes wider than the normal rings to thin lines drawn directly over the original segmented paths.
- Preserved the existing backward debt and forward overcharge progression while keeping the dim or emphasized base blocks visible beneath it.
- Quantized visible resource and Power overflow to complete `25`-point blocks and replaced the gallery's skipped and duplicate saturated samples with all four exact tiers.
- Moved both semantic colors onto a separate thin concentric ring inside the normal blocks so Military red and Food/Peasantry green cannot blend the two channels together; added all-faction contrast examples to the gallery.
- Added a slim pale keyline around dark loss previews at block zero so entering or deepening debt remains visible without changing the normal loss fill.
- Removed persistent and projected Loyalty overflow wraps plus the Loyalty overflow tooltip suffix; Loyalty faces and consequence arrows remain unchanged.
- Removed the two Loyalty overflow sections from the Asset Gallery while retaining unbounded Loyalty backend, save, band, and Influence behavior.

Decisions:

- Only resources and faction Power visibly communicate debt/overcharge for now.
- Loyalty debt/overcharge remains meaningful hidden state but receives no special HUD decoration because the small expression badge does not support the extra ring cleanly.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore --include <changed C# files>
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
godot --path . --audio-driver Dummy --rendering-method gl_compatibility -- --capture-asset-gallery /tmp/opencode/medieval-gallery-thin-overflow
git diff --check
```

Formatting, the warning-free build, startup, seeded autoplay, and all ten deterministic assertions passed. Editor import completed with the known non-fatal Android EditorSettings shutdown diagnostic. The renderer-backed gallery produced eight pages with `37/37` image coverage and seventeen semantic sections. Manual inspection confirmed all four exact debt and overcharge tiers, debt starting on the left and overcharge on the right of the separate inner ring, readable dark separation across every faction accent plus both resources, visible keyed endpoint-loss previews distinct from brighter recovery strokes, projected overflow remaining distinct from consequence strokes, and Loyalty showing only faces and directional arrows.

## 2026-08-15: Shared Faction Blocks and Loyalty Overflow

Scope:

- Changed Loyalty from the signed `-100..100` model to the same normal `0..100` scale as Power; both now start at `50` and accumulate integer debt/overcharge.
- Mapped Loyalty to Hostile, Opposed, Uncertain, Supportive, and Devoted at `20`, `40`, `60`, and `80`, retaining only block tags `0..4` outside the normal range.
- Preserved signed political pressure by deriving Influence from effective Power and Loyalty sentiment centered on `50`.
- Added persistent and projected red/green overflow wraps around the Loyalty expression badge.
- Made `ContentCatalog` reject raw Power or Loyalty metrics in event and choice conditions.
- Converted all prototype Power availability requirements to typed PowerBand comparisons.
- Bumped autosaves to version `5`; version `4` signed-Loyalty saves are intentionally unsupported.
- Expanded deterministic tests and the production asset gallery for Loyalty debt, overcharge, boundaries, persistence, and preview behavior.

Decisions:

- Event and choice availability must match visible faction tags. Raw faction values remain available to effects, diagnostics, Influence, and non-availability systems, but not authored availability conditions.
- Loyalty overflow uses the existing face plus a small semantic wrap rather than adding exact numbers or new faces.
- The prior implementation was checkpointed before this semantic change on branch `feature/dynasty-progression-overflow` at commit `7393eda`.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore --include <changed C# files>
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
godot --path . --audio-driver Dummy --rendering-method gl_compatibility -- --capture-asset-gallery /tmp/opencode/medieval-gallery-overflow
git diff --check
```

Formatting, the warning-free build, startup, seeded autoplay, and all ten deterministic assertions passed. Editor import completed with the known non-fatal Android EditorSettings shutdown diagnostic. Autoplay confirmed every faction starts at `P50/L50` and prototype availability logs named PowerBand comparisons. The renderer-backed gallery produced eight pages with `37/37` image coverage and nineteen semantic sections. Manual inspection confirmed all five new Loyalty ranges, saturated persistent badge wraps, projected overflow transitions, and neutral Loyalty faces throughout the Power-only examples.

## 2026-08-15: Persistent Debt and Overcharge

Scope:

- Made resources and faction Power accumulate integer debt below `0` and overcharge above `100`; Loyalty remains clamped to `-100..100`.
- Kept the five PowerBand values as the only event-facing block tags: all debt remains Frail/block `0`, and all overcharge remains Dominant/block `4`.
- Derived Influence from Power limited to the normal `0..100` capacity range so debt cannot invert political pressure and overcharge cannot exceed normal maximum capacity.
- Replaced endpoint-only continuation marks with persistent red debt and green overcharge wraps on the original segmented resource and Power rings.
- Mapped `-100..0` and `100..200` across one semantic wrap, saturating the presentation beyond those ranges while preserving raw state.
- Added projected wraps for armed choices entering, deepening, recovering, or spending debt/overcharge.
- Expanded the production asset gallery with resolved and preview states for resources and Power, including `-150`/`250` examples proving visual saturation.
- Added deterministic assertions for block boundaries, accumulated recovery, Influence behavior, Loyalty bounds, integer-limit saturation, overflow fractions, outer display frames, and save restoration of debt/overcharge.

Decisions:

- Debt and overcharge are numeric buffers, not new named bands, stored flags, or deck state. Block-based event checks remain restricted to `0..4`; raw Power conditions may still inspect the exact integer when overflow itself matters.
- Existing autosave version `4` already stores integer Power and resources, so the schema is unchanged. Validation now permits all integer Power values and continues rejecting out-of-range Loyalty.
- Exact values remain hidden in the normal HUD. Tooltips add only qualitative `Debt` or `Overcharged` context.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore --include <changed C# files>
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
godot --path . --audio-driver Dummy --rendering-method gl_compatibility -- --capture-asset-gallery /tmp/opencode/medieval-gallery-overflow
git diff --check
```

Formatting, the warning-free build, startup, seeded autoplay, and all nine deterministic assertions passed. Editor import completed with the known non-fatal Android EditorSettings shutdown diagnostic. The renderer-backed gallery produced seven pages with `37/37` image coverage and seventeen semantic sections. Manual inspection confirmed persistent resource and Power wraps at `-150`, `-100`, `-50`, `150`, `200`, and `250`, plus previews entering, deepening, recovering, and spending both debt and overcharge.

## 2026-08-15: Clear Gameplay Header Center

Scope:

- Hid the gameplay hamburger button while retaining its scene node, icon, lookup, and signal wiring for possible reuse.
- Kept Escape and controller cancel as return-to-menu controls, and routed Android Back through the same navigation instead of Godot's default application exit.
- Balanced the visible title and run-progress groups around the expanding clear center by removing the menu icon's occupied width.
- Simplified the run line to turn and reign, removed the live ruler multiplier, and centered projected dynasty XP inside the level bar.
- Vertically centered the complete two-line run-progress group against the `FEUDAL SIMULATOR` title instead of leaving it top-aligned.

Decisions:

- Hiding the header control is presentation-only; the Android bridge aligns platform Back with the existing return-to-menu behavior. Autosave boundaries are unchanged.
- The button is scene-hidden rather than removed from code.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore --include src/UI/GameScreen.cs src/UI/MainMenu.cs src/Cli/ProgressionTestRunner.cs
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
```

Formatting and the warning-free build passed. Editor import, interactive startup, and seeded autoplay passed; the editor emitted the known non-fatal Android EditorSettings shutdown diagnostic. All eight progression assertions passed, including production-scene checks for the simplified run line, embedded XP label, hidden retained menu button, and disabled Android Back-to-quit behavior. Physical Android Back navigation remains part of device validation.

## 2026-08-15: MVP Dynasty XP and Levels

Scope:

- Added per-ruler decree lifespans to `GameSession`, finalized inclusively on succession and no-heir game over.
- Preserved faction Power, faction Loyalty, resources, and relevant kingdom state through succession; runtime now rejects succession without Heir and game over while Heir is active.
- Added catalog validation requiring one complementary heir-succession and no-heir-game-over choice with a typed `NoHeir` terminal cause.
- Added dynasty XP as total resolved decrees multiplied by rulers reached, including the canonical `59 + 24 + 40`, `x3`, `369 XP` example.
- Added a derived lifetime level curve with a `100 XP` first cost and `35%` compounding costs; levels and bar progress are never persisted separately.
- Bumped active autosaves to version `4` with stable run IDs and completed reign lifespans. Earlier prototype saves are intentionally unsupported.
- Added atomic version-1 player profiles containing full completed-dynasty history. Stable run IDs make terminal awards idempotent.
- Added live projected dynasty XP and level progress, an animated terminal ruler/XP summary, a permanent main-menu level bar, and browsable Dynasty History.
- Added the exclusive `--run-tests` CLI mode with eight deterministic assertions covering CLI exclusivity, levels, lifecycle scoring, faction persistence, terminal validation, save restoration, profile idempotency/failure, and production UI bindings.

Decisions:

- A dynasty is one run and each ruler is one reign. Lifespan means resolved decrees, not biological years.
- Faction Loyalty belongs to the dynasty/crown for the MVP and does not reset automatically on death. Succession events may author explicit faction reactions.
- Projected XP is visible during play but becomes permanent only after death without an active Heir deck. Abandonment, settings reset, content stalls, and autoplay do not alter profile progression.
- Profile awards are written before terminal autosave invalidation. A profile-write failure retains the prior autosave for retry, while the run ID prevents duplicate XP after partial failure.
- Lifetime XP is derived from completed records; level, thresholds, and progress are derived from lifetime XP. No duplicate mutable level state was introduced.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore --include <changed C# files>
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
```

Formatting and the warning-free build passed. Editor import, interactive startup, and seeded autoplay passed; the editor emitted the known non-fatal Android EditorSettings shutdown diagnostic. All eight progression assertions passed, including exact `59, 24, 40` lifespans, `369 XP`, preservation of every faction vector through succession, heir-safe terminal rejection, terminal authoring validation, autosave/profile round trips, duplicate-award suppression, profile-write failure, CLI exclusivity, and real main-menu/game-screen progression bindings.

Next recommended task: perform the remaining full interactive progression-flow review, then expand assertions to deterministic deck/event selection, resolution ordering, and broader content reachability while keeping the MVP progression contract stable.

## 2026-08-10: Transient Deck Consequence Previews

Scope:

- Added animated choice-preview states to active-deck tiles.
- Showed newly added decks as transparent tiles and retained removed decks while a choice is armed.
- Simulated ordered add, remove, and replace deck effects without mutating the active-deck state until commitment.
- Added succession cleanup and relationship-deck changes to the same preview projection.
- Changed removal previews to full-opacity enlarged tiles so the outgoing deck is as prominent as the incoming effect.
- Made every deck tile transition reversible from its current visual state, including owned tiles returning from focused or unfocused preview states to neutral.
- Reconciled active deck IDs on result refresh instead of rebuilding the HBox, preserving in-progress reverse transitions through commitment.
- Fixed commitment clearing the armed preview before effects resolved, which discarded the projected addition and recreated it in the default state.
- Moved scale and opacity animation to an inner visual so HBox layout sorting cannot reset a tile's scale during the return transition.

Decisions:

- Added deck tiles grow into the row; returning to neutral moves them to a non-layout layer, where they fade out without allowing rapid preview changes to accumulate HBox layout slots. Removed tiles shrink and fade, while unaffected deck tiles use the existing unfocused treatment.
- Replacements and succession retain outgoing tiles and display incoming tiles together; green `+` and rust `-` markers distinguish additions and removals.
- Deck preview state is transient UI only and is not added to kingdom state, event content, or saves.
- Commitment is not a neutral cancellation: the armed projection remains available until resolved state reconciles the row.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore --include src/UI/DeckIconBadge.cs src/UI/GameScreen.cs src/UI/EventCard.cs src/Dev/AssetGallery.cs
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Formatting, build, editor import, interactive startup, and seeded autoplay passed. The editor check emitted the known non-fatal Android EditorSettings shutdown diagnostic.

A temporary renderer-backed capture restored the current autosave and exercised `marriage-proposal` through the real `EventCard` commit path without writing the save. Frame diagnostics confirmed one retained incoming badge interpolating from translucent `120%` to opaque `100%`, unchanged badges interpolating from `80%` to `100%`, and the outgoing badge fading independently. The temporary capture scene and script were removed; verified review evidence remains outside the repository at `/tmp/opencode/deck-transition-fixed.gif`. The earlier `/tmp/opencode/deck-transition.gif` was discarded as evidence because its readable frame was black.

## 2026-08-09: Centered Three-Choice Side Decrees

Scope:

- Positioned the Left and Right decree panels on the event card's vertical center for exactly three active choices.
- Kept the underlying lower-diagonal runtime directions unchanged for pointer, keyboard, and controller selection.

Decisions:

- This is a presentation-only adjustment: choice order, calculated directions, alignment thresholds, and saved state remain unchanged.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore --include src/UI/GameScreen.cs
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Formatting, build, editor import, interactive startup, and seeded autoplay passed. The editor check emitted the known non-fatal Android EditorSettings shutdown diagnostic.

## 2026-08-09: Ignore Godot Import Metadata

Scope:

- Added `*.import` to `.gitignore` so Godot-generated SVG import metadata does not dirty the worktree after asset scans.
- Removed legacy tracked SVG import metadata from version control; Godot recreates it locally when needed.

Decisions:

- Source SVGs remain tracked and are the canonical asset inputs. Import settings use Godot defaults until explicit per-asset settings are required.
- The generated `.godot/` cache and all generated `*.import` sidecars remain local-only.

Validation completed:

```text
dotnet build MedievalCardGame.sln
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Build, editor import, interactive startup, and seeded autoplay passed. Re-running Godot import recreated local SVG metadata without producing Git status entries because all `*.import` files are now ignored. The editor check emitted the known non-fatal Android EditorSettings shutdown diagnostic.

## 2026-08-09: Expanded Active-Deck Tiles

Scope:

- Moved the `ACTIVE DECKS` heading beneath the deck icon row and made it conditional on `Show indicator names`.
- Changed deck badge panels from `54x50` rounded rectangles to `54x54` square tiles.
- Increased deck tile corner radii from `10` to `16` and enlarged the icon area from `34x34` to `36x36`.
- Removed individual deck-name labels; the single heading aligns with the first deck tile while active deck icons remain tooltip-labeled.

Decisions:

- The active-deck container keeps its left-to-right expansion behavior and now receives the heading's horizontal space before reaching the fixed Food/Gold group.
- Resource and deck sections share the `70px` named height and `84px` focused row height; hidden names retain the compact `54px` tile height.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore --include src/UI/DeckIconBadge.cs
dotnet build MedievalCardGame.sln
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Formatting, build, editor import, interactive startup, and seeded autoplay passed. The editor check emitted the known non-fatal Android EditorSettings shutdown diagnostic.

## 2026-08-09: Screen-Fitted Preview Resizing

Scope:

- Fixed runtime preview changes that could resize Godot's render surface while the Linux window manager retained the old outer window, leaving clipped content and a black region until manual movement.
- Changed preview resizing from the low-level `DisplayServer.WindowSetSize` call to the root `Window.Size` API recommended by Godot.
- Fit desktop and phone preview windows proportionally within the current screen's usable area after accounting for window decorations, then recenter an actual resize.

Decisions:

- `675x1200` remains the phone layout reference and persisted selection. On a desktop too short for that decorated window, only the physical preview size is reduced; `canvas_items` stretching continues to present the complete 9:16 logical layout.
- The existing deferred callback remains useful for leaving the Options signal callback, but it no longer sends an impossible raw size to the window manager.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore --include src/Application/GameSettings.cs
dotnet build MedievalCardGame.sln
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary renderer-backed runtime smoke switched from the phone preview to the desktop preview without manual window interaction. It confirmed client/decorated sizes of `675x1200`/`675x1237` and `1280x720`/`1280x757`, respectively, and verified that the main menu filled the complete logical visible rectangle after each change (`675x1200` portrait and `2133x1200` expanded desktop). The temporary smoke files were removed after passing.

## 2026-08-09: Gold Resource and Shared Indicator Labels

Scope:

- Renamed the second kingdom resource from Treasury to Gold across rules, content, player-facing labels, logs, assets, and documentation.
- Renamed the resource SVG paths to `gold.svg` and `gold_sheet.svg`.
- Added compact uppercase Food and Gold labels beneath their state-row icons.
- Replaced `Show faction names` with `Show indicator names`; it now controls both faction and resource labels.
- Bumped autosaves to version `3` while restoring version-2 `Treasury` values into the `Gold` resource.

Decisions:

- The icon remains `54x50`; only the named resource control adds space below it for a label, and the shared row expands enough for focused resource previews.
- Existing `display/show_faction_names` settings remain a read fallback. New saves write `display/show_indicator_names`.
- Version-2 autosaves are a concrete persisted compatibility boundary, so they are migrated rather than discarded.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

The build completed with zero warnings/errors. Editor import, interactive headless startup, and seeded autoplay completed successfully. The editor check emitted the known non-fatal Android EditorSettings shutdown diagnostic.

## 2026-08-09: Reliable Desktop Preview Resizing

Scope:

- Stopped reapplying an already active window mode when changing the desktop preview resolution.
- Deferred the window-size request until the current GUI callback completes, allowing Linux window-manager configure handling to finish without requiring manual window movement.

Decisions:

- The deferred callback reads the current persisted preview value and confirms the window is still windowed, so rapid selection changes and fullscreen transitions cannot apply a stale size.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

The build completed with zero warnings/errors. Editor import, interactive headless startup, and seeded autoplay completed successfully. The editor check emitted the known non-fatal Android EditorSettings shutdown diagnostic.

## 2026-08-09: Compact Combined State Row

Scope:

- Moved Food and Treasury from the bottom of the game screen to the right edge of the active-deck row.
- Gave deck badges and resource indicators one explicit `54x50` footprint and vertically centered them in a `64`-pixel row.
- Reduced resource art to `30x30` inside a heavier `20`-pixel-radius segmented ring while preserving all five qualitative levels, tooltips, focus states, directional previews, and endpoint marks.
- Rebuilt both five-frame resource sheets and standalone identities around coarse wheat and coin silhouettes that remain legible at the compact size.
- Clarified Treasury progression as one split coin, one coin, two coins, three coins, and a coin bag; the standalone identity now matches the two-coin middle frame.
- Removed the obsolete expanding resource spacing path; the active-deck container now absorbs available width and pins the fixed resource group to the right.

Decisions:

- Sharing a presentation row does not merge state ownership: Food and Treasury remain numeric resources, while active deck presence remains the only broad-state flag.
- A `12`-pixel resource gap leaves both indicators clear when simultaneous consequences scale them to `120%`.
- The state row is sized for the current five-active-deck maximum at the `675x1200` reference without hiding or shrinking any deck icon.

Validation completed:

```text
dotnet format MedievalCardGame.sln --verify-no-changes --no-restore --include src/UI/DeckIconBadge.cs src/UI/GameScreen.cs src/UI/ResourceIndicator.cs
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --path . --audio-driver Dummy --rendering-method gl_compatibility -- --capture-asset-gallery /tmp/opencode/medieval-gallery-compact
```

Formatting passed, and the build completed with zero warnings/errors. Editor import completed with the known non-fatal Android EditorSettings shutdown diagnostic; interactive startup and seeded autoplay succeeded. The production gallery captured six pages with `37/37` image assets represented. Temporary renderer-backed `675x1200` smokes captured three- and five-deck rows, asserted exact resource/deck bounds and right-edge containment, and verified simultaneous full-gain and empty-loss focused endpoint previews without overlap; temporary smoke files were removed.

Next recommended task: verify the compact state row and tooltips on a physical Android device, including touch-held consequence previews.

## 2026-08-09: Crowned Menu Mark and Clearer Mobile HUD

Scope:

- Added the supplied crowned ruler SVG as the main-menu mark above the Feudal Simulator title.
- Replaced the framed in-game header with a borderless, square-cornered color band spanning the full top edge.
- Removed the bottom resource panel wrapper while preserving its resource indicators and responsive spacing.
- Reduced the in-game title and replaced the text menu action with a compact SVG icon so the header center remains open around phone camera cutouts.
- Added a persisted desktop-preview choice between `1280x720` and `675x1200`; mobile platforms retain their physical display size.
- Tightened the main-menu ruler mark, title, and title-line spacing without compressing the menu controls; the crest now slightly overlaps the title lockup.

Decisions:

- The menu mark lives beside the faction avatars in `assets/icons/factions/` because it uses the same 128px avatar construction and palette.
- Resources remain a persistent HUD row; only their decorative container was removed.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

The build completed with zero warnings/errors. Editor import, interactive headless startup, and seeded autoplay completed successfully. The preview-resolution setting remains inert in headless mode by design.

## 2026-08-08: Non-Gradle Android Debug Export

Scope:

- Moved the Godot 4.6 C# project from `net8.0` to `net9.0`, matching the standard Android export template runtime.
- Added the classic `MedievalCardGame.sln` required by Godot's C# export plugin.
- Added a runnable arm64 Android debug preset using the standard non-Gradle export path.
- Enabled ETC2/ASTC texture import support for Android.

Decisions:

- Android debug deployment uses Godot's standard export template rather than a project-local Gradle build template.
- Desktop and Android share `net9.0` because Godot validates the project's default target before non-Gradle Android export.
- The generated `android/` Gradle template and temporary `.csproj.old` backup are not retained.

Validation completed:

```text
dotnet build MedievalCardGame.sln
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . --export-debug Android /tmp/opencode/medieval-card-game-debug.apk
```

The solution build, editor import, startup, seeded autoplay, and non-Gradle Android debug export returned success. Godot published .NET, built, signed, and verified an arm64 APK with the expected package metadata. Godot 4.6 emitted non-blocking headless diagnostics for the absent project icon and Android editor-setting shutdown path. A connected arm64 Android device was detected by one-click deploy; the initial attempt installed and connected over ADB before the missing solution file was corrected, but the device disconnected before a final post-fix launch check.

## 2026-08-08: Shared Faction Bands and Gallery Capture CLI

Scope:

- Added `FactionPowerBand` and `FactionLoyaltyBand` plus centralized exact boundaries in `FactionBands`.
- Added derived `PowerBand` and `LoyaltyBand` metrics to faction conditions and weight modifiers, with typed enum targets for direct authoring.
- Changed `FactionIndicator` to consume the same domain band calculator as rules and diagnostics instead of owning threshold copies.
- Replaced sinusoidal consequence pulsing with one-time interpolation toward default 100%, focused 120%, or unfocused 80%/0.62-opacity targets; processing stops at the target and reduced motion snaps immediately.
- Added `--capture-asset-gallery <output-directory>` to render the complete production gallery as paginated `1280x1200` PNGs plus a semantic manifest.
- Added all five exact Power bands to the gallery and labeled all Power/Loyalty cards with their shared ranges.

Decisions:

- Raw Power and Loyalty remain the only persisted faction values. Named bands and Influence are derived and never added to saves or mutable kingdom state.
- Band-based authoring should use typed `PowerBandValue`/`LoyaltyBandValue`; raw numeric metrics remain available for exact capacity rules and Influence for capacity-weighted sentiment.
- Gallery capture requires trustworthy rendered pixels, so true dummy-renderer `--headless` runs fail explicitly instead of creating blank evidence.

Validation completed:

```text
dotnet format --verify-no-changes --no-restore --include <changed C# files>
dotnet build
godot --headless --path . -- --help
godot --headless --path . -- --capture-asset-gallery /tmp/opencode/medieval-gallery-headless
godot --headless --path . -- --capture-asset-gallery --reset-settings
godot --path . -- --capture-asset-gallery /tmp/opencode/medieval-gallery
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Formatting and build completed with zero warnings or errors. CLI help includes the exclusive capture mode; an option-like missing output was rejected and dummy-renderer capture failed with the intended guidance. Graphical OpenGL capture produced six balanced pages, `35/35` asset coverage, and a fourteen-section manifest with exact page offsets. Manual inspection confirmed the exact five Power/Loyalty ranges, focus states, resource states, normal/endpoint consequences, decks, change glyphs, and input glyphs. Editor import, interactive startup, and seeded autoplay completed successfully. A temporary focused smoke verified every band boundary, a typed Hostile condition at the `-61/-60` boundary, monotonic focus/opacity interpolation to exact targets, capture parsing, and command exclusivity; it passed and was removed. Final read-only review found no actionable issues after staged capture publication and cleanup behavior were tightened.

## 2026-08-08: Three-State Consequence Focus

Scope:

- Replaced the binary affected-state pulse with explicit default, focused, and unfocused presentation states shared by factions and resources.
- Made focused indicators pulse sinusoidally from 100% to 120% size at `1.25` cycles per second and render above their neighbors.
- Made unaffected indicators shrink to 80% size at `0.62` opacity while a choice is armed; returning to neutral restores 100% size and opacity.
- Kept reduced-motion previews static by holding focused indicators at 120% while preserving the unfocused treatment and consequence overlays.
- Retained one shared magnitude calculation for resource, faction Power, and Loyalty previews: below `10`, `10..19`, and `20+` map to one, two, and three steps.
- Added production faction and resource examples for all three focus states to the asset gallery.

Decisions:

- Focus is derived only from a nonzero net expected result. Authored numeric effects that cancel to zero remain unfocused.
- Focus state is transient UI presentation and is never stored in kingdom state, event content, or saves.

Validation completed:

```text
dotnet format --verify-no-changes --no-restore --include src/UI/ConsequenceIndicator.cs src/UI/FactionIndicator.cs src/UI/ResourceIndicator.cs src/UI/GameScreen.cs src/Dev/AssetGallery.cs
dotnet build
godot --headless --path . scenes/dev/asset_gallery.tscn --quit-after 3
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Formatting and build completed with zero warnings or errors. The asset gallery, editor import, interactive startup, and seeded autoplay completed successfully. A temporary focused smoke asserted exact default/focused/unfocused scale and opacity, the focused sine midpoint, preview clearing, and all six signed magnitude examples; it passed and its files were removed afterward.

## 2026-08-08: Unified Consequence Indicators and Gallery

Scope:

- Added `ConsequenceIndicator` as the shared production boundary for resource and faction magnitude thresholds, neutral colors, directional arc geometry, endpoint marks, and affected-state motion.
- Added a sinusoidal `1.0`-to-`1.035` size pulse at `1.25` cycles per second to every affected resource or faction indicator; reduced motion keeps all static cues but disables the pulse.
- Changed resource previews to the same one-third, two-thirds, and full-segment gain/loss logic as faction Power.
- Anchored partial maximum gains and zero losses against their continuation marks so endpoint overlays remain connected.
- Retained ordered unbounded faction intent only when the normal ordered/clamped projection has zero net movement, allowing exact-bound outward cues without changing bounded state.
- Added `HudAssets` so gameplay and developer tools share faction, resource, and Loyalty paths/colors.
- Injected `Main`'s current `ContentCatalog` into the gallery so deck cards consume the same `DeckResource.Icon` values as gameplay.
- Expanded the gallery with normal resource consequence matrices plus empty-underflow and full-overflow matrices for every resource and faction Power.
- Renamed the player option from `Reduce card motion` to `Reduce motion` to reflect its wider effect.

Decisions:

- Absolute deltas below `10`, from `10` through `19`, and at least `20` remain the shared one-, two-, and three-step thresholds for resource segments, Power segments, and Loyalty arrows.
- Developer consequence cards instantiate `ResourceIndicator` and `FactionIndicator`; no gallery-only consequence renderer exists.
- Resources remain unbounded. Faction state remains clamped, and endpoint continuation is presentation of authored outward pressure rather than additional stored capacity.

Validation completed:

```text
dotnet format --verify-no-changes --no-restore --include src/UI/ConsequenceIndicator.cs src/UI/HudAssets.cs src/UI/FactionIndicator.cs src/UI/ResourceIndicator.cs src/UI/GameScreen.cs src/Dev/AssetGallery.cs
dotnet build
godot --headless --path . scenes/dev/asset_gallery.tscn --quit-after 3
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Formatting and build completed with zero warnings or errors. A temporary focused smoke verified every magnitude boundary, active pulses on both production indicator types, and exact scale restoration when previews clear; its files were removed afterward. The direct gallery scene, interactive startup, and seeded autoplay completed successfully. The first editor check loaded successfully but emitted the known Mono leaked-reference shutdown warnings; an immediate retry exited cleanly.

## 2026-08-08: Consequence Preview Gallery

Scope:

- Added a Loyalty Consequence Previews category with the current neutral face plus all one-, two-, and three-arrow gain and loss states.
- Added a Power Consequence Previews category with all one-third, two-thirds, and full-segment gain and loss states.
- Rendered every state through the production `FactionIndicator.SetConsequencePreview` path rather than duplicating gallery-only drawings.

Validation completed:

```text
dotnet format --verify-no-changes --no-restore --include src/Dev/AssetGallery.cs
dotnet build
godot --headless --path . scenes/dev/asset_gallery.tscn --quit-after 3
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Formatting and build completed with zero warnings or errors. The asset-gallery scene, editor import, interactive startup, and seeded autoplay completed successfully.

## 2026-08-08: Centered Loyalty Faces

Scope:

- Moved each faction's persistent Loyalty expression from the ring's upper-right edge to its open lower center, between the portrait and faction name.
- Moved the one-through-three-arrow consequence marker to the expression's right edge so it does not extend into the faction label.
- Preserved the existing portrait, ring, expression, label, and row sizes in both named and compact layouts.

Validation completed:

```text
dotnet format --verify-no-changes --no-restore --include src/UI/FactionIndicator.cs
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Formatting and build completed with zero warnings or errors. Editor import, interactive headless startup, and seeded autoplay completed successfully. The face ends above the label boundary in named mode and remains within the `116`-pixel compact indicator when names are hidden.

## 2026-08-08: Directional Power Magnitude Previews

Scope:

- Changed faction Power consequence previews from full target-segment overlays to directional one-third, two-thirds, or full-segment fills.
- Made gains fill forward from the target segment's start and losses fill backward from its end while preserving neutral light/dark colors.
- Applied proportional lengths to maximum-gain and zero-loss continuation marks.
- Extended Loyalty consequence markers from one or two arrows to one, two, or three arrows using the same magnitude calculation.

Decisions:

- Absolute deltas below `10`, from `10` through `19`, and at least `20` map to one, two, and three magnitude steps respectively.
- Power segment length and Loyalty arrow count now communicate the same broad magnitude without exposing exact values or adding state.
- Resource previews retain their existing full-segment behavior.

Validation completed:

```text
dotnet format --verify-no-changes --no-restore --include src/UI/FactionIndicator.cs
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Formatting and build completed with zero warnings or errors. Editor import, interactive headless startup, and seeded autoplay completed successfully; autoplay exercised both a one-third `-5` Power preview case and a two-thirds `-10` case through authored choices.

## 2026-08-06: Streamlined Main Menu

Scope:

- Removed the decorative "A DYNASTY OF CONSEQUENCES" and "EVERY DECREE OUTLIVES ITS AUTHOR" labels from the main menu.
- Kept the title and primary navigation unchanged.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
```

## 2026-08-06: Canonical Event Authoring Contract

Scope:

- Added root `EVENT.md` as the canonical event and choice contract, including runtime lifecycle, state ownership, fields, conditions, effects, weighting, visual language, a fill-in design record, a current C# template, validation boundaries, and a definition of done.
- Reduced `docs/content-authoring.md` to the current code-authored catalog workflow so it no longer competes with a second copy of the event rules.
- Linked the contract from the project map, documentation index, agent reading order, and contributor workflow, and completed the Roadmap authoring-workflow item.
- Documented queued-event weighting and appearance behavior, nonterminal save boundaries, on-draw failure semantics, effect-only catalog references, helper limitations, and save compatibility risks.
- Replaced acknowledgement-only input wording with generic proceed wording because conditions can leave one mandatory decree or succession outcome.
- Corrected seven HTML-style bold closing tags in the faction-capacity events to valid Godot BBCode.

Decisions:

- `EVENT.md` owns all event and choice authoring rules; workflow and architecture documents link to it instead of restating a partial contract.
- A single active choice always uses Up, but its authored text determines whether it is an acknowledgement, decree, succession, or terminal outcome.
- `OnDrawEffects` remain rare, non-transactional mutations and must preserve at least one choice; `GameOverEffect` belongs on a choice rather than on draw.
- The authoring checklist distinguishes what `ContentCatalog` enforces from references, branch reachability, BBCode, weights, and state invariants that still require review.

Validation completed:

```text
dotnet format --verify-no-changes --no-restore --include src/UI/EventCard.cs src/Content/DemoContent.cs
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Targeted formatting passed, and the build completed with zero warnings/errors. Interactive headless startup and seeded autoplay completed successfully; the trace exercised repaired BBCode descriptions, conditional multi-choice events, cooldowns, state effects, and a queued wedding follow-up. The first editor check completed loading but hit the previously observed Godot Mono leaked-reference shutdown segfault; an immediate retry exited cleanly.

Next recommended task: add assertion-based content validation for references, BBCode, conditional fallback coverage, and post-on-draw choice safety alongside deterministic selection/resolution tests.

## 2026-08-06: Faction Capacity Event Expansion

Scope:

- Added seven faction-centered prototype events across the Default, Peace, War, and Starvation decks.
- Added multi-choice conflicts for noble estates, a monastery scandal, a royal road, military musters, a border fort, a bloody battle, and famine labor.
- Added Power requirements for garrisoning the border fort, assaulting the river crossing, and requesting monastery relief without automatically consuming the required capacity.
- Added capacity losses only where the narrative loses concrete soldiers, estates, monasteries, or workers; funding, drills, relief, and noble privileges can increase relevant Power.
- Kept unconditional fallback choices on every new conditional event and used faction/deck BBCode identities in each description.

Decisions:

- Power represents what a faction can do; Loyalty represents who that capacity serves. Derived Influence remains the rule channel for capacity-weighted sentiment.
- A Power condition unlocks a choice but does not itself spend Power. Choice effects carry casualties or institutional losses only when the narrative warrants them.
- New events remain code-authored prototype content under the existing `DemoContent` boundary and add no state flags or decks.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 100 --seed 42
godot --headless --path . -- --autoplay 100 --seed 7
godot --headless --path . -- --autoplay 100 --seed 99
```

The build completed with zero warnings/errors. Editor import and interactive headless startup completed successfully. The seeded simulations reached both the requested limit and valid dynasty endings while exercising full, partial, and fallback-only choice sets across the new events.

Next recommended task: add deterministic coverage for every conditional choice combination and simulate longer runs to tune faction-capacity pressure.

## 2026-08-06: Reduced Kingdom State and Conditional Border Choices

Scope:

- Reduced kingdom resources to Food and Treasury, and numeric factions to Military, Nobility, Church, and Peasantry.
- Removed Stability, Prestige, and Merchants from runtime enums, seed content, HUD mappings, developer-gallery contracts, documentation, and source assets.
- Bounded faction Power to `0..100` and Loyalty to `-100..100`, including overflow-safe effects, save validation, and live consequence projections.
- Replaced the former border dispute with `border-invasion`: Attack requires Military Power `>= 30`, Hire mercenaries requires Treasury `>= 25`, and Accept their demands remains unconditional.
- Added relevant local BBCode identities to seed event descriptions, including Military plus a negative qualitative change glyph on Border Invasion.
- Bumped autosaves to version `2`; version `1` saves are intentionally invalid because they contain removed state entries.

Decisions:

- Resources retain their numeric state without a clamp while their resource-range policy remains a balance task; faction bounds are part of the current model.
- Availability remains the existing condition-filtering path. Hidden choices never receive panels, input directions, or HUD previews.
- The Border Invasion fallback is unconditional so every reachable configuration retains at least one valid choice.
- Merchant and trade narrative can remain, but its durable consequences now use Treasury or one of the four retained factions rather than a Merchant state vector.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

The build completed with zero warnings/errors. Editor import, interactive headless startup, and seeded autoplay completed successfully; the autoplay trace exercised the three-choice Border Invasion and confirmed only Food/Treasury plus four factions in runtime state snapshots. `dotnet format --verify-no-changes --no-restore` still reports pre-existing indentation failures in `src/Application/Main.cs`, which was outside this change.

Next recommended task: add deterministic automated coverage for conditional choice filtering, faction bounds, and save-version invalidation.

## 2026-08-05: Debug Developer Hub and Asset Gallery

Scope:

- Added a debug-only `DEV TOOLS` action to the main menu.
- Added a separate developer hub with an Asset Gallery choice and a reserved Event Editor slot.
- Kept developer navigation under `Main` screen ownership and outside run/save state.
- Added recursive SVG, PNG, JPEG, and WebP discovery with presented-versus-discovered coverage reporting.
- Presented all forty current SVGs through production controls or exact BBCode dimensions.
- Added native resource-atlas strips, five clipped ResourceIndicator tiers, faction and Loyalty indicators, shared deck badges, standalone resource prose icons, qualitative changes, and every input glyph.
- Added dark/parchment grounds, a grid overlay, category jumping, visible Back actions, and Escape/controller cancel navigation.
- Extracted the production deck badge into `DeckIconBadge` so gameplay and tooling cannot drift.

Decisions:

- The main menu entry is visible only when `OS.IsDebugBuild()` is true.
- The developer hub is a screen router, not a growing panel inside `MainMenu`.
- Known image categories require semantic presenters; newly discovered files remain visible as unclassified until their production contract is defined.
- Developer tools do not create, mutate, persist, or delete gameplay state.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore --include src/UI/MainMenu.cs src/UI/GameScreen.cs src/UI/DeckIconBadge.cs src/Dev/DevUi.cs src/Dev/DevMenu.cs src/Dev/DevPreviewPanel.cs src/Dev/AssetGallery.cs
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Direct headless startup checks passed for both developer scenes. Desktop captures confirmed the centered tool chooser and the gallery's fixed controls, complete `40 / 40` coverage, native resource strips, production indicators, and inspection grid. A routed navigation smoke exercised Main Menu to Developer Tools to Asset Gallery and back without touching the autosave; temporary smoke files were removed.

Editor shutdown was intermittently unstable after successful loads: one run hit the known hot-reload timer teardown error, and a later run reported leaked editor-plugin references before a native shutdown segfault. Immediate reruns completed cleanly in both cases.

## 2026-08-05: Directed Resource Progression Redesign

Scope:

- Replaced the previous generalized resource-art pass with explicitly selected progressions for each kingdom value.
- Changed Food from multiplying apples to dry wheat, sparse stalks, a tied sheaf, a full sheaf, and an abundant sheaf with a small apple accent.
- Changed Treasury's depleted state to a split broken coin, retained coin growth through the middle tiers, and preserved the established final coin bag.
- Changed Stability's depleted state to a split broken castle while retaining the successful repaired, strong, and fortified later castles.
- Changed Prestige to five distinct silhouettes: broken, riveted iron, simple gold, jeweled open, and closed royal crowns.
- Changed standalone resource identities to the neutral middle tier rather than the maximum state.
- Rejected the first generated render after inspection because Food resembled a candelabra, Treasury used a modern-looking letter mark, Stability used a decorative red crack, and the upper Prestige tiers were too similar.
- Rebuilt wheat heads from visible kernels, replaced coin marks with a small crown stamp, braced the damaged keep with timber, and gave the final royal crown a purple cap, gold arches, orb, and cross.

Decisions:

- The broken coin, castle, and crown share a broken-heart visual grammar: two substantial halves, a bold zigzag inner edge, a visible center gap, and slight outward rotation.
- Food remains organic rather than split; depletion is communicated by dry bent stalks and sparse growth.
- Resource tiers preserve the same core identity without requiring every level to reuse identical geometry.
- The final Treasury bag and later Stability castles were retained because their silhouettes already worked.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore --include src/UI/InputMethodTracker.cs src/UI/InputGlyphs.cs src/UI/MainMenu.cs src/UI/EventCard.cs src/UI/GameScreen.cs
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

ImageMagick rendered native and `76x76` contact sheets for all twenty frames plus `32x32` standalone middle-tier icons. A temporary real `ResourceIndicator` gallery was then captured with the actual dark HUD background, accent rings, atlas cropping, and imported Godot textures. That review caught stale imports, repeated after reimport, and confirmed the final wheat, crown-stamped coins, broken/braced castles, and five crown silhouettes remain readable. Temporary review files were removed.

## 2026-08-05: Cohesive Resource Illustration Family

Scope:

- Reviewed all resource identities and progression frames beside the faction portraits at matching rendered sizes.
- Rebuilt each five-frame progression around one persistent object instead of changing construction between levels.
- Enlarged the depleted Food states, carried one apple profile through abundance, and simplified basket detail.
- Carried one marked coin through Treasury, reduced mechanical stack repetition, and matched the final bag to the standalone identity.
- Preserved one central Stability gatehouse from cracked ruin through fortified castle and unified every stage under the same blue-gray palette.
- Replaced Prestige's disconnected depleted marks with substantial broken crown pieces and contained the later crown ornament inside the frame.
- Made every standalone resource identity geometrically match its representative atlas art.

Decisions:

- Resource art now follows the faction portraits' hierarchy: one connected silhouette, a `5`-unit rounded dark contour, one material midtone/light pair, and restrained accessory detail.
- Progression comes from repair, count, scale, or ornament while preserving a recognizable apple, coin, gatehouse, or crown anchor.
- Frame count, atlas dimensions, resource thresholds, ring presentation, and gameplay remain unchanged.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore --include src/UI/InputMethodTracker.cs src/UI/InputGlyphs.cs src/UI/MainMenu.cs src/UI/EventCard.cs src/UI/GameScreen.cs
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Native-size and `76x76` ImageMagick contact sheets rendered all twenty frames and four standalone icons without SVG errors. The final comparison confirmed coherent silhouettes, persistent progression anchors, clear depleted states, and matching standalone/final-frame geometry.

## 2026-08-05: PC Arrow Keys and Refined Realm Art

Scope:

- Split keyboard and gamepad directional hints so each input category has an appropriate silhouette.
- Added an inverted-T keyboard keycap glyph with Up above Left, Down, and Right.
- Retained the existing generic directional pad for gamepad navigation.
- Redrew all four standalone resource identities and all twenty resource progression frames with stronger faction-style outlines, layered flat colors, highlights, and material details.

Decisions:

- Resource frame count, thresholds, atlas dimensions, indicator geometry, and gameplay state remain unchanged.
- Resource details reinforce the existing apple, coin, fortress, and crown identities without relying on detail that disappears at HUD scale.
- Keyboard and gamepad directions no longer share one ambiguous glyph.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore --include src/UI/InputGlyphs.cs src/UI/MainMenu.cs src/UI/EventCard.cs
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

ImageMagick rendered the new keyboard glyph, four standalone identities, and complete four-row resource atlas without SVG errors. The contact sheets confirmed distinct five-step progressions and readable silhouettes at native size.

## 2026-08-05: Auto-Switching Input Hints

Scope:

- Added presentation-only detection for the last meaningful pointer, touch, keyboard, or gamepad input.
- Defaulted desktop to Gamepad when a controller is already connected and Keyboard otherwise; mobile remains Touch-first.
- Added controller hot-plug selection and active-device-aware disconnect fallback.
- Changed menu and neutral event-card hints from simultaneous control lists to one active input category.
- Switched tap-to-continue result hints with the active input category.
- Added an Escape key SVG for the keyboard menu legend.

Decisions:

- Passive cursor motion does not replace keyboard or gamepad hints; pointer mode requires a click or held-button drag.
- Touch mode suppresses its emulated mouse event for `400` milliseconds so one tap cannot immediately switch the hint back to Pointer.
- Armed card hints follow the gesture in progress, while neutral and result hints follow the shared last-input category.
- Input category is presentation-only static process state and is neither gameplay state nor persisted data.
- A newly connected controller becomes active; disconnecting an unrelated controller does not change hints, and an active disconnect keeps Gamepad when another controller remains.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore --include src/UI/InputMethodTracker.cs src/UI/InputGlyphs.cs src/UI/MainMenu.cs src/UI/EventCard.cs src/UI/GameScreen.cs
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary real-scene smoke switched Keyboard to Gamepad to Pointer to Touch, asserted exclusive menu/card glyph paths after each input, verified controller preview/cancel behavior, and confirmed emulated mouse suppression after touch. The first pre-import run identified the new Escape SVG as unavailable; Godot imported it, and the complete smoke then passed without loader errors. Temporary smoke files were removed.

A second temporary smoke exercised controller connection, latest-device tracking, unrelated disconnect, and active-device fallback. It passed and its temporary files were removed.

Next recommended task: verify noisy-axis thresholds and touch-to-mouse ordering on representative physical controllers and mobile devices.

## 2026-08-05: Cross-Platform Input Glyphs

Scope:

- Added eight reusable SVG glyphs for pointer drag, touch drag, left stick, directional controls, number keys, Enter, and south/east gamepad face-button positions.
- Converted both event-card prompt rows to BBCode-enabled rich text and paired controls with concise labels.
- Added a text-plus-glyph navigation legend to the main menu.
- Kept menu action names and prompt meanings readable without relying on icons alone.

Decisions:

- Face-button glyphs communicate physical position instead of Xbox, PlayStation, or Nintendo lettering.
- Positive green identifies release/select and negative rust identifies cancel/back, matching the existing consequence palette.
- `InputGlyphs` owns reusable BBCode paths; input state and gameplay rules remain unchanged.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore --include src/UI/InputGlyphs.cs src/UI/MainMenu.cs src/UI/EventCard.cs src/UI/GameScreen.cs
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Godot imported all eight SVGs without warnings. Desktop captures confirmed the menu legend, focus outline, neutral card hints, and armed controller release/cancel hints render without clipping. Temporary visual-smoke files were removed after passing.

Next recommended task: add optional platform-specific face-button artwork only if controller detection can do so reliably without removing the generic physical-position fallback.

## 2026-08-05: Desktop and Gamepad Accessibility

Scope:

- Changed the default desktop window from a portrait preview to `1280x720` while retaining the `675x1200` logical portrait reference and expanded canvas stretch.
- Added visible initial focus, arrow/D-pad navigation, layer-specific focus transfer, and modal focus isolation to the main menu.
- Added analog left-stick card dragging through the existing threshold/alignment preview path.
- Added south-button release/commit, east-button drag cancellation, and south-button tap-result advancement.
- Focused the new-dynasty action when a run ends or stalls.

Decisions:

- The controller stick represents continuous pointer-like card displacement; it does not select or store a choice direction.
- `A`/Cross releases only an active controller drag, while `B`/Circle cancels that drag before falling back to normal menu navigation when neutral.
- The desktop aspect changes only the initial window override. Mobile retains the portrait logical reference and handheld orientation.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore --include src/UI/MainMenu.cs src/UI/EventCard.cs src/UI/GameScreen.cs
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary real-scene smoke verified initial menu focus, arrow navigation, Options and confirmation focus transfer, analog choice preview, controller cancellation, and south-button release/commit. The temporary files were removed after passing.

Next recommended task: test focus labels and stick deadzone behavior with Xbox, PlayStation, and Nintendo-layout controllers on Windows and Linux.

## 2026-08-05: Current-Face Loyalty Previews

Scope:

- Removed projected Loyalty faces from armed-choice previews.
- Kept the actual-state Loyalty face visible during previews.
- Retained the existing lower-right one- or two-arrow direction and magnitude marker.
- Colored gain arrows with the existing positive green and loss arrows with the existing negative rust.

Decisions:

- A Loyalty preview communicates direction and broad magnitude without suggesting a projected qualitative face.
- The current-state face remains stable; zero Loyalty deltas simply add no arrows.
- Preview arrows reuse `#68ad78` and `#d06a4f` from the authored change-glyph palette.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore --include src/UI/FactionIndicator.cs
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

The first editor shutdown hit Godot Mono's intermittent hot-reload timer teardown error; an immediate rerun completed cleanly.

Next recommended task: inspect simultaneous Strength and Loyalty previews at the narrow portrait reference.

## 2026-08-05: Tighter Faction Auras

Scope:

- Reduced faction Strength-ring radius from `49` to `45` pixels.
- Pulled the Loyalty expression badge inward to follow the smaller aura.
- Kept faction portraits fixed at `50x50` and retained existing control dimensions.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Next recommended task: inspect simultaneous Strength and Loyalty previews at the narrow portrait reference.

## 2026-08-05: Continuous Faction Row Expansion

Scope:

- Removed the narrow/wide breakpoint that switched faction controls between `ShrinkCenter` and `ExpandFill`.
- Kept factions in the same equal expansion model as resources at every width.

Decisions:

- Faction width now changes continuously with the row. The existing `116`-pixel minimum and responsive separation remain the only narrow-width constraints.
- Portrait, ring, Loyalty badge, and name geometry remain unchanged.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Next recommended task: retain this continuous sizing model when platform safe-area insets replace the fixed prototype margins.

## 2026-08-05: Narrow 9:16 Portrait Layout

Scope:

- Changed the logical portrait reference from `900x1200` to `675x1200` and the desktop preview to `540x960`.
- Added responsive event-card width, decree-panel width, and safe-margin bleed between narrow and wide layouts.
- Grouped full-size faction indicators at narrow widths and reduced resource minimum widths while retaining their art and ring geometry.
- Removed the event-description minimum that previously prevented the card from narrowing.

Decisions:

- The narrow card is `364x460`; decree panels are `175x78` and may extend `22` pixels into the horizontal SafeArea margin.
- Left/Right decree panels remain beneath the card in canvas order but overlap it by only about `20` pixels at the narrow reference.
- Faction and resource art does not scale down. Their control widths and row separation absorb the constrained width instead.
- Wider event areas interpolate back to the established `460`-pixel card and `205`-pixel panels rather than switching abruptly.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary `675x1200` SubViewport smoke verified the exact narrow card and panel sizes, centered card anchor, SafeArea bleed, faction/resource bounds, all one-through-nine radial layouts, panel non-overlap, and a maximum `20`-pixel card overlap. The same smoke resized to `900x1200` and confirmed restoration of the wide geometry, then instantiated the main menu at `675x1200` and checked its menu, Options, and confirmation widths. Temporary smoke files were removed after passing.

Next recommended task: test platform-provided safe-area insets on representative Android devices before replacing the fixed prototype margins.

## 2026-08-05: Validated Multi-Choice Radial Input

Scope:

- Added card-aware panel placement for every supported layout from one through nine active choices.
- Kept arrows for one through four choices and made three-choice arrows animate toward the selected diagonal panel.
- Added numbered two-step selection for five through nine choices using the number row and numpad.
- Added preview switching with another number, Backspace cancellation, and startup rejection above nine authored choices.

Decisions:

- Number labels are assigned clockwise from Up after conditions produce the active choice list; they are presentation only and are never authored or saved.
- Numbered input retains the same first-press preview and second-press commit safety as arrow input.
- Nine is the player-facing authored maximum because larger radial sets no longer have an unambiguous compact keyboard or panel contract.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary routed-input smoke checked panel bounds, panel non-overlap, card clearance, and exact radial pointer resolution for every count from one through nine. It also exercised every arrow mapping for counts one through four, exact diagonal three-choice movement, opposite-arrow cancellation, repeated-arrow commit, number-row preview, switching to another number, Backspace cancellation, numpad preview/commit, and rejection of a ten-choice event. The smoke passed and its temporary files were removed.

Next recommended task: add equivalent controller selection without storing authored directions or choice numbers.

## 2026-08-05: Cleared the Up Choice Hint

Scope:

- Centered the event card vertically within its radial choice-hint layer.
- Removed the previous `90`-pixel upward card offset that covered the Up decree panel.

Decisions:

- Kept choice-panel sizes and Left/Right radius unchanged; the card now shares their layout center instead of special-casing the Up panel outside its bounds.

Validation completed:

```text
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Next recommended task: verify Up, Left, Right, and Down hint clearance at the narrowest supported phone aspect ratio.

## 2026-08-05: Distinct Same-Face Loyalty Previews

Scope:

- Added a directional marker to every nonzero Loyalty consequence preview.
- Used one up/down marker for smaller changes and two for changes of at least `10`.
- Kept the existing five persistent and consequence expressions unchanged.

Decisions:

- The marker remains visible when the consequence face matches the current Loyalty face, preventing a worsening Hostile/Opposed state or improving Supportive/Devoted state from appearing unchanged.
- Direction and broad magnitude are presentation derived from the existing effect delta; no projected value or additional kingdom state is stored.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

Next recommended task: inspect the inset markers across all five faction accents at the narrowest supported phone width.

## 2026-08-05: Two-Step Desktop Choices and Escape

Scope:

- Added two-step desktop arrow-key swipes using the same alignment rules as a virtual cardinal drag.
- Added a short outward card animation that holds the preview, with direct held-state changes under reduced motion.
- Added Enter/Space advancement for outcomes only when tap-to-continue mode is enabled.
- Added context-sensitive Escape: gameplay returns to the main menu, confirmation closes before Options, Options closes before the lobby, and top-level lobby Escape exits the application.
- Added desktop-specific card prompts without changing touch/mobile wording.
- Revised the initial instant-arrow behavior so players can inspect projected changes before confirming.

Decisions:

- The first arrow holds the card and consequence preview at the matching cardinal direction; the same arrow resolves it, while the opposite arrow returns it to neutral without mutation.
- Keyboard choices are calculated from runtime directions and are never stored in authored content or kingdom state; pointer dragging remains available for non-cardinal radial choices.
- Enter and Space share the click/tap result-advance path only in tap mode. Timed results ignore them and continue waiting normally.
- Escape is reserved for screen navigation. Gameplay marks it handled before replacing the screen so one press cannot both return to the lobby and exit.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary routed-input smoke exercised real Godot key dispatch for the earlier keyboard flow. The revised two-step flow is covered by the standard build, formatting, editor, startup, and seeded-autoplay checks below; it should receive a focused routed-input smoke before controller navigation is added. Earlier menu checks covered gameplay, confirmation, Options, and top-level Escape behavior. `675x900` captures confirmed the selected-state and `TAP / ENTER / SPACE TO CONTINUE` result prompt. Temporary smoke files were removed after passing.

Next recommended task: bind the same runtime navigation operations to a controller without changing authored choice directions.

## 2026-08-05: Settings Maintenance and Tutorial Preference

Scope:

- Added a persisted `Enable tutorial` setting under Court Settings, enabled by default and intentionally unused by gameplay until tutorial work begins.
- Added `RESET SETTINGS TO DEFAULTS` to Options and centralized all five defaults in `GameSettings`.
- Added a conditionally visible `ABANDON RUN` action with a styled blocking confirmation overlay.
- Added standalone `--reset-settings` and `--abandon-run` CLI modes.
- Removed the temporary Family-faction save compatibility branch; pre-alpha saves with that obsolete entry are intentionally invalid.

Decisions:

- Reset applies fullscreen off, faction names on, reduced motion off, timed outcomes on, and tutorial enablement on, then writes one complete settings file.
- Options synchronizes every toggle without emitting redundant change signals after reset.
- `MainMenu` owns confirmation presentation and emits intent; `Main` remains the owner of autosave deletion and menu reconstruction.
- Abandon Run is shown only when a fully valid Continue save exists. CLI abandonment is non-interactive and idempotent.
- Help, autoplay, settings reset, and run abandonment are exclusive CLI modes. Success exits `0`, operational failure exits `2`, and invalid combinations exit `64`.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --help
godot --headless --path . -- --reset-settings
godot --headless --path . -- --abandon-run
```

CLI maintenance checks used isolated Godot user-data directories and confirmed the exact default config, deletion of both primary and temporary autosaves, idempotent missing-file behavior, and rejection of combined command modes. A temporary GUI smoke verified default-on tutorial loading, persistence, all reset values, toggle synchronization, conditional Abandon visibility, and confirmed intent emission. `675x900` captures confirmed that the expanded Options panel and custom confirmation overlay fit and preserve the existing court palette. Temporary smoke files were removed after passing.

Next recommended task: implement the tutorial flow behind `GameSettings.EnableTutorial` without adding tutorial progress to kingdom state.

## 2026-08-05: Retired the Family Faction

Scope:

- Removed Family from `FactionId`, default/restored kingdom state, HUD construction, logs, new saves, and the faction portrait asset set.
- Reviewed every authored event and confirmed Family was a write-only Loyalty meter with no conditions, weights, Power changes, Influence checks, or downstream rules.
- Changed accepting House Valmere's marriage from `Family.Loyalty +8` to `Nobility.Loyalty +8`.
- Changed presenting the heir at court from `Family.Loyalty +10` to `Nobility.Loyalty +10` because the nobles explicitly swear before the cradle.
- Removed `Family.Loyalty +5` from keeping the child from court; the Heir deck records the successor and Stability loss records the resulting rumors.

Decisions:

- Military, Nobility, Church, Peasantry, and Merchants remain the five numeric constituencies.
- `single`, `married`, and `heir` remain the sole broad household/succession state; no replacement family meter or relationship boolean was added.
- Pre-alpha autosaves containing the removed `Family` entry are intentionally invalid; no compatibility or migration branch is retained.
- Family and dynasty narrative remains valid when backed by decks, resources, queued events, or consequences for actual political factions.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary focused smoke inspected the marriage and childbirth effect arrays, asserted five enum/HUD factions, verified that new saves contain five factions, and rejected a save containing an extra faction. A `675x900` integrated capture confirmed that the five remaining indicators are evenly distributed and leave the rest of the HUD unchanged. The temporary scene and script were removed after passing.

Next recommended task: revisit the `+8` and `+10` Nobility Loyalty gains during the first balance pass, once more marriage and succession content exists.

## 2026-08-05: Faction Accent Rings and Persistent Loyalty Faces

Scope:

- Changed each faction Strength ring from Loyalty hue to the same faction accent used by its name.
- Added an always-visible expression badge at the ring's upper-right edge for Hostile, Opposed, Uncertain, Supportive, and Devoted Loyalty.
- Activated the neutral expression for the Uncertain state.
- Kept Loyalty consequence previews in the same badge slot: a nonzero effect temporarily shows its weak/strong directional expression, then restores the current-state face.

Decisions:

- Ring segment count remains the sole Strength channel, while faction accent keeps identity stable and the expression badge owns Loyalty state.
- The five existing Loyalty textures are loaded once by `GameScreen` in state order and shared by every `FactionIndicator`.
- The expression and ring remain lossy presentation derived from the existing `Vector2I`; no gameplay value, clamp, or duplicate state was added.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary six-faction gallery rendered at the project's `675x900` window size. It confirmed distinct ring/label accent pairs and readable angry, sad, neutral, happy, and delighted badges in the requested upper-right position without changing portrait or row geometry. The temporary scene and script were removed after passing.

Next recommended task: add a color-independent treatment for Strength preview overlays if contrast testing finds weak dark estimates hard to distinguish on any faction accent.

## 2026-08-05: Optional Faction Names

Scope:

- Added small uppercase faction names beneath all six portrait rings.
- Shifted named rings upward within a `136`-pixel faction row without shrinking the existing portrait, ring, or consequence-preview geometry.
- Added a persisted `Show faction names` option under Court Settings, enabled by default.
- Restored the original compact `116`-pixel row and centered ring position when names are disabled.

Decisions:

- Labels use each faction's accent color blended toward the HUD parchment tone for identity and readability.
- `GameSettings.ShowFactionNames` persists as `display/show_faction_names` in `user://settings.cfg`; a missing key defaults to visible.
- Name visibility is presentation-only and does not add faction state or alter qualitative Power/Loyalty mappings.
- A game screen reads the option when constructed, matching the current menu flow where entering Options removes the active game screen.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary `675x900` capture confirmed that Military, Nobility, Church, Peasantry, Merchants, and Family all fit beneath full-size rings while the event card and resource tray remained clear. The same capture verified that four settings toggles fit in the Options panel. A focused assertion confirmed that hidden-name mode restores compact geometry and hides the label. The temporary scene and generated UID were removed after passing.

Next recommended task: test the six labels at the narrowest supported phone width before finalizing responsive HUD breakpoints.

## 2026-08-05: Exit Action and Endpoint Continuations

Scope:

- Added a muted `EXIT GAME` action beneath Options on the main menu.
- Routed the button through `MainMenu.ExitRequested` to `Main`, which quits the scene tree without changing the current autosave.
- Added short continuation strokes in the open ring gap when a projected Power/resource change continues below the zero-segment level or above the four-segment level.

Decisions:

- Below-minimum losses retain the dark first-segment overlay and add a dark continuation stroke with a neutral outline before the ring start so the estimate remains visible against the dark HUD.
- Above-maximum gains retain the light final-segment overlay and add a light continuation stroke after the ring end.
- Endpoint strokes use position, brightness, and outline rather than red/green; ring hue remains reserved for Loyalty.
- The marks are projected presentation only and do not clamp, duplicate, or mutate the unbounded backend values.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A `675x900` main-menu capture confirmed that Exit Game fits with Continue visible. A temporary focused smoke verified that the button emits `ExitRequested` and rendered below-minimum and above-maximum markers across all five Loyalty hues and all four resource accents. Every continuation remained visible; the temporary scene and generated UID were removed after passing.

Next recommended task: add keyboard/controller focus order when menu navigation support is implemented.

## 2026-08-05: Raised Event Card Footer Prompt

Scope:

- Raised the small drag/swipe instruction away from the event-card border by increasing the card's bottom content inset from `24` to `40`.
- Grouped the main prompt and small instruction in a dedicated footer container with `4` pixels of internal separation instead of the card stack's general `14`-pixel gap.

Decisions:

- The compact spacing applies consistently to drag, one-choice acknowledgement, result-timer, and tap-to-continue footer text.
- Card dimensions, interaction thresholds, description space ownership, and prompt wording remain unchanged.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary one-choice scene presented the market-town acknowledgement card at `675x900`. The final capture kept the main acknowledgement line effectively in place while moving `SWIPE UP` higher and visibly closer. The temporary scene and generated UID were removed after passing.

Next recommended task: verify the same compact footer spacing on timed and tap-to-continue result cards during the next representative capture pass.

## 2026-08-05: Zero-Level Four-Segment Rings

Scope:

- Reduced faction Strength and resource rings from five physical segments to four while retaining five qualitative value bands.
- Mapped the five bands directly to zero through four emphasized segments, allowing depleted resources and frail factions to show no emphasized progress.
- Replaced green/red Power and resource preview overlays with thicker neutral-light gain and neutral-dark loss overlays so hue remains reserved for Loyalty.
- Added explicit endpoint previews for gains at maximum and losses at zero.

Decisions:

- The ring radius, `270`-degree arc, dim structural segments, icon geometry, thresholds, resource frames, and tooltips remain unchanged; only segment count and emphasis mapping changed.
- A normal gain targets the next dim segment and a normal loss targets the final emphasized segment.
- A gain at level four lightens the final segment, while a loss at level zero darkens the first dim segment. These clamped overlays communicate continued direction without inventing another visible state.
- Absolute deltas below `10` retain weaker opacity and deltas of `10` or more retain stronger opacity.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary focused smoke asserted all five Strength/resource mappings, four physical segment counts, normal gain/loss targets, zero-loss clamping, and maximum-gain clamping. A `675x900` capture confirmed clear zero-through-four progression and readable neutral light/dark overlays for factions and resources. The temporary scene and generated UID were removed after passing.

Next recommended task: inspect weak dark overlays across every Loyalty color under representative phone brightness and color-vision simulations.

## 2026-08-05: Segmented Strength and Resource Rings

Scope:

- Fixed faction portraits at one consistent size and moved Strength to one through five emphasized ring segments.
- Kept faction Loyalty independent by coloring every ring segment crimson, orange, aged gold, olive, or green; unfilled Strength segments use a dim version of the same color.
- Added matching five-segment rings to resources while retaining their five-frame progression art.
- Moved projected faction Power and resource changes to directional ring overlays.
- Added sad, angry, happy, and delighted Loyalty expression glyphs plus a reserved neutral face; an unchanged live projection still shows no face.

Decisions:

- Strength uses the existing qualitative tooltip thresholds at `20`, `40`, `60`, and `80`; resources reuse their existing frame index for ring emphasis.
- Positive estimates tint the next segment green, negative estimates tint the current emphasized segment red, and gains at the fifth level tint the current fifth segment.
- Absolute deltas of at least `10` use stronger overlay opacity and stronger facial expressions.
- The five arrow glyphs and neutral Loyalty face remain available for authored consequence prose or future interfaces but are not used by unchanged live HUD previews.
- Backend Power, Loyalty, and resource values remain unchanged and unbounded; the rings are lossy presentation only.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary focused gallery asserted every Strength/resource level, positive and negative overlay targets, fifth-segment clamping, and weak/strong opacity thresholds. A `675x900` gallery capture confirmed fixed portrait geometry, all five Loyalty colors, four live-preview expressions, and matching resource image/ring levels. A second temporary smoke armed a real decree in the integrated game layout and confirmed that both HUD rows remained clear at `675x900`. Both smoke scenes and their generated UIDs were removed after passing. The reserved neutral expression subsequently imported without warnings and remains unwired from zero-change previews.

Next recommended task: inspect the new Loyalty colors and expression silhouettes under color-vision simulation before adding the planned color-independent accessibility option.

## 2026-08-05: Directional Loyalty Block Previews

Scope:

- Removed the second arrow previously drawn beside the loyalty ring.
- Replaced exact projected block transitions with one translucent directional block tint.
- Used green on the next block for positive effects and red on the current filled block for negative effects.
- Clamped positive estimates to the current fifth block at maximum loyalty.

Decisions:

- Loyalty direction and magnitude remain on the loyalty ring, while the portrait arrow remains exclusive to Power.
- Absolute deltas below `10` use weaker tint opacity; deltas of `10` or more use stronger opacity, matching the existing single/double-arrow threshold.
- Only one block is tinted regardless of how many backend bands the exact projected value would cross.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary focused smoke verified positive/negative target blocks at every loyalty level, maximum-level positive clamping, weak/strong opacity selection, and preview clearing. The temporary scene was removed after passing.

Next recommended task: inspect the tint opacity on representative phone captures alongside simultaneous Power changes.

## 2026-08-05: Outcome Progress and Tap Advance

Scope:

- Replaced the detached result delay with a frame-driven `1.65`-second fill followed by one rendered frame at complete progress.
- Added a circular aged-gold progress line to timed `DECREE IS CARRIED OUT` cards.
- Added a persisted `Tap to continue outcomes` option that pauses the result until the next deliberate card tap.
- Kept timed automatic advancement as the default for new and existing settings files without the new key.

Decisions:

- `GameScreen` owns elapsed result time and the transition to the next event; `EventCard` only presents normalized progress and emits a tap request.
- Tap mode hides the timer rather than displaying progress that cannot complete.
- Outcome timing and tap state remain presentation-only and are never added to save-game state.

Validation completed:

```text
dotnet build
dotnet format --verify-no-changes --no-restore
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
```

A temporary interaction smoke resolved real decrees in both modes. Timed progress moved through a partial value and automatically drew the next event; tap mode remained on the result beyond the normal delay, then advanced on input. The same smoke verified config persistence and Options initialization before restoring the original settings file.

Next recommended task: visually tune the timer ring size and outcome duration against representative phone captures.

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
