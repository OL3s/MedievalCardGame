# Planned Event Portfolio

This document tracks event inventory, thematic coverage, dependencies, and progress into production `.tres` resources. [`../EVENT.md`](../EVENT.md) remains authoritative for fields, lifecycle behavior, validation, and definition of done. A row here is planning metadata; the referenced `.tres` file is the playable source.

## Counting Policy

- Count unique stable event IDs, not deck memberships.
- Give every event one primary program so portfolio totals do not double-count it.
- Record additional faction, resource, deck, and mechanic coverage separately.
- Count follow-up-only events separately from normal-draw targets.
- Count revolt-onset events separately from the ten direct members of each revolt deck.
- Credit the 15 reviewed migrated baseline events to their owning deck allocations. Retain five migrated situation events and two follow-ups outside the foundation count.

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

## Production Inventory

The production manifest currently contains 13 decks and exactly 2,000 standalone events. The original 136-event inventory remains the reviewed foundation described below. A reproducible matrix-authored expansion adds 1,864 events while preserving the same event, choice, condition, effect, stable-ID, and canonical-registration contracts. The expanded set is structurally validated but still requires broad editorial review, playtesting, and tuning before reaching `Complete`.

### Expanded Allocation

| Owning deck | Direct events |
| --- | ---: |
| `default` | 600 |
| `peace` | 300 |
| `war` | 300 |
| `single` | 160 |
| `married` | 170 |
| `heir` | 120 |
| `starvation` | 100 |
| `plague` | 108 |
| `bankruptcy` | 100 |
| Four faction-revolt decks | 40 |
| Follow-up-only foundation events | 2 |
| **Catalog total** | **2,000** |

The expansion uses 96 named settlements, dedicated civic, diplomatic, military, household, succession, starvation, disease, and insolvency subject programs, all four factions, both resources, two- and three-choice structures, three visible availability gates, fixed and Power-scaled effects, and varied weights and cooldowns. This matrix creates distinct stable IDs and situations while keeping every ordinary event drawable through unconditional responses. `content/expanded_event_inventory.json` is the machine-readable ownership record. `tools/generate_event_portfolio.py` is the reproducible authoring source for generated resources.

### Plague Program

`plague` means that a kingdom-wide epidemic is active. It is not a ruler illness flag and has no stored severity or stage.

- `sickness-at-saltmarsh-quay` is a Default-deck onset available only while Plague is inactive; every response adds the deck.
- Plague onset has a low fixed random weight and no Food-band modifier.
- The direct deck contains 100 pressure events spanning quarantine, burial, clean water, hospices, food supply, displaced households, trade, clergy, physicians, and essential labor.
- Six always-available recovery events remove Plague through every choice.
- Two terminal events provide exactly one heir-active succession branch or one heir-inactive game-over branch.
- Plague survives succession because the epidemic belongs to the kingdom, not the ruler.
- Recovery is always an authored deck removal; improved resources or faction values never remove the state automatically.

### Bankruptcy Program

`bankruptcy` means that crown insolvency has become an ongoing kingdom crisis. Gold remains the exact numeric state; the deck does not store debt amount, severity, or stage.

- `the-empty-royal-vault` is a Default-deck onset requiring Depleted Gold and Bankruptcy inactive; matching deck and event weights make it more than 99 percent likely when it is the only pending priority transition, and every response adds the deck.
- The direct deck contains 94 pressure events spanning arrears, bonds, coinage, creditors, tax farms, mortgaged estates, sold offices, and interrupted royal works.
- Six restructuring events become available at Steady-or-better Gold and remove Bankruptcy through every choice; matching deck and event weights prioritize recovery above 99 percent when it is the only pending transition.
- Bankruptcy survives succession because crown debts and obligations belong to the kingdom.
- Recovery is always an authored deck removal; improving Gold alone never removes the state automatically.

The original inventory tables below remain the historical foundation breakdown rather than the complete 2,000-event listing.

### Baseline Events

| Deck | Stable event IDs | Count |
| --- | --- | ---: |
| `default` | `lean-harvest`, `guild-charter`, `market-town-founded`, `noble-estates`, `monastery-scandal`, `royal-road`, `royal-muster`, `forest-law-judgment`, `the-flooded-weir` | 9 |
| `peace` | `border-invasion`, `border-fort`, `foreign-merchants-quay`, `the-disputed-march` | 4 |
| `war` | `campaign-supplies`, `bloody-battle`, `peace-envoy`, `the-empty-ranks` | 4 |
| `single` | `marriage-proposal`, `the-unwed-household`, `a-lowborn-favorite` | 3 |
| `married` | `household-accounts`, `the-consorts-abbey`, `the-dower-villages` | 3 |
| `heir` | `heir-lessons`, `oaths-to-the-heir` | 2 |
| **Total** | | **25** |

