# Content Authoring

## Current Workflow

Prototype content is currently assembled in `src/Content/DemoContent.cs`. This keeps references explicit while the data model changes. Do not expand this into a large production event library; Roadmap Phase 2 moves stable content to Godot `.tres` resources and adds validation.

## Stable IDs

Use lowercase kebab-case IDs such as `lean-harvest`, `peace`, and `royal-ball`. IDs are case-sensitive save-data keys, so renaming one requires a save migration.

Every deck and event needs a unique, non-empty ID, including follow-up-only events. `ContentCatalog` rejects duplicate IDs, and Continue rejects saves whose IDs no longer resolve.

## Deck Shape

Every authored deck provides `Id`, `DisplayName`, `Icon`, events, base weight, and optional suppression IDs. `Icon` must be a readable `128x128` SVG because the active-deck HUD intentionally has no permanent text labels. `DisplayName` remains required for tooltips and accessibility.

## Event Shape

An event contains:

| Field | Meaning |
| --- | --- |
| `Id` | Stable programmatic identity |
| `Title` | Short card heading |
| `Description` | BBCode-formatted situation presented before a decree |
| `Image` | Optional event art |
| `BaseWeight` | Starting relative event weight |
| `Conditions` | All must pass before the event can be selected |
| `WeightModifiers` | Additive adjustments evaluated at draw time |
| `OnDrawEffects` | Rare effects caused by the event appearing |
| `Choices` | Ordered dynamic choice list |
| `Cooldown` | Number of complete turns before normal reselection |
| `MaximumAppearances` | `-1` for unlimited, otherwise a run-wide cap |

Keep most consequences on choices. Use on-draw effects only when seeing the event must itself mutate the kingdom.

Event descriptions render through a `RichTextLabel`. Plain text remains valid, while authored descriptions may use Godot BBCode such as `[b]important[/b]`, `[i]emphasis[/i]`, and `[img=32x32]res://assets/icons/resources/food.svg[/img]`. The card adds the outer `[center]` alignment automatically, so content should not add its own alignment wrapper.

Use repository resources only, keep identity icons close to `32x32` and change glyphs close to `24x24`, and prefer the standalone icons under `assets/icons/` over cropping a state atlas. Use an icon when it identifies the immediate event state, such as the Military and negative-change glyphs on `border-invasion`; do not add decorative icon runs. Unsupported or unclosed BBCode makes narrative text harder to validate and should be treated as a content error.

Icon-only consequence text pairs an identity icon with one qualitative change glyph. For example, Treasury improving is `[img=32x32]res://assets/icons/resources/treasury.svg[/img][img=24x24]res://assets/icons/changes/positive.svg[/img]`. Use `really-negative`, `negative`, `neutral`, `positive`, or `really-positive`; do not print the exact backend delta in player-facing prose.

## Choice Shape

`PreviewText` states the decree and replaces the event body only while the drag is armed beyond the commit threshold. `ResultText` replaces the body of the same card after release and remains there during the feedback delay. Both fields are presented as plain text; the event title does not change. Conditions decide whether the choice exists in the current state: unavailable choices are hidden rather than disabled. Effects run in array order. `NextEvent` queues one immediate narrative continuation after effects.

Author between one and nine choices and keep each `PreviewText` concise enough for a fixed radial panel. `ContentCatalog` rejects an event with more than nine authored choices, including follow-up-only events. Conditions may reduce the active count at runtime but cannot be used to bypass the authored maximum.

Use conditions for additional or removed choices, not duplicate event types. `border-invasion` demonstrates the intended pattern: Attack requires Military Power of at least `30`, Hire mercenaries requires Treasury of at least `25`, and Accept their demands remains unconditional. This produces three, two, or one visible choices without storing a direction or a separate invasion-state flag.

Numeric resource and faction effects automatically produce qualitative HUD previews while a choice is armed. Authors should not duplicate these consequences in exact player-facing numbers. Resource and faction Power gains place a neutral-light overlay on the next ring segment, while losses place a neutral-dark overlay on the current emphasized segment. Endpoint previews reuse the final segment at maximum or first dim segment at zero and add a short continuation stroke in the ring's open gap. Absolute changes of `10` or more use stronger opacity. Faction rings retain their identity accent, while a nonzero Loyalty estimate keeps the persistent state face and adds one directional arrow for a weak change or two for a change of at least `10`. Up arrows use the established positive green and down arrows use the established negative rust. No projected Loyalty face is shown, and a zero delta adds no arrows.

