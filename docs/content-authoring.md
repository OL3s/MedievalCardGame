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

Use repository resources only, keep inline icons close to `32x32`, and prefer the standalone icons under `assets/icons/` over cropping a state atlas. Unsupported or unclosed BBCode makes narrative text harder to validate and should be treated as a content error.

Icon-only consequence text pairs an identity icon with one qualitative change glyph. For example, Treasury improving is `[img=32x32]res://assets/icons/resources/treasury.svg[/img][img=24x24]res://assets/icons/changes/positive.svg[/img]`. Use `really-negative`, `negative`, `neutral`, `positive`, or `really-positive`; do not print the exact backend delta in player-facing prose.

## Choice Shape

`PreviewText` states the decree and replaces the event body only while the drag is armed beyond the commit threshold. `ResultText` replaces the body of the same card after release and remains there during the feedback delay. Both fields are presented as plain text; the event title does not change. Conditions decide whether the choice exists in the current state. Effects run in array order. `NextEvent` queues one immediate narrative continuation after effects.

Numeric resource and faction effects automatically produce qualitative HUD previews while a choice is armed. Authors should not duplicate these consequences in exact player-facing numbers. Resources, faction Power, and faction Loyalty use arrows, with absolute changes of `10` or more using the strong double variant. Loyalty also previews only whole five-block aura transitions; changes within one hidden band retain the arrow without revealing progress toward the next block.

Never author a direction. Direction assignment changes with the number of currently valid choices.

An informational event still needs one choice such as `Continue`. Any event that can reach zero valid choices must be fixed or guarded by event-level conditions.

## Events That Happen

Do not add a separate static-event class. An event that happens without a decree is a normal `SingleEvent` with exactly one unconditional choice. Put the already-occurred mutation in `OnDrawEffects`, give the choice acknowledgement text, and leave its `Effects` empty unless acknowledging truly causes another consequence.

Runtime direction layout assigns one valid choice to Up, and directional alignment requires an actual upward swipe. `market-town-founded` is the current example: Treasury and Merchant Power change when the card appears, then the player swipes up to enter the town in the ledger.

## Conditions

Available condition resources are:

| Type | Checks |
| --- | --- |
| `ResourceCondition` | A kingdom resource against an integer |
| `FactionCondition` | Faction Power, Loyalty, or derived Influence against an integer |
| `DeckCondition` | Whether a stable deck ID is active or inactive |

Conditions within one collection use logical AND. If OR behavior is needed, prefer separate events or choices unless a genuine reusable composite condition is designed.

Faction Influence is calculated as `Power × Loyalty` in 64-bit arithmetic. Use it when support or hostility should matter in proportion to the faction's size. Do not add Influence to `FactionState`, save it, or target it with `FactionEffect`; it is always derived from the two vector components.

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

Use `DeckEffect.Replace` for mutually exclusive base states. The replacement ID goes in `ReplacedOrRemovedDeckId`; `Deck` is the replacement resource.

## Weighting

Deck weighting and event weighting are intentionally separate. `DeckResource.BaseWeight` determines which eligible active deck is selected. An event's effective weight is its base plus all matching modifiers, clamped to zero.

Available event modifiers inspect resources, faction Power/Loyalty/Influence, deck presence, or add bounded random variation. Conditional modifiers are flat adjustments. Model a steep trigger with multiple thresholds until a curve-based modifier is deliberately added.

## Review Checklist

- The event and referenced decks have stable unique IDs.
- Event conditions can be reached from actual game states.
- At least one choice is valid whenever event conditions pass.
- Choice text describes intent before release and outcome after release.
- Effect order is intentional.
- Base and effective weights can be positive in at least one reachable state.
- A state transition replaces mutually exclusive decks instead of adding duplicates.
- Immediate specificity uses `NextEvent`; broad state uses decks or numeric values.
- Repeated events have an appropriate cooldown or appearance cap.
