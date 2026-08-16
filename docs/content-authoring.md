# Content Authoring Workflow

[`../EVENT.md`](../EVENT.md) is the canonical event and choice contract. It defines lifecycle rules, state ownership, fields, conditions, effects, presentation, templates, validation boundaries, and the review checklist. This manual summarizes the normal path but never overrides that contract.

This guide is the practical onboarding path for deciding when to add a deck, event, choice, condition, or follow-up. Read it before editing content, then use the detailed contract in `EVENT.md` when completing the design record.

## Choose The Right Content Type

Use a new deck only for a broad situation that remains true across several events. War, marriage, an heir, starvation, plague, bankruptcy, and an ongoing faction revolt are deck states. Do not create a deck for one decision, one prior choice, a numeric threshold, or a derived tag. Gold stores exact debt; the Bankruptcy deck stores only the broader fact that crown insolvency has become an ongoing crisis.

Use a new event for one situation that asks for a decree. Routine events belong to an existing normal deck. An event whose premise is meaningful only during an ongoing situation belongs to that situation's deck.

Use a choice condition when the situation can occur but one response requires capacity, cooperation, resources, or another broad state. Use an event condition only when the situation itself cannot occur without that state.

Use `NextEvent` for one immediate continuation after all choice effects. Use `QueueEventEffect` only when queue placement is part of ordered effects or more than one continuation is required. Do not add history flags to remember an immediate narrative beat.

## Standard Event Shape

The ordinary Default-deck decision event has one or two unconditional choices plus optional conditional special choices. Every special choice includes a resource-band, PowerBand, or LoyaltyBand requirement and may combine at most two requirements with AND semantics. This keeps the event drawable while rewarding a focused kingdom with additional responses and keeps the requirement rail legible.

Acceptable variations are:

- One unconditional choice for an acknowledgement or mandatory outcome.
- One unconditional fallback plus one or more conditional choices.
- Exhaustive opposite conditions for a terminal heir/no-heir event.
- More than three choices only when each choice is meaningfully distinct and the real card layout has been inspected.

An unavailable choice is absent. Never rely on a disabled-choice presentation, and never author a direction or keyboard number.

Every visible conditional choice automatically receives the cool-teal special-choice treatment and a left-side requirement glyph rail. Faction Power places the faction portrait above a direction glyph, Loyalty places it above the required face, resources sit above a direction glyph, and deck icons sit above active/inactive state. Two combined conditions place those vertical pairs side by side in authored order. All presentation and exact tooltips are derived from `Conditions`; do not add duplicate labels or presentation flags.

For a threshold-driven situation deck, author both halves of the lifecycle. Put the threshold and inactive-state requirements on an onset event, increase the owning deck and event weights through authored modifiers, and add the deck through every committed onset response. Gate recovery at a deliberately higher band when hysteresis is needed, prioritize the active situation deck and recovery event there, and remove the deck through the recovery responses. Never add a runtime observer that changes decks merely because a number crossed a boundary.

## Tags And Effects

Availability must match the state visible in the HUD:

| State | Tags |
| --- | --- |
| Food and Gold | Depleted, Scarce, Steady, Abundant, Overflowing |
| Faction Power | Frail, Weak, Established, Strong, Dominant |
| Faction Loyalty | Hostile, Opposed, Uncertain, Supportive, Devoted |

Do not author raw Food, Gold, Power, or Loyalty thresholds. Debt remains the lowest tag and overcharge remains the highest tag.

Ordinary numeric consequences use one shared `ValueChange` vocabulary:

| Change | Resolved delta |
| --- | ---: |
| `MinorLoss` | `-5` |
| `ModerateLoss` | `-10` |
| `MajorLoss` | `-20` |
| `MinorGain` | `+5` |
| `ModerateGain` | `+10` |
| `MajorGain` | `+20` |

Requirements and consequences are independent. A choice may require Gold at least Scarce and apply MajorLoss; selecting it at Gold `20` can enter debt. Omit a numeric effect when nothing changes. `Unspecified` is invalid.

## Faction Meaning

Power is capacity. Loyalty is willingness. Use them consistently:

| Faction | Power represents | Typical benefits | Hostile outcomes |
| --- | --- | --- | --- |
| Military | Soldiers, officers, equipment, readiness | Defense, enforcement, campaigns | Refusal, mutiny, coup |
| Nobility | Land, vassals, titles, private forces | Taxation, levies, regional rule, succession | Obstruction, pretenders, rebellion |
| Church | Clergy, monasteries, land, religious reach | Legitimacy, education, charity, public calm | Condemnation, interdict, rival authority |
| Peasantry | Population, farmers, workers, production | Food, labor, taxation, recruitment | Avoidance, riot, revolt |

A Power requirement unlocks capacity without consuming it. Change Power only when the result materially gains or loses that capacity. Use Loyalty for the faction's response. Use Influence only when the importance of support or hostility should scale with capacity.

