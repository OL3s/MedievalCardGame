# Event Authoring Contract

`EVENT.md` is the canonical contract for designing, implementing, reviewing, and validating events and choices. Update this file in the same change whenever event fields, lifecycle rules, presentation, or validation behavior changes.

Production content is authored as standalone Godot `.tres` resources registered by [`content/content_catalog.tres`](content/content_catalog.tres). [`docs/content-authoring.md`](docs/content-authoring.md) describes the practical repository workflow without redefining these rules, while [`docs/planned-events.md`](docs/planned-events.md) tracks portfolio coverage and status.

## Core State Model

Choose the narrowest existing memory channel for every consequence:

| Meaning | Store it in | Examples |
| --- | --- | --- |
| Numeric kingdom condition | Resources or faction values | Food, Gold, Military Power, Church Loyalty |
| Broad ongoing state | Active deck presence | War, Married, Heir, Starvation, Plague, Bankruptcy |
| Immediate narrative continuity | `EventChoice.NextEvent` or the follow-up queue | A wedding directly follows accepting a marriage |

Never add a duplicate state boolean, generic history flag, previous-choice value, stored choice direction, or stored derived Influence. If an event seems to require one, first express the requirement through a resource, faction value, active deck, or immediate follow-up.

Faction semantics are fixed:

- Power is what a faction can do: its size, strength, reach, institutions, or workforce.
- Loyalty is who that capacity serves: support, trust, obedience, or hostility.
- Influence is derived from normal-range effective Power multiplied by Loyalty sentiment centered on `50`; it is never stored. Debt/overcharge cannot exceed the normal Influence range.
- Power requirements unlock actions without consuming Power.
- Reduce Power only when concrete capacity is lost, such as soldiers, estates, monasteries, or workers.
- Increase Power only when capacity is materially expanded, funded, recruited, organized, or granted.
- Use Loyalty for political response and Influence when that response should scale with capacity.
- Event and choice availability must use `PowerBand` or `LoyaltyBand`, never raw Power or Loyalty thresholds. These are derived metrics, not additional stored state.

Resources, faction Power, and faction Loyalty are unbounded integers within the runtime integer representation. They share normal boundaries below `20`, `20..39`, `40..59`, `60..79`, and `80` or higher. Resource bands are Depleted, Scarce, Steady, Abundant, and Overflowing. Power and Loyalty use their existing named bands. Values below the normal range retain block `0`, and values above it retain block `4`. Do not add debt or overcharge bands. Repeated outward effects accumulate and must be recovered before a value returns to the normal range.

## Runtime Lifecycle

### Normal Draw

1. Active decks are collected and directional suppression is applied.
2. Each deck is checked for at least one drawable event.
3. One eligible deck is selected using `DeckResource.BaseWeight` plus matching deck weight modifiers.
4. Event conditions, cooldown, maximum appearances, and pre-draw active choices are checked.
5. Event weight modifiers are added to `BaseWeight`; only positive effective weights remain candidates.
6. One event is selected from that deck by effective weight.
7. The selected deck is retained as transient draw provenance for the current card.
8. Choice conditions are evaluated for presentation.
9. The remaining choices are laid out and presented in authored order.

Deck selection and event selection must remain separate. Adding more events to a deck must not make that deck more likely to be selected.

### Follow-Up Draw

The FIFO follow-up queue is checked before normal selection. A queued event:

- still has to pass event conditions, maximum appearances, and post-draw choice validation;
- ignores cooldown because immediate narrative continuity takes priority;
- bypasses weighted selection, so its `BaseWeight` and `WeightModifiers` are not evaluated;
- is discarded if it is no longer valid when dequeued;
- records a successful appearance, consuming its cap and starting or resetting cooldown for later normal draws;
- displays with a `FOLLOW-UP` provenance suffix rather than inferring a deck from catalog membership.

`NextEvent` is the normal way to queue one direct continuation. `QueueEventEffect` is available when queueing is itself one ordered effect or when a choice must enqueue more than one event. A `SuccessionEffect` can also queue its introduction event.

### Resolution

1. The selected choice's effects run in authored array order.
2. `NextEvent`, when present, is queued after every choice effect.
3. The current turn advances.
4. The same card displays plain `ResultText` while actual state is refreshed.
5. For a nonterminal choice, a between-turn autosave records primitive state and stable content IDs.
6. For a nonterminal choice, the next queued or normally selected event is drawn after result feedback.