Never author a direction or keyboard number. Direction assignment and, above four active choices, clockwise numbering change with the currently valid choice list.

An informational event still needs one choice such as `Continue`. Any event that can reach zero valid choices must be fixed or guarded by event-level conditions.

## Events That Happen

Do not add a separate static-event class. An event that happens without a decree is a normal `SingleEvent` with exactly one unconditional choice. Put the already-occurred mutation in `OnDrawEffects`, give the choice acknowledgement text, and leave its `Effects` empty unless acknowledging truly causes another consequence.

Runtime direction layout assigns one valid choice to Up, and directional alignment requires an actual upward swipe. `market-town-founded` is the current example: Treasury changes when the card appears, then the player swipes up to enter the town in the ledger.

## Conditions

Available condition resources are:

| Type | Checks |
| --- | --- |
| `ResourceCondition` | A kingdom resource against an integer |
| `FactionCondition` | Faction Power, Loyalty, or derived Influence against an integer |
| `DeckCondition` | Whether a stable deck ID is active or inactive |

Conditions within one collection use logical AND. If OR behavior is needed, prefer separate events or choices unless a genuine reusable composite condition is designed.

Faction Influence is calculated as `Power × Loyalty` in 64-bit arithmetic. Use it when support or hostility should matter in proportion to the faction's size. Do not add Influence to `FactionState`, save it, or target it with `FactionEffect`; it is always derived from the two vector components.

Power is constrained to `0..100` and Loyalty to `-100..100`. Authors should account for those endpoints when writing effects and conditions; runtime previews use the same bounded projected values as resolution.

Power is capacity, not a generic action cost. A `FactionCondition` can require enough Power without lowering it, such as Border Fort's Military Power requirement. Lower Power only when the narrative removes real capacity: battle casualties reduce Military Power, confiscation reduces Nobility Power, a closed monastery reduces Church Power, and famine or forced labor reduces Peasantry Power. Funding, privileges, recruitment, and institutional growth may increase Power. Loyalty instead determines whether that capacity supports or threatens the ruler; use Influence when a rule should weigh hostility or support by capacity.

## Effects

Available effect resources are:

| Type | Mutation |
| --- | --- |
| `ResourceEffect` | Add or set a kingdom resource |
| `FactionEffect` | Add or set faction Power or Loyalty |
| `DeckEffect` | Add, remove, or replace an active deck |
| `QueueEventEffect` | Queue a specific follow-up independently of `NextEvent` |
| `SuccessionEffect` | Remove the heir, clean configured decks, choose relationship state, and queue an introduction |
| `GameOverEffect` | End the current dynasty with a reason |

Use the `single`, `married`, and `heir` decks for broad household and succession state. Do not create a Family faction, family-approval meter, or duplicate relationship boolean. Marriage, childbirth, and household choices may affect resources or actual constituencies such as Nobility when the narrative supports that consequence.

Use `DeckEffect.Replace` for mutually exclusive base states. The replacement ID goes in `ReplacedOrRemovedDeckId`; `Deck` is the replacement resource.

## Weighting

Deck weighting and event weighting are intentionally separate. `DeckResource.BaseWeight` determines which eligible active deck is selected. An event's effective weight is its base plus all matching modifiers, clamped to zero.

Available event modifiers inspect resources, faction Power/Loyalty/Influence, deck presence, or add bounded random variation. Conditional modifiers are flat adjustments. Model a steep trigger with multiple thresholds until a curve-based modifier is deliberately added.

## Review Checklist

- The event and referenced decks have stable unique IDs.
- Event conditions can be reached from actual game states.
- At least one choice is valid whenever event conditions pass.
- The authored choice list contains no more than nine concise options.
- Choice text describes intent before release and outcome after release.
- Effect order is intentional.
- Base and effective weights can be positive in at least one reachable state.
- A state transition replaces mutually exclusive decks instead of adding duplicates.
- Immediate specificity uses `NextEvent`; broad state uses decks or numeric values.
- Repeated events have an appropriate cooldown or appearance cap.