### Faction Programs

| Faction | High Power | Low Power | High Loyalty |
| --- | --- | --- | --- |
| Military | `grand-field-maneuvers`, `the-engineers-corps`, `the-occupied-city`, `the-supreme-command`, `the-closing-ring` | `bandits-on-the-kings-road`, `empty-watchtowers`, `the-shattered-companies`, `the-last-company`, `the-unguarded-coast` | `the-veterans-roll`, `the-safe-convoy`, `volunteers-at-the-breach`, `oathbound-guard`, `the-marshals-victory` |
| Nobility | `barons-muster-the-shires`, `baronial-toll-roads`, `vassal-host-at-war`, `magnates-farm-the-taxes`, `peers-above-the-law` | `ruined-marcher-keeps`, `vacant-shire-courts`, `thin-vassal-banners`, `last-of-the-old-houses`, `empty-manor-ledgers` | `voluntary-noble-aid`, `lords-keep-the-peace`, `loyal-levies-arrive`, `oath-of-the-peerage`, `gift-of-the-estates` |
| Church | `great-tithe-roll`, `monastic-granaries`, `cathedral-schools`, `courts-of-canon-law`, `roads-of-pilgrimage` | `parishes-without-priests`, `roofless-abbeys`, `uncopied-laws`, `vacant-sees`, `stolen-reliquaries` | `sermons-for-the-crown`, `abbey-relief-network`, `oaths-before-the-altar`, `crown-and-crozier`, `the-parish-rolls` |
| Peasantry | `harvest-courts`, `canals-across-the-lowlands`, `market-week-charter`, `three-harvests-abundance`, `census-of-ten-thousand-hearths` | `fields-gone-fallow`, `broken-millstones`, `the-shrunken-tax-roll`, `the-empty-hamlets`, `the-last-oxen` | `hands-for-the-crown`, `the-honest-tithe`, `the-village-watch`, `granaries-of-the-commons`, `the-peoples-gift` |

Each faction row contains five High-Power, five Low-Power, and five High-Loyalty events, for 60 faction-program events.

### Revolt Events

| Faction | Onset | Persistent deck | Direct R01-R10 event IDs |
| --- | --- | --- | --- |
| Military | `military-coup-begins` | `military-coup` | `coup-gates-under-arms`, `coup-barracks-arrears`, `coup-thin-ranks`, `coup-empty-wagons`, `coup-occupied-square`, `coup-arsenal-keys`, `coup-march-on-palace`, `coup-provincial-garrisons`, `coup-crown-at-swordpoint`, `coup-the-final-settlement` |
| Nobility | `noble-rebellion-begins` | `noble-rebellion` | `rebellious-lords-withhold-taxes`, `rebels-command-the-roads`, `fractured-rebel-banners`, `exposed-rebel-granaries`, `courts-of-the-rebel-lords`, `the-rebel-vassal-host`, `rebels-blockade-the-rivers`, `the-pretender-is-crowned`, `rebel-lords-take-the-capital`, `settlement-of-the-rebellion` |
| Church | `church-interdict-begins` | `church-interdict` | `interdict-unburied-dead`, `interdict-silent-bells`, `interdict-scattered-clergy`, `interdict-empty-cloisters`, `interdict-rival-courts`, `interdict-locked-granaries`, `interdict-rival-anointing`, `interdict-pilgrim-cordon`, `interdict-anointed-blade`, `interdict-concordat` |
| Peasantry | `peasant-revolt-begins` | `peasant-revolt` | `revolt-withheld-dues`, `revolt-road-barricades`, `revolt-scattered-bands`, `revolt-hungry-camp`, `revolt-village-councils`, `revolt-burned-rolls`, `revolt-county-keep`, `revolt-seized-harvest`, `revolt-palace-overrun`, `revolt-final-settlement` |

### Additional Events

| Program | Stable event IDs | Count |
| --- | --- | ---: |
| Starvation | `starvation-begins`, `empty-markets`, `famine-labor`, `bread-riot-death` | 4 |
| Household situation | `child-born` | 1 |
| Follow-up-only | `succession-introduction`, `wedding-feast` | 2 |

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

## Migrated Production Review

| Stable event ID | Current owner | Proposed classification | Review note |
| --- | --- | --- | --- |
| `lean-harvest` | `default` | Baseline candidate | Peasantry/Food identity; add a gated production response later |
| `guild-charter` | `default` | Baseline candidate | Nobility/Gold identity |
| `market-town-founded` | `default` | Baseline candidate | Single-choice unavoidable-outcome example |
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

The 15 baseline rows are credited in the production inventory. Situation and follow-up rows remain playable but are counted outside the 125-event foundation.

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
