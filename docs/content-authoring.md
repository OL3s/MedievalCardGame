# Content Authoring

## Current Workflow

Prototype content is currently assembled in `src/Content/DemoContent.cs`. This keeps references explicit while the data model changes. Do not expand this into a large production event library; Roadmap Phase 2 moves stable content to Godot `.tres` resources and adds validation.

## Stable IDs

Use lowercase kebab-case IDs such as `lean-harvest`, `peace`, and `royal-ball`. IDs are case-sensitive and will become save-data keys, so renaming one after persistence ships requires a migration.

Every deck and normally selected event needs a unique, non-empty ID. Follow-up-only events should also have IDs because appearance tracking and future saves reference them.

## Event Shape

An event contains:

| Field | Meaning |
| --- | --- |
| `Id` | Stable programmatic identity |
| `Title` | Short card heading |
| `Description` | Situation presented before a decree |
| `Image` | Optional event art |
| `BaseWeight` | Starting relative event weight |
| `Conditions` | All must pass before the event can be selected |
| `WeightModifiers` | Additive adjustments evaluated at draw time |
| `OnDrawEffects` | Rare effects caused by the event appearing |
| `Choices` | Ordered dynamic choice list |
| `Cooldown` | Number of complete turns before normal reselection |
| `MaximumAppearances` | `-1` for unlimited, otherwise a run-wide cap |

Keep most consequences on choices. Use on-draw effects only when seeing the event must itself mutate the kingdom.

## Choice Shape

`PreviewText` states the decree while dragging. `ResultText` states what happened after release. Conditions decide whether the choice exists in the current state. Effects run in array order. `NextEvent` queues one immediate narrative continuation after effects.

Never author a direction. Direction assignment changes with the number of currently valid choices.

An informational event still needs one choice such as `Continue`. Any event that can reach zero valid choices must be fixed or guarded by event-level conditions.

## Conditions

Available condition resources are:

| Type | Checks |
| --- | --- |
| `ResourceCondition` | A kingdom resource against an integer |
| `FactionCondition` | Faction Power or Loyalty against an integer |
| `DeckCondition` | Whether a stable deck ID is active or inactive |

Conditions within one collection use logical AND. If OR behavior is needed, prefer separate events or choices unless a genuine reusable composite condition is designed.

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

Available event modifiers inspect resources, faction values, deck presence, or add bounded random variation. Conditional modifiers are flat adjustments. Model a steep trigger with multiple thresholds until a curve-based modifier is deliberately added.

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