Effects do not short-circuit after `GameOverEffect`. Put terminal effects last unless later mutation is explicitly intended. A terminal choice awards the completed dynasty profile, invalidates the autosave, and presents dynasty loss after result feedback instead of drawing again. Profile award failure retains the prior autosave so the terminal decree can be retried safely.

### Draw Purity

Drawing and presenting an event never changes kingdom state. The draw consumes selection RNG and records appearance history for cooldown and appearance-cap behavior, but resources, factions, active decks, queued events, succession, and game-over state can change only after the player commits a choice. An event representing an unavoidable occurrence still uses one unconditional choice whose ordered effects apply that occurrence.

### Threshold-Driven Deck Lifecycles

A numeric band can make an onset or recovery event available and can strongly increase both its owning deck and event weight, but crossing the band never adds or removes a deck directly. Every transition remains an authored `DeckEffect` on a committed choice. Use `ConditionalWeightModifier` when one adjustment requires several conditions, such as Depleted Food AND Starvation inactive; all conditions in that modifier must pass.

Production Starvation and Bankruptcy use hysteresis. Their onset events require the corresponding resource to be Depleted and the crisis deck to be inactive. Their recovery events require the resource to be Steady or better while the crisis deck is active. Matching deck and event modifiers make the transition event more than 99 percent likely on the next normal draw when it is the only pending priority transition. Onsets have no cooldown or appearance cap, so a recovered crisis can recur immediately after returning to Depleted. If several crisis transitions become eligible together, one resolves first and the others remain prioritized. The event disappears if its numeric trigger clears before presentation, and only the committed response changes deck state.

Plague is deliberately different: its onset is a low fixed random chance while Plague is inactive, without a Food-based trigger or weight adjustment. Plague still begins and ends only through authored event choices.

## Event Contract

Every event is currently a `SingleEvent`, which inherits `EventAbstract`.

| Field | Required contract |
| --- | --- |
| `Id` | Non-empty, globally unique, lowercase kebab-case stable ID |
| `Title` | Short card heading that remains unchanged through preview and result states |
| `Description` | Situation text; the only event text field that supports Godot BBCode |
| `Image` | Optional future event art; the current card does not render it |
| `BaseWeight` | Starting relative event weight; the effective value must be positive in a reachable state |
| `Conditions` | Event availability checks; every entry must pass |
| `WeightModifiers` | Additive draw-time adjustments evaluated in order |
| `Choices` | Ordered list containing one through nine non-null choices |
| `Cooldown` | Normal-selection lockout using `currentTurn - lastAppearanceTurn <= Cooldown` |
| `MaximumAppearances` | `-1` for unlimited; otherwise the run-wide presentation cap |

IDs are case-sensitive save-data keys. Renaming or removing an ID referenced by an autosave requires an explicit migration or save-version invalidation. Lowering `MaximumAppearances` below a count that an existing save may contain has the same compatibility impact. Follow-up-only events need IDs too.

Use event conditions for whether the situation can happen at all. Do not use them merely to hide one option; that belongs on the choice.

All gameplay mutations belong to choices so the player can preview and deliberately commit them. Event presentation itself is mutation-free.

## Choice Contract

| Field | Required contract |
| --- | --- |
| `PreviewText` | Concise player intent shown in the radial panel and card while armed |
| `ResultText` | Concrete outcome shown after commitment |
| `Conditions` | Availability checks; every entry must pass or the choice is hidden |
| `Effects` | Ordered consequences applied on commitment |
| `NextEvent` | Optional single immediate narrative continuation |

Write `PreviewText` as a decree or clear intent, such as `Open the royal granaries`. Write `ResultText` as the resulting world state, not another instruction. Both fields render as escaped plain text, so BBCode and inline icons work only in `Description`.

Unavailable choices are absent, not disabled. The authored list may contain one through nine choices, and filtering may reduce that count at runtime. Every state in which the event can appear must retain at least one active choice.

Prefer an unconditional fallback when optional choices depend on resources, Power, or decks. When two choices are intended to replace each other, use opposite conditions and verify every boundary value. All conditions in one collection use logical AND; there is no authored OR operator.