## Deck Checklist

Before creating a deck, answer all of these:

1. What broad ongoing state does its active presence represent?
2. Which event or effect activates it?
3. Which authored outcomes remove or replace it?
4. Which decks does it suppress, if any?
5. Can it coexist with every other situation deck?
6. Does it survive succession?
7. Does it contain a drawable event in every state where it can remain active?
8. Does its stable lowercase kebab-case ID need save migration support?

If those questions do not have concrete answers, the content probably belongs in an existing deck or an immediate follow-up instead.

## Event Checklist

Before implementation:

1. Choose one owning deck and stable event ID.
2. Write the description as a semantic icon, a bold immediate-event sentence, and a plain supporting sentence on three separate lines without listing choices.
3. Write concise intent-oriented preview text and concrete result text.
4. Add one or two unconditional responses before optional special responses.
5. Put situation reachability on the event and response availability on choices.
6. Use visible tags for resource, Power, and Loyalty requirements.
7. Use `ValueChange` tags for ordinary numeric consequences.
8. Order deck transitions, numeric changes, terminal effects, and follow-ups deliberately.
9. Prove at least one choice survives every reachable condition combination.
10. Decide cooldown, appearance cap, and effective-weight behavior.
11. For a deck transition, prove the authored onset/removal conditions and their effective deck-plus-event probability at every boundary.

## Current `.tres` Pipeline

Production content is loaded from [`../content/content_catalog.tres`](../content/content_catalog.tres). Decks and events are standalone resources; choices, conditions, modifiers, and effects are subresources inside their owning event.

The reviewed foundation remains directly authored under `content/events/`. The large portfolio expansion is reproducibly authored by [`../tools/generate_event_portfolio.py`](../tools/generate_event_portfolio.py), which writes standalone resources under `content/events/expanded/`, rebuilds the affected deck arrays, rebuilds the canonical manifest, and records ownership in `content/expanded_event_inventory.json`. Generated files obey the same `EVENT.md` contract and are runtime content, not a separate event system.

To add production content:

1. Select or add a slot in [`planned-events.md`](planned-events.md).
2. Complete the design record in `EVENT.md`.
3. Create referenced follow-up event files before resources that name their stable IDs.
4. Create `content/events/<event-id>.tres` as a `SingleEvent` resource.
5. Add ordered `EventChoice`, condition, modifier, and effect subresources inside that event file.
6. Add a normal event reference to exactly the intended `content/decks/<deck-id>.tres` event array.
7. Add every standalone event to `content/content_catalog.tres`, including follow-up-only events.
8. Keep stable IDs lowercase kebab-case and treat any rename or removal as a save-format decision.
9. Run the Godot editor import check so C# global resource classes and `.tres` files are validated together.
10. Run the definition-of-done checks from `EVENT.md`.

Do not embed a stable event directly inside a deck or the manifest. Decks and the manifest must reference the same standalone event resource so one stable ID resolves to one canonical object.

For matrix-authored expansion content, change the generator's reviewed vocabulary or event constructors rather than editing an output file that the next generation pass will replace. Run `python3 tools/generate_event_portfolio.py`, inspect representative output from every affected deck, review `content/expanded_event_inventory.json`, and then run the same import, deterministic-test, autoplay, and visual checks required for directly authored content. Stable generated IDs have the same save-compatibility requirements as every other event ID.

## Catalog Boundary

`ContentCatalogLoader` loads the stable manifest path and constructs the one resource graph used by new runs, restored saves, autoplay, tests, and developer tools. A content reference is safe for persistence only when its stable ID resolves through that catalog.

The manifest explicitly registers every canonical deck, every canonical event including follow-up-only events, and initial deck IDs in deterministic order.

Cross-content fields store stable IDs rather than external resource references. Catalog construction resolves and validates choice follow-ups, queued events, deck transitions, succession introductions, relationship decks, cleanup decks, deck conditions, and suppression IDs against the canonical manifest graph.

## Resource Layout

Current paths are:

```text
res://content/content_catalog.tres
res://content/decks/<deck-id>.tres
res://content/events/<event-id>.tres
res://content/events/expanded/<event-id>.tres
```

The manifest owns deterministic registration order and initial deck IDs. Resource paths are loading metadata, never save identity. Moving or changing an event must not change selection, filtering, effect order, follow-up behavior, or saves without an explicit migration decision.

## Validation Handoff

Successful startup alone does not prove a new event. Exercise every conditional choice combination, including the fallback-only state, and inspect new prose in the real card layout. Use focused deterministic tests when seeded autoplay cannot guarantee that the event appears.

Run the complete command list in `EVENT.md`, record meaningful results in `development-log.md`, and update `ROADMAP.md` only after the behavior is implemented and verified.
