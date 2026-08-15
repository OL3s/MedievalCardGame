# Planned Event Portfolio

This document tracks event inventory, thematic coverage, dependencies, and progress into production `.tres` resources. [`../EVENT.md`](../EVENT.md) remains authoritative for fields, lifecycle behavior, validation, and definition of done. A row here is planning metadata; the referenced `.tres` file is the playable source.

## Counting Policy

- Count unique stable event IDs, not deck memberships.
- Give every event one primary program so portfolio totals do not double-count it.
- Record additional faction, resource, deck, and mechanic coverage separately.
- Count follow-up-only events separately from normal-draw targets.
- Count revolt-onset events separately from the ten direct members of each revolt deck.
- Treat the 22 migrated prototype events as review candidates until they satisfy the new portfolio conventions.

## Event Shape

The normal decision event has two unconditional choices and up to one gated special choice. Specialized events may use an event-level band condition, but every state in which they appear must retain one or two available responses. One-choice acknowledgements and exhaustive heir/no-heir terminal branches remain explicit exceptions.

Availability uses resource, Power, and Loyalty tags. Ordinary numeric outcomes use `ValueChange` tags. Capacity-scaled production uses `FactionPowerScaledResourceEffect` with the shared PowerBand multiplier table.

## Foundation Target

| Primary program | Target | Allocation |
| --- | ---: | --- |
| Baseline | 25 | No event-level condition beyond owning deck state |
| High Power | 20 | 5 per faction: 3 Strong, 2 Dominant |
| Low Power | 20 | 5 per faction: 3 Weak, 2 Frail |
| High Loyalty | 20 | 5 per faction: 3 Supportive, 2 Devoted |
| Revolt decks | 40 | 10 direct members per faction |
| **Foundation** | **125** | Unique normal-draw event IDs |
| Revolt onsets | 4 | Tracked outside direct revolt membership |
| Follow-up-only | Separate | Immediate continuity and aftermath |

The first practical normal-draw portfolio is therefore 129 events before follow-up-only cards.

## Long-Term Target

| Primary program | Target |
| --- | ---: |
| Baseline | 100 |
| High Power | 80 |
| Low Power | 80 |
| High Loyalty | 80 |
| Revolt decks | 40 |
| **Long-term total** | **380** |

The foundation proves the structure and ratios before the baseline and faction programs expand.

## Baseline Allocation

Baseline events have no event-level conditions beyond their owning deck being active. Conditional special choices are encouraged.

| Deck | Foundation | Long term | Themes |
| --- | ---: | ---: | --- |
| `default` | 9 | 40 | Court, economy, law, infrastructure, faction conflicts |
| `peace` | 4 | 18 | Diplomacy, trade, borders, peacetime capacity |
| `war` | 4 | 18 | Campaigns, defense, supply, negotiation |
| `single` | 3 | 10 | Courtship, alliances, unmarried household pressure |
| `married` | 3 | 10 | Consort, household, dynastic alliance |
| `heir` | 2 | 4 | Education, legitimacy, succession preparation |
| **Total** | **25** | **100** | |

Starvation and faction revolts are situation programs rather than baseline allocation.

## Faction Programs

| Faction | Capacity identity | Main links | Hostile crisis |
| --- | --- | --- | --- |
| Military | Soldiers, officers, equipment, readiness | Defense, enforcement, campaign Food/Gold | `military-coup` |
| Nobility | Land, vassals, titles, private forces | Gold, taxation, levies, succession | `noble-rebellion` |
| Church | Clergy, monasteries, land, religious reach | Legitimacy, education, charity, public Loyalty | `church-interdict` |
| Peasantry | Population, farmers, workers, production | Food, labor, taxation, recruitment | `peasant-revolt` |

For each faction reserve:

| Slot range | Count | Event availability |
| --- | ---: | --- |
| `*-HP-S01..03` | 3 | PowerBand >= Strong |
| `*-HP-D01..02` | 2 | PowerBand == Dominant |
| `*-LP-W01..03` | 3 | PowerBand <= Weak |
| `*-LP-F01..02` | 2 | PowerBand == Frail |
| `*-HL-S01..03` | 3 | LoyaltyBand >= Supportive |
| `*-HL-D01..02` | 2 | LoyaltyBand == Devoted |

Faction prefixes are `MIL`, `NOB`, `CHR`, and `PEA`. Plan IDs are editorial; stable event IDs are reserved only after a premise is accepted.

## Scaled Outcomes

| PowerBand | Multiplier |
| --- | ---: |
| Frail | 50% |
| Weak | 75% |
| Established | 100% |
| Strong | 150% |
| Dominant | 200% |

Use scaling when faction capacity changes the size of an outcome. Use Loyalty conditions when willingness determines whether the response exists. Peasantry Power can scale Food production; Nobility Power can scale tax or levy outcomes; Church Power can scale organized relief; Military Power can scale defense-related resource outcomes. Do not use scaling merely to make every faction number affect every event.

## Revolt Onsets

| Plan ID | Provisional stable ID | Conditions | Adds deck |
| --- | --- | --- | --- |
| `MIL-ONSET-01` | `military-coup-begins` | Military Hostile; deck inactive | `military-coup` |
| `NOB-ONSET-01` | `noble-rebellion-begins` | Nobility Hostile; deck inactive | `noble-rebellion` |
| `CHR-ONSET-01` | `church-interdict-begins` | Church Hostile; deck inactive | `church-interdict` |
| `PEA-ONSET-01` | `peasant-revolt-begins` | Peasantry Hostile; deck inactive | `peasant-revolt` |