An ordinary production Default event has one or two unconditional choices. Additional special choices must include at least one visible resource-band, PowerBand, or LoyaltyBand requirement; they may combine at most two requirements through the normal AND semantics so the requirement rail remains legible. Structural choices may additionally require a broad deck state within that same two-condition limit. One-choice acknowledgements and exhaustive terminal branches remain explicit exceptions to the ordinary decision shape.

### Choice Order and Directions

Directions and keyboard numbers are runtime presentation and must never be authored or saved.

- One active choice is Up.
- Two active choices are Left, then Right.
- Three through nine choices start at Up and continue clockwise in filtered source order.
- One through four choices use directional keyboard input.
- Five through nine choices display clockwise numbers starting from Up.

A single active choice may be an acknowledgement, the only affordable decree, or one branch of a mutually exclusive succession outcome. The UI therefore says to proceed; the choice text provides the actual meaning.

## Conditions

| Type | Fields | Use |
| --- | --- | --- |
| `ResourceCondition` | `ResourceId`, `Comparison`, `BandValue` | Compare Food or Gold through Depleted, Scarce, Steady, Abundant, or Overflowing |
| `FactionCondition` | `FactionId`, `Metric`, `Comparison`, named band/Influence value | Availability uses PowerBand or LoyaltyBand; Influence remains available for capacity-weighted situations |
| `DeckCondition` | `DeckId`, `MustBeActive` | Require a broad state to be active or inactive |

Supported comparisons are `LessThan`, `LessThanOrEqual`, `Equal`, `NotEqual`, `GreaterThanOrEqual`, and `GreaterThan`.

Resource availability and resource weight modifiers always use `ResourceBand`; raw resource thresholds are not authored. `FactionMetric.PowerBand` uses `PowerBandValue` (`Frail`, `Weak`, `Established`, `Strong`, or `Dominant`) and `FactionMetric.LoyaltyBand` uses `LoyaltyBandValue` (`Hostile`, `Opposed`, `Uncertain`, `Supportive`, or `Devoted`). All three band families use boundaries below `20`, `20..39`, `40..59`, `60..79`, and `80` or higher. `ContentCatalog` rejects raw Power or Loyalty metrics in event and choice conditions. Influence remains allowed and uses normal-range effective Power multiplied by Loyalty sentiment centered on `50`.

Use event conditions for reachability and choice conditions for availability. If genuine OR behavior is required, prefer separate events or choices until a reusable composite condition is deliberately implemented.

## Effects

| Type | Behavior | Authoring rule |
| --- | --- | --- |
| `ResourceEffect` | Add a tagged Food/Gold change | Author one of the six signed `ValueChange` tags |
| `FactionEffect` | Add a tagged Power/Loyalty change | Never target Influence; it is derived |
| `FactionPowerScaledResourceEffect` | Scale a tagged resource change by one faction's PowerBand | Use only when material capacity changes the outcome magnitude |
| `DeckEffect` | Add, remove, or replace a deck | Use replace for exclusive pairs such as Peace/War |
| `QueueEventEffect` | Enqueue an event at this point in effect order | Use only when `NextEvent` is insufficient |
| `SuccessionEffect` | Finalize the ruler lifespan, advance the reign, clean configured decks, and optionally queue an introduction | Requires the Heir deck to be active; Power, Loyalty, and resources persist |
| `GameOverEffect` | End the dynasty with a typed cause and reason | MVP cause is `NoHeir`; requires the Heir deck to be inactive and normally appears last |

`ValueChange` resolves consistently across resources, Power, and Loyalty: Minor Loss `-5`, Moderate Loss `-10`, Major Loss `-20`, Minor Gain `+5`, Moderate Gain `+10`, and Major Gain `+20`. `Unspecified` is invalid, and an event with no change omits the effect. Ordinary authored effects do not set absolute values.

Power-scaled resource effects resolve their base tag at Frail `50%`, Weak `75%`, Established `100%`, Strong `150%`, or Dominant `200%`, with deterministic half-up magnitude rounding. The effect reads Power at its exact point in authored effect order, so an earlier Power change can alter the later resource result. Loyalty conditions determine willingness when cooperation is required.

Effects execute exactly in source order. Order state transitions deliberately. For example, replace Peace with War before queueing a follow-up that requires War to be active.

Every death event must pair exactly one heir-active `SuccessionEffect` choice with exactly one heir-inactive `GameOverEffect` choice. A choice may not contain both effects. `ContentCatalog` enforces this pairing and requires every current game-over effect to use `GameOverCause.NoHeir`. Runtime also rejects succession without an heir and game over while an heir is active.

Use `DeckOperation.Replace` for mutually exclusive broad states. `ReplacedOrRemovedDeckId` names the old deck, and `Deck` references the replacement. Presence in `ActiveDecks` is the only active-state flag.

## Weight, Cooldown, and Repetition

Effective event weight is:

```text
max(0, BaseWeight
    + matching ResourceWeightModifier values
    + matching FactionWeightModifier values
    + matching DeckWeightModifier values
    + matching ConditionalWeightModifier values
    + RandomWeightModifier values)
```

Deck weight uses the same additive modifier contract before deck selection. This keeps deck danger separate from event selection while allowing broad states such as faction revolts to become more frequent at higher Power bands.

The condition-based modifiers add a flat `WeightChange`; they do not define curves. `ConditionalWeightModifier` adds its change only when every authored condition passes and is the reusable option for combined resource, faction-band, and deck-state requirements. Use multiple modifiers when a stepped pressure curve is needed. `RandomWeightModifier` draws between its minimum and maximum each time candidate weights are evaluated.

An event or deck with effective weight `0` is excluded from normal selection. Authors must prove that every deck expected to remain selectable has positive effective weight and at least one reachable event with positive effective weight. When `RandomWeightModifier` is present, use its worst-case minimum in any guarantee; being positive only for some random rolls can still leave the deck empty for one evaluation.

Queued events bypass this weighting entirely and may be presented with zero base or effective weight. Weight remains relevant if the same event is also reachable through a normal deck.

`Cooldown = 0` allows normal reselection immediately. A positive cooldown blocks normal selection while `currentTurn - lastAppearanceTurn <= Cooldown`. Follow-ups ignore cooldown. `MaximumAppearances = -1` is unlimited; `0` makes the event ineligible, so use a positive cap when limiting repetition.

## Text and Visual Language

The neutral card body should establish the immediate situation and decision pressure. It should not reveal backend numbers or list all choices in prose. Keep titles and choice text short enough for the portrait card and radial panels.

The card ornament identifies draw provenance. A normal card displays `ROYAL DECREE` beside the selected deck's icon and retains that icon beside `DECREE SEALED` during its result. A queued continuation has no source deck icon and instead displays `ROYAL DECREE · FOLLOW-UP`, then `DECREE SEALED · FOLLOW-UP`. This value comes from the actual selection path, is not authored on the event, and is never persisted; an event may belong to several decks or no deck at all.

Visible choices with one or more authored conditions use the cool-teal special-choice panel treatment, including a stronger border. Their left requirement rail is derived from the same conditions: each faction, resource, or deck identity icon sits above its Power/resource direction, Loyalty face, or active/inactive glyph. Two combined requirements place those vertical pairs side by side in authored order, and tooltips state the exact band and comparison. Unconditional choices retain the dark parchment and aged-gold treatment. Filtering, source order, input directions, and consequences do not depend on this presentation distinction.

Production event descriptions use one consistent three-line structure:

1. One relevant semantic identity icon.
2. One concise bold sentence stating the immediate event.
3. One plain sentence adding context or decision pressure.

```text
[img=32x32]res://assets/icons/factions/military.svg[/img]
[b]Foreign riders crossed the northern border.[/b]
Their duke demands payment before the villages are burned.
```

Keep the icon, bold event statement, and supporting text on separate lines. Do not collapse the bold statement and context into one paragraph. Use a deck icon when the active situation is the primary identity; otherwise use the most relevant faction or resource icon.

Use valid Godot BBCode in `Description`:

```text
[img=32x32]res://assets/icons/factions/military.svg[/img]
[b]Foreign riders crossed the northern border.[/b]
Their duke demands payment [img=24x24]res://assets/icons/changes/negative.svg[/img].
```

Use Godot closing tags such as `[/b]`, never HTML such as `</b>`. The card supplies outer centering, so descriptions must not add alignment wrappers.

Current semantic icon paths are:

- `assets/icons/resources/`: Food and Gold identities.
- `assets/icons/factions/`: Military, Nobility, Church, and Peasantry identities.
- `assets/icons/decks/`: broad active-state identities.
- `assets/icons/changes/`: `really-negative`, `negative`, `neutral`, `positive`, and `really-positive` qualitative changes.