Onset weight increases through PowerBand modifiers. Every onset response starts the broad crisis, although opening consequences may differ.

Revolt decks persist until an authored resolution removes them. Loyalty recovery alone does not remove an ongoing revolt. Several revolt decks may coexist.

| PowerBand | Revolt deck weight |
| --- | ---: |
| Frail | 2 |
| Weak | 4 |
| Established | 6 |
| Strong | 8 |
| Dominant | 10 |

## Revolt Deck Slots

Each faction reserves ten direct deck members:

| Slot | Function | Availability guidance |
| --- | --- | --- |
| `R01` | Broad pressure | Always drawable while active |
| `R02` | Broad pressure | Always drawable while active |
| `R03` | Weak revolt opportunity or desperation | PowerBand <= Weak |
| `R04` | Weak revolt opportunity or desperation | PowerBand <= Weak |
| `R05` | Organized force | PowerBand >= Established |
| `R06` | Organized force | PowerBand >= Established |
| `R07` | Strong escalation | PowerBand >= Strong |
| `R08` | Strong escalation | PowerBand >= Strong |
| `R09` | Dominant climax with succession/game-over potential | PowerBand == Dominant |
| `R10` | Negotiated or forceful resolution | Always drawable while active |

Use plan IDs `MIL-R01..10`, `NOB-R01..10`, `CHR-R01..10`, and `PEA-R01..10`. Every PowerBand must leave at least one drawable event in each active revolt deck.

## Migrated Prototype Review

| Stable event ID | Current owner | Proposed classification | Review note |
| --- | --- | --- | --- |
| `lean-harvest` | `default` | Baseline candidate | Peasantry/Food identity; add a gated production response later |
| `guild-charter` | `default` | Baseline candidate | Nobility/Gold identity |
| `market-town-founded` | `default` | Baseline candidate | On-draw acknowledgement exception |
| `noble-estates` | `default` | Baseline candidate | Two fallbacks plus resource-gated response |
| `monastery-scandal` | `default` | Baseline candidate | Church institutional Power example |
| `royal-road` | `default` | Baseline candidate | Peasantry labor example |
| `royal-muster` | `default` | Baseline candidate | Military capacity example |
| `starvation-begins` | `default` | Situation onset | Outside baseline quota |
| `border-invasion` | `peace` | Baseline candidate | Reference conditional-choice pattern |
| `border-fort` | `peace` | Baseline candidate | AND-gated Military/Gold response |
| `campaign-supplies` | `war` | Baseline candidate | Wartime resource pressure |
| `bloody-battle` | `war` | Baseline candidate | Power-gated assault choice |
| `peace-envoy` | `war` | Baseline candidate | War-to-Peace resolution |
| `marriage-proposal` | `single` | Baseline candidate | Relationship transition and follow-up |
| `child-born` | `married` | Household situation | Heir-inactive condition; outside strict baseline quota |
| `household-accounts` | `married` | Baseline candidate | Ordinary relationship economy choice |
| `heir-lessons` | `heir` | Baseline candidate | Faction-alignment choice |
| `empty-markets` | `starvation` | Starvation situation | Crisis recovery and deck removal |
| `famine-labor` | `starvation` | Starvation situation | Conditional Food and Church choices |
| `bread-riot-death` | `starvation` | Starvation climax | Existing terminal branch reference |
| `succession-introduction` | Follow-up | Follow-up-only | Succession acknowledgement |
| `wedding-feast` | Follow-up | Follow-up-only | Marriage continuation |

Candidate status does not reject playable migrated content. It means the event has not yet been credited toward the new production portfolio.

## Event Registry Fields

| Field | Purpose |
| --- | --- |
| Plan ID | Editorial tracking |
| Stable event ID | Runtime and save identity |
| Working title | Narrative identity |
| Primary program | Exactly one counting bucket |
| Coverage tags | Factions, resources, decks, mechanics |
| Owning deck | Normal draw source or follow-up-only |
| Premise | One-sentence pressure |
| Unconditional choices | Guaranteed responses |
| Special choices | Gated perks or risks |
| Availability | Event-level tag/deck requirements |
| Consequences | Change tags, scaling, deck transitions |
| Follow-ups | Immediate continuation IDs |
| Fallback proof | Guaranteed active-choice argument |
| `.tres` path | Production source |
| Status | Workflow state |

## Status Workflow

```text
Candidate
Slotted
Designed
Contract reviewed
Ready for .tres
.tres authored
Cataloged
Validated
Playtested
Tuned
Complete
Blocked
Retired
```

Only `Cataloged` and later statuses imply playable content. Only `Complete` counts toward a finished milestone.

## Coverage Review

- Every faction has all 5 high-Power, 5 low-Power, 5 high-Loyalty, and 10 revolt slots filled.
- Every baseline deck meets its allocation.
- Supportive and Devoted content grants cooperation benefits rather than only more Loyalty.
- Weak-faction content creates vulnerabilities and alternative strategies, not only punishment.
- Every revolt has pressure, escalation, climax, and resolution paths.
- Resource and faction effects use tags; scaling appears only where capacity logically affects magnitude.
- Every conditional event has a fallback proof and focused deterministic coverage.