Use identity icons at about `32x32` and change glyphs at about `24x24`. Prefer one relevant identity over decorative icon runs. When authored prose needs to communicate a consequence, pair the affected identity with one qualitative change glyph. Never expose an exact effect delta in player-facing prose.

Armed choices automatically project fixed and faction-Power-scaled resource effects, faction effects, deck effects, and succession changes through the HUD's qualitative channels. Resource and Power previews fill one, two, or three thirds of the affected ring segment in the direction of the change, while Loyalty previews show one, two, or three arrows. A loss from the depleted endpoint retains its dark stroke but adds a slim pale keyline so entering or deepening debt remains visible. Deck additions appear as transparent tiles with a green `+`; removals remain as full-opacity enlarged tiles with a rust `-` until the preview clears. A replacement or succession presents every outgoing and incoming deck. Indicators with a nonzero expected result interpolate once toward the focused 120% size; unaffected indicators interpolate toward an 80%-size, partially transparent unfocused state. Deck tiles use the same one-time focus transition. Returning to neutral restores the normal active-deck row without changing kingdom state. Reduced motion applies these targets immediately. Do not repeat exact values in `PreviewText` or `ResultText`.

## Design Record Template

Complete this record before implementation. Duplicate the choice block as needed, up to nine authored choices.

```text
EVENT
Owning deck:
Stable ID:
Title:
Description BBCode:
Narrative purpose:

AVAILABILITY
Event conditions (all must pass):
Why each condition belongs on the event rather than a choice:

SELECTION
Base weight:
Weight modifiers:
Cooldown:
Maximum appearances:

CHOICE 1
Preview text:
Result text:
Conditions (all must pass):
Effects, in order:
Next event:

CHOICE 2
Preview text:
Result text:
Conditions (all must pass):
Effects, in order:
Next event:

STATE PROOF
Guaranteed fallback or exhaustive mutually exclusive branches:
Lowest reachable active-choice count:
Highest reachable active-choice count (maximum 9):
Broad state represented by decks, not booleans:
Immediate continuity represented by a follow-up, not history state:
Power changes tied to concrete capacity gains/losses:

REVIEW
All referenced IDs registered and stable:
BBCode tags balanced and local icon paths valid:
Every effect and queue order intentional:
Every reachable effective weight positive where needed:
Conditional boundaries exercised:
```

## Equivalent C# Template

The following fragment shows the fields represented by an event `.tres` file after replacing its sample ID, prose, values, and owning deck. Production authors normally set the same fields through Godot resources; the code form remains useful for focused tests and review.

```csharp
SingleEvent eventTemplate = new()
{
    Id = "broken-causeway",
    Title = "The Broken Causeway",
    Description =
        "[img=32x32]res://assets/icons/factions/military.svg[/img]\n"
        + "[b]Floodwater carried away the northern bridge.[/b]\n"
        + "Traders and soldiers wait on opposite banks for a royal decree.",
    BaseWeight = 5.0f,
    Cooldown = 3,
    MaximumAppearances = -1,
};

eventTemplate.Conditions.Add(new DeckCondition
{
    DeckId = "starvation",
    MustBeActive = false,
});
eventTemplate.WeightModifiers.Add(new FactionWeightModifier
{
    FactionId = FactionId.Peasantry,
    Metric = FactionMetric.Influence,
    Comparison = ComparisonOperator.LessThan,
    Value = -1000,
    WeightChange = 8.0f,
});

EventChoice capacityChoice = new()
{
    PreviewText = "Send the military engineers",
    ResultText = "Royal engineers secure the crossing and reopen the road.",
};
capacityChoice.Conditions.Add(new FactionCondition
{
    FactionId = FactionId.Military,
    Metric = FactionMetric.PowerBand,
    Comparison = ComparisonOperator.GreaterThanOrEqual,
    PowerBandValue = FactionPowerBand.Established,
});
capacityChoice.Effects.Add(new ResourceEffect
{
    ResourceId = KingdomResourceId.Gold,
    Change = ValueChange.MinorLoss,
});
capacityChoice.Effects.Add(new FactionEffect
{
    FactionId = FactionId.Military,
    Property = FactionProperty.Loyalty,
    Change = ValueChange.MinorGain,
});

EventChoice fundedChoice = new()
{
    PreviewText = "Hire village masons",
    ResultText = "Paid crews raise a timber bridge and return to their fields.",
};
fundedChoice.Conditions.Add(new ResourceCondition
{
    ResourceId = KingdomResourceId.Gold,
    Comparison = ComparisonOperator.GreaterThanOrEqual,
    BandValue = ResourceBand.Scarce,
});
fundedChoice.Effects.Add(new ResourceEffect
{
    ResourceId = KingdomResourceId.Gold,
    Change = ValueChange.ModerateLoss,
});
fundedChoice.Effects.Add(new FactionEffect
{
    FactionId = FactionId.Peasantry,
    Property = FactionProperty.Loyalty,
    Change = ValueChange.MinorGain,
});

EventChoice fallbackChoice = new()
{
    PreviewText = "Leave the ford unguarded",
    ResultText = "The court postpones the crossing while traffic gathers in the mud.",
};
fallbackChoice.Effects.Add(new FactionEffect
{
    FactionId = FactionId.Nobility,
    Property = FactionProperty.Loyalty,
    Change = ValueChange.MinorLoss,
});

eventTemplate.Choices.Add(capacityChoice);
eventTemplate.Choices.Add(fundedChoice);
eventTemplate.Choices.Add(fallbackChoice);
peaceDeck.Events.Add(eventTemplate);
```

For an unavoidable occurrence, author one unconditional choice and place the occurrence's ordered effects on that choice. Drawing the card remains mutation-free, and committing the choice advances the state through the same resolution path as every other event. Do not create a separate event class.

For a direct continuation, assign its stable ID to `choice.NextEventId`. Effects execute first, then the resolved canonical event is queued. Every follow-up, including events referenced by `QueueEventEffect` or `SuccessionEffect`, must be listed in the manifest's event collection.

Cross-content fields use stable IDs: `DeckEffect.DeckId`, `QueueEventEffect.EventId`, `SuccessionEffect.NewRelationshipDeckId`, and `SuccessionEffect.IntroductionEventId`. Catalog construction resolves them to canonical manifest resources and rejects unknown transition, condition, suppression, cleanup, queue, and follow-up IDs before play.

## Validation Boundary

`ContentCatalog` currently enforces:

- non-empty, unique deck and event IDs;
- every initial deck ID resolves to a registered deck;
- one through nine authored choices per event;
- no null choice entries;
- recursive registration and validation of `NextEvent` references.
- complementary heir succession and no-heir game-over choices, including typed terminal causes.
- no raw Power or Loyalty metrics in event or choice availability conditions.
- valid `0..4` resource-band values for every resource condition and modifier.
- valid `0..4` enum values for every authored PowerBand and LoyaltyBand condition.
- valid non-`Unspecified` value-change tags for every resource and faction effect.

The author and reviewer must still verify:

- non-empty title, description, preview, and result text;
- lowercase kebab-case and save-safe ID changes;
- valid event, choice, deck, and effect references;
- canonical registered deck instances for every deck effect and succession reference;
- an initial Default deck plus exactly one Peace/War and one Single/Married deck;
- balanced supported BBCode and existing local asset paths;
- positive deck weights, reachable event conditions, and guaranteed effective event weights;
- at least one active choice in every reachable state;
- no null conditions, effects, or weight modifiers;
- no duplicate occurrence of the same event resource within one deck;
- mutually exclusive deck transitions and conditional branch boundaries;
- intentional Power semantics, effect order, and queue order;
- readable choice text at every active count from one through nine;
- representative autoplay coverage rather than mere startup success.

Null conditions make their containing event or choice unavailable. Runtime can skip a null effect defensively, but catalog validation rejects it before play. Non-positive event weights are filtered at draw time. These defensive behaviors are not permission to author invalid content.

## Definition of Done

Before treating an event set as complete:

1. Fill in the design record and review state ownership.
2. Register every event in the manifest and make it presentable through an owning deck or a queue-producing stable-ID reference.
3. Exercise all conditional choice combinations, including the fallback-only state.
4. Inspect descriptions and every choice/result state in the real card layout when presentation changed.
5. Run the repository validation commands:

```bash
dotnet build
godot --headless --editor --path . --quit
godot --headless --path . --quit-after 3
godot --headless --path . -- --autoplay 10 --seed 42
godot --headless --path . -- --run-tests
```

Use additional fixed seeds or focused automated tests when one run cannot reach every new branch. Record meaningful content milestones and validation results in [`docs/development-log.md`](docs/development-log.md), and update [`ROADMAP.md`](ROADMAP.md) when project status changes.
