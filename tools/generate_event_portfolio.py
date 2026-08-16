#!/usr/bin/env python3
"""Generate the expanded standalone event portfolio and canonical registrations."""

from __future__ import annotations

import json
import re
from dataclasses import dataclass
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
EVENT_DIR = ROOT / "content/events/expanded"
DECK_DIR = ROOT / "content/decks"
MANIFEST_PATH = ROOT / "content/content_catalog.tres"
INVENTORY_PATH = ROOT / "content/expanded_event_inventory.json"
TARGET_EVENT_COUNT = 2_000
CRISIS_PRIORITY_WEIGHT = 1_000_000.0

EVENT_PATH_PATTERN = re.compile(r'path="(res://content/events/[^"]+\.tres)"')


@dataclass(frozen=True)
class DeckProfile:
    deck_id: str
    target_count: int
    display_name: str
    icon: str
    base_weight: float
    prefix: str
    court: str
    context: str
    suppression: tuple[str, ...] = ()


PROFILES = (
    DeckProfile("default", 600, "Royal Court", "default", 5.0, "realm", "the royal council", "the realm"),
    DeckProfile("peace", 300, "Peace", "peace", 3.0, "peace", "envoys and magistrates", "the peaceful shires"),
    DeckProfile("war", 300, "War", "war", 5.0, "war", "captains and quartermasters", "the kingdom at war", ("peace",)),
    DeckProfile("single", 160, "Single", "single", 2.0, "single", "the unmarried household", "the royal household"),
    DeckProfile("married", 170, "Married", "married", 2.0, "married", "the consort's household", "the joined royal houses", ("single",)),
    DeckProfile("heir", 120, "Heir", "heir", 2.0, "heir", "the heir's tutors", "the succession court"),
    DeckProfile("starvation", 100, "Starvation", "starvation", 8.0, "famine", "hungry reeves and wardens", "the starving kingdom"),
    DeckProfile("plague", 108, "Plague", "plague", 6.0, "plague", "physicians, clergy, and grave wardens", "the afflicted kingdom"),
    DeckProfile("bankruptcy", 100, "Bankruptcy", "bankruptcy", 7.0, "bankrupt", "creditors, treasurers, and tax officers", "the insolvent crown"),
)


PLACES = (
    "ashford", "blackmere", "calder", "dunwall", "elmbridge", "fenwick", "grayhaven", "hartfell",
    "ironford", "kingsbarrow", "larkspur", "mossley", "northwatch", "oakham", "pikebridge", "queensrest",
    "redwick", "stonecross", "thornmere", "umberleigh", "valecourt", "westermark", "wyvernford", "yarrow",
    "alderfen", "brackenwall", "coldharbor", "dragonmere", "eastcliff", "foxhollow", "gildenford", "highmarsh",
    "ivydale", "juniper-hall", "kestrelwatch", "lowwater", "moonford", "nettleby", "oldbarrow", "pinegate",
    "ravensthorpe", "silvermere", "tallowford", "upper-wold", "vinecross", "whitcombe", "yellowham", "abbots-rest",
    "bellfoundry", "crowhurst", "deepwell", "eagleford", "flintmere", "goosemarket", "hazelwick", "isleham",
    "kingfisher-bay", "longacre", "millcross", "newstead", "orchard-end", "pilgrims-rest", "reedham", "saltmarsh",
    "three-oaks", "undercliff", "vintners-row", "wheatley", "yewgate", "amberley", "briarford", "coppergate",
    "drymere", "evenwood", "fallowcross", "greenbarrow", "honeywick", "innkeepers-row", "judges-ford", "kilnsey",
    "linenhall", "maltbridge", "needlepoint", "oxmarket", "potters-end", "quarryside", "ropewalk", "shepherds-rest",
    "tanners-row", "upland-gate", "weavers-cross", "woolwich", "boars-hollow", "cedarwatch", "dovecote", "farriers-end",
)


MATTERS = (
    ("bridge-toll", "bridge toll", "a disputed toll blocks carts at the river crossing", "restore passage"),
    ("mill-rights", "mill rights", "two villages claim the same waterwheel and its dues", "settle the milling custom"),
    ("market-weights", "market weights", "inspectors find false stones among the market scales", "restore honest trade"),
    ("forest-pannage", "forest pannage", "swineherds and foresters quarrel over ancient woodland rights", "settle the forest claim"),
    ("broken-causeway", "broken causeway", "floodwater has carried away the raised road", "reopen the road"),
    ("salt-duty", "salt duty", "merchants conceal sacks rather than pay the crown's salt duty", "secure the salt trade"),
    ("abbey-boundary", "abbey boundary", "new boundary stones place tenant fields inside abbey land", "judge the boundary"),
    ("ferry-charter", "ferry charter", "rival boatmen present conflicting royal ferry charters", "restore the crossing"),
    ("winter-fodder", "winter fodder", "reeves warn that the draft animals lack winter fodder", "preserve the herds"),
    ("guild-apprentices", "guild apprentices", "masters refuse places to the children of poorer craftsmen", "settle the guild custom"),
    ("pilgrim-road", "pilgrim road", "pilgrims crowd a road whose bridges and wells are failing", "secure the pilgrimage"),
    ("river-weir", "river weir", "a lord's new weir floods farms and traps the upstream catch", "settle the river"),
    ("vacant-bailiff", "vacant bailiff", "a dead bailiff leaves rents, judgments, and keys disputed", "restore local rule"),
    ("coin-clipping", "clipped coin", "money changers pass silver shaved thin at the edges", "defend the coinage"),
    ("lost-cartulary", "lost cartulary", "a fire destroys the book recording rents and obligations", "reconstruct the record"),
    ("common-pasture", "common pasture", "new hedges bar villagers from their common grazing", "settle the pasture"),
    ("harbor-silt", "silted harbor", "mud and wreckage keep deep vessels from the quay", "clear the harbor"),
    ("bell-foundry", "bell foundry", "a cracked casting leaves the parish without its warning bell", "restore the bell"),
    ("stone-quarry", "stone quarry", "the quarry face collapses and buries tools beneath rubble", "restore the quarry"),
    ("wool-staple", "wool staple", "foreign buyers bypass the crown's appointed wool market", "secure the staple"),
    ("orphaned-holding", "orphaned holding", "an orphan's guardians contest the harvest and rents", "protect the holding"),
    ("parish-roof", "parish roof", "winter rain pours through a parish roof onto the altar", "repair the church"),
    ("watch-roster", "watch roster", "householders erase their names from the night watch roll", "restore the watch"),
    ("brewery-dues", "brewery dues", "ale wives reject a new measure used to collect brewing dues", "settle the measure"),
    ("horse-fair", "horse fair", "sick and stolen mounts appear among the fair's remounts", "clean the horse trade"),
    ("granary-keys", "granary keys", "three officials each claim custody of the public grain store", "secure the granary"),
    ("boundary-oak", "boundary oak", "the ancient oak marking two estates falls in a storm", "renew the boundary"),
    ("dyers-stream", "dyers' stream", "dye pits foul the water used by downstream households", "clean the stream"),
    ("widows-dower", "widow's dower", "kinsmen seize land promised for a widow's support", "judge the dower"),
    ("roadside-shrine", "roadside shrine", "offerings vanish from a shrine guarded by rival villages", "protect the shrine"),
    ("mason-strike", "masons' stoppage", "stonecutters abandon a royal work over unpaid wages", "restart the works"),
    ("customary-oven", "common oven", "a manor closes the oven that tenants are bound to use", "settle the baking custom"),
)


FACTIONS = (
    (0, "military", "captains", "soldiers"),
    (1, "nobility", "nobles", "estate officers"),
    (2, "church", "clergy", "parish servants"),
    (3, "peasantry", "villagers", "village workers"),
)

SUPPORTING_TEXT_TEMPLATES = (
    "{court} asks the crown to {benefit} before custom gives way to violence.",
    "The dispute now tests {context} and demands a royal decree.",
    "{actor} seek judgment before the next market day.",
    "Delay will make the quarrel harder to contain.",
    "Both sides invoke old custom, but only the crown can {benefit}.",
    "{actor} wait beneath the royal seal for an answer.",
    "Competing remedies divide {court}.",
    "The crown must decide who bears the remedy.",
)

PLAGUE_PRESSURES = (
    "fever spreads from the riverside lodging houses",
    "grave wardens can no longer bury the dead before nightfall",
    "fear closes workshops faster than sickness empties them",
    "travelers conceal swollen households from the gate watch",
    "healers dispute whether smoke, isolation, or clean water offers protection",
    "abandoned livestock wander through shuttered market lanes",
    "parish bells sound so often that their ropes begin to fray",
    "carters refuse to carry grain through marked districts",
    "families hide the sick to avoid removal from their homes",
    "rumors blame wells, foreigners, beggars, and divine anger in turn",
    "the pesthouse lacks straw, broth, and trustworthy attendants",
    "burial ground runs into the same stream that supplies the lower town",
)

PLAGUE_MATTERS = (
    ("quarantine-cordon", "quarantine cordon", "guards cannot distinguish healthy carriers from fleeing families", "secure the cordon"),
    ("pesthouse-stores", "pesthouse stores", "the pesthouse has exhausted its straw, broth, and lamp oil", "resupply the wards"),
    ("burial-ground", "burial ground", "the parish burial ground is full and new graves threaten the wells", "provide safe burial"),
    ("fouled-wells", "fouled wells", "physicians suspect runoff from crowded lanes has poisoned the wells", "restore clean water"),
    ("fever-ledgers", "fever ledgers", "reeves conceal household deaths to avoid a royal cordon", "restore honest reporting"),
    ("marked-houses", "marked houses", "families scrape warning crosses from doors before the watch arrives", "enforce isolation"),
    ("grave-wagons", "grave wagons", "too few carts remain willing to carry the dead beyond the walls", "restore dignified burial"),
    ("healers-dispute", "healers' dispute", "foreign physicians and monastery infirmarians prescribe rival cures", "coordinate the healers"),
    ("abandoned-herds", "abandoned herds", "livestock from empty holdings wander untended across the fields", "protect the food supply"),
    ("closed-bakehouse", "closed bakehouse", "the town bakehouse closes after fever takes its night workers", "restore bread deliveries"),
    ("pilgrim-cordon", "pilgrim cordon", "pilgrims refuse to abandon a route through afflicted villages", "redirect the pilgrimage"),
    ("market-panic", "market panic", "rumor empties the stalls before sickness reaches the market ward", "steady the market"),
    ("hospice-broth", "hospice broth", "monastery kitchens cannot feed both patients and displaced families", "sustain the hospices"),
    ("orphan-wards", "orphan wards", "children from afflicted households crowd an unguarded guildhall", "protect the orphans"),
    ("funeral-bells", "funeral bells", "constant tolling drives frightened households toward the open roads", "calm the town"),
    ("physicians-pay", "physicians' pay", "trained healers threaten to leave after months without wages", "retain the physicians"),
    ("infected-cargo", "infected cargo", "sealed bales from an afflicted ship remain stacked beside the quay", "dispose of the cargo"),
    ("empty-workshops", "empty workshops", "sickness and fear leave essential workshops without masters", "restore essential crafts"),
    ("roadside-camps", "roadside camps", "families barred from towns gather in unsanitary roadside camps", "shelter the displaced"),
    ("last-rites", "last rites", "too few priests remain willing to enter afflicted homes", "serve the dying"),
)

PEACE_MATTERS = (
    ("border-envoys", "border envoys", "two neighboring lords send envoys over a disputed mile of pasture", "settle the border"),
    ("merchant-treaty", "merchant treaty", "foreign merchants seek equal tolls and protection under royal law", "secure the treaty"),
    ("returned-hostages", "returned hostages", "children exchanged during the last war are finally brought home", "complete the exchange"),
    ("fishing-waters", "fishing waters", "boats from both shores claim the same rich river pools", "settle the waters"),
    ("pilgrim-passage", "pilgrim passage", "a neighboring prince offers safe passage in return for royal guarantees", "open the route"),
    ("refugee-holdings", "refugee holdings", "returning families find strangers farming lands abandoned during war", "resettle the holdings"),
    ("embassy-chapel", "embassy chapel", "foreign envoys request a chapel that local clergy distrust", "protect the embassy"),
    ("truce-market", "truce market", "border towns ask to reopen a market closed since the last raid", "restore border trade"),
    ("ransom-account", "ransom account", "old ransom payments remain disputed after every captive has returned", "close the account"),
    ("shared-bridge", "shared bridge", "two realms offer to rebuild a bridge if tolls are divided fairly", "rebuild the crossing"),
    ("exiled-courtier", "exiled courtier", "a foreign courtier seeks protection from a once-friendly prince", "judge the asylum claim"),
    ("harbor-accord", "harbor accord", "rival ports propose common rules against wreckers and smugglers", "secure the coast"),
    ("marriage-embassy", "marriage embassy", "an allied house offers marriage as the seal of a wider peace", "answer the alliance"),
    ("frontier-shrine", "frontier shrine", "pilgrims from both realms quarrel over custody of a frontier shrine", "settle the shrine"),
    ("coin-exchange", "coin exchange", "traders demand a lawful rate between two realms' silver coins", "stabilize exchange"),
    ("winter-truce", "winter truce", "border captains propose a winter truce before snow closes the passes", "secure the truce"),
)

WAR_MATTERS = (
    ("levy-arrears", "levy arrears", "vassals arrive without the soldiers promised in their levy rolls", "restore the levy"),
    ("supply-wagons", "supply wagons", "mud and broken axles strand the army's supply train", "resupply the army"),
    ("wounded-company", "wounded company", "a battered company returns without surgeons or winter quarters", "care for the wounded"),
    ("deserter-band", "deserter band", "armed deserters prey on farms behind the royal lines", "secure the rear"),
    ("siege-timber", "siege timber", "engineers demand mature forest timber for new engines", "equip the siege train"),
    ("remount-herd", "remount herd", "the cavalry has exhausted every sound horse near camp", "restore the remounts"),
    ("captains-ransom", "captain's ransom", "the enemy offers a captured captain for an impossible ransom", "answer the ransom"),
    ("burned-villages", "burned villages", "families flee villages burned between the two armies", "shelter the displaced"),
    ("river-fort", "river fort", "the enemy begins a fort above the army's only navigable ford", "secure the ford"),
    ("camp-fever", "camp fever", "crowded tents and fouled ditches spread fever through the host", "clean the camp"),
    ("mercenary-pay", "mercenary pay", "foreign companies threaten to change sides over unpaid wages", "hold the companies"),
    ("scouts-report", "scouts' report", "scouts return with conflicting accounts of the enemy road", "choose the march"),
    ("grain-requisition", "grain requisition", "quartermasters demand the seed grain of loyal villages", "feed the host"),
    ("broken-banners", "broken banners", "survivors of three shattered units await reassignment", "reform the companies"),
    ("prisoner-column", "prisoner column", "guards cannot feed the growing column of enemy prisoners", "settle the prisoners"),
    ("winter-camp", "winter camp", "early snow traps the army far from prepared quarters", "secure winter quarters"),
)

SINGLE_MATTERS = (
    ("marriage-envoy", "marriage envoy", "an ambitious house sends portraits, promises, and a guarded marriage offer", "answer the proposal"),
    ("court-favorite", "court favorite", "a favored companion receives gifts that awaken jealousy at court", "settle the household"),
    ("succession-rumor", "succession rumor", "courtiers trade names of distant kin who might inherit an empty throne", "quiet the succession rumor"),
    ("dowry-bargain", "dowry bargain", "negotiators offer a rich dowry tied to burdensome foreign promises", "judge the bargain"),
    ("masked-admirer", "masked admirer", "anonymous verses and costly tokens appear in the royal chamber", "unmask the admirer"),
    ("household-alliance", "household alliance", "two great houses compete to place a spouse beside the crown", "balance the houses"),
    ("pilgrimage-vow", "pilgrimage vow", "the ruler's old vow conflicts with the season's marriage negotiations", "honor the vow"),
    ("foreign-princess", "foreign princess", "a foreign princess arrives before the court has accepted her embassy", "receive the embassy"),
    ("lowborn-suitor", "lowborn suitor", "a gifted courtier without lineage seeks the ruler's public favor", "answer the suit"),
    ("widowed-duchess", "widowed duchess", "a powerful widow offers her hand and an unsettled frontier", "judge the union"),
    ("celibate-counsel", "celibate counsel", "clerics praise an unmarried reign while nobles demand an heir", "answer the council"),
    ("betrothal-gifts", "betrothal gifts", "costly gifts arrive for a betrothal nobody remembers approving", "settle the claim"),
)

MARRIED_MATTERS = (
    ("consorts-household", "consort's household", "the consort's officers claim precedence over older royal servants", "settle the household"),
    ("dower-estates", "dower estates", "lords resist transferring estates promised in the marriage compact", "secure the dower"),
    ("foreign-cousins", "foreign cousins", "the consort's cousins seek offices and estates at court", "answer the kin"),
    ("separate-chapel", "separate chapel", "the consort asks to maintain unfamiliar rites in a private chapel", "settle the chapel"),
    ("royal-quarrel", "royal quarrel", "a private disagreement between ruler and consort divides the household", "reconcile the court"),
    ("consorts-charity", "consort's charity", "the consort pledges royal stores to a growing network of almshouses", "sustain the charity"),
    ("marriage-compact", "marriage compact", "foreign envoys produce a clause the royal council never saw", "judge the compact"),
    ("rival-households", "rival households", "the ruler's and consort's servants refuse to share keys or accounts", "unify the household"),
    ("anniversary-feast", "anniversary feast", "the consort plans a feast while the treasury warns against display", "mark the anniversary"),
    ("consorts-regency", "consort's regency", "the consort asks for authority during the ruler's journey", "define the regency"),
    ("private-correspondence", "private correspondence", "sealed letters link the consort to a troubled foreign court", "answer the letters"),
    ("royal-confessor", "royal confessor", "the consort's confessor condemns customs long accepted at court", "settle the counsel"),
    ("shared-patronage", "shared patronage", "ruler and consort promise the same revenues to rival foundations", "reconcile the grants"),
    ("household-debts", "household debts", "merchants present unpaid accounts bearing the consort's seal", "settle the accounts"),
)

HEIR_MATTERS = (
    ("tutors-curriculum", "tutors' curriculum", "clerics and captains dispute what the heir must learn first", "direct the lessons"),
    ("oath-ceremony", "oath ceremony", "great lords demand changes before swearing loyalty to the heir", "secure the oaths"),
    ("hunting-accident", "hunting accident", "the heir returns injured after disobeying the hunt master", "answer the accident"),
    ("rival-playmates", "rival playmates", "children of competing houses carry their parents' feud into the heir's chambers", "settle the household"),
    ("first-judgment", "first judgment", "the heir asks to decide a real dispute before the gathered court", "guide the judgment"),
    ("heirs-guard", "heir's guard", "factions compete to appoint officers around the heir", "secure the guard"),
    ("foreign-language", "foreign language", "the heir rejects lessons needed for a promised alliance", "restore the lessons"),
    ("saints-relic", "saint's relic", "clergy offer a precious relic to legitimize the succession", "receive the relic"),
    ("bastard-claim", "bastard claim", "a rumored royal bastard appears wherever the heir is proclaimed", "answer the rival claim"),
    ("heirs-estates", "heir's estates", "stewards dispute which lands should fund the heir's household", "settle the estates"),
    ("public-procession", "public procession", "crowds press dangerously close during the heir's first procession", "secure the procession"),
    ("marriage-tutors", "marriage tutors", "envoys begin preparing the young heir for a distant future match", "govern the betrothal"),
)

STARVATION_MATTERS = (
    ("seed-grain", "seed grain", "hungry households break open sacks reserved for spring sowing", "preserve the next harvest"),
    ("empty-granary", "empty granary", "the public granary holds dust, spoiled husks, and false accounts", "restore grain relief"),
    ("bread-line", "bread line", "families wait through the night for loaves that never arrive", "feed the town"),
    ("gleaning-rights", "gleaning rights", "estate guards drive hungry gleaners from harvested fields", "restore lawful gleaning"),
    ("last-oxen", "last oxen", "villagers slaughter the draft animals needed for next year's plowing", "preserve farm capacity"),
    ("grain-hoard", "grain hoard", "searchers discover sealed grain stores behind a merchant's walls", "release hidden grain"),
    ("famine-refugees", "famine refugees", "starving families crowd the gates from worse-stricken shires", "shelter the hungry"),
    ("thin-rations", "thin rations", "soldiers seize rations already measured for children and the sick", "restore fair rations"),
    ("winter-turnips", "winter turnips", "the last frozen roots are claimed by both manor and village", "divide the stores"),
    ("millers-flour", "miller's flour", "the miller withholds flour until debts are paid in silver", "restore milling"),
    ("monastery-stores", "monastery stores", "an abbey bars its granary while crowds gather outside", "open relief stores"),
    ("failed-sowing", "failed sowing", "seed scattered after late rain has failed to rise", "prepare another sowing"),
    ("cattle-road", "cattle road", "drovers divert the last healthy cattle toward foreign buyers", "keep food in the realm"),
    ("soup-cauldron", "soup cauldron", "a charitable kitchen cannot stretch its broth through another week", "sustain the kitchen"),
)

BANKRUPTCY_MATTERS = (
    ("unpaid-garrison", "unpaid garrison", "the garrison has served for months without receiving its wages", "settle the soldiers' arrears"),
    ("royal-bonds", "royal bonds", "merchants refuse another royal bond without stronger guarantees", "restore confidence in the crown"),
    ("pawned-regalia", "pawned regalia", "creditors display royal plate pledged against an overdue loan", "redeem the regalia"),
    ("empty-mint", "empty mint", "the mint lacks silver for coinage or payment of its workers", "restore the coinage"),
    ("tax-farm", "tax farm", "financiers offer ready coin in return for years of harsh tax collection", "settle the revenue bargain"),
    ("creditor-guild", "creditor guild", "a guild of lenders refuses further credit to royal officers", "reopen royal credit"),
    ("seized-customs", "seized customs", "foreign bankers claim the customs revenue of the busiest port", "recover the customs"),
    ("court-arrears", "court arrears", "servants sell access and favors because their stipends remain unpaid", "restore the household accounts"),
    ("debased-coin", "debased coin", "treasurers propose stretching the silver coin with cheaper metal", "defend the currency"),
    ("mortgaged-estates", "mortgaged estates", "royal estates are pledged twice to competing creditors", "settle the mortgages"),
    ("abbey-loan", "abbey loan", "an abbey offers emergency silver in return for lasting privileges", "judge the church loan"),
    ("merchant-boycott", "merchant boycott", "wholesalers withhold goods until old crown debts are honored", "restore market supply"),
    ("sold-offices", "sold offices", "courtiers bid openly for offices once granted for service", "govern the sale of office"),
    ("cancelled-works", "cancelled works", "half-built bridges and walls stand abandoned after payments cease", "settle the royal works"),
    ("ransom-debt", "ransom debt", "a ruler's old ransom still consumes the crown's best revenues", "restructure the ransom"),
    ("coin-flight", "coin flight", "good silver disappears into hoards and foreign markets", "return silver to circulation"),
    ("harvest-advance", "harvest advance", "collectors demand next year's taxes before this harvest is stored", "govern the advance"),
    ("treasurers-flight", "treasurer's flight", "a royal treasurer vanishes with ledgers needed to prove every debt", "reconstruct the accounts"),
    ("foreign-creditors", "foreign creditors", "foreign lenders arrive with armed escorts and sealed judgments", "answer the creditors"),
    ("crown-auction", "crown auction", "brokers prepare to auction royal horses, tapestries, and ceremonial plate", "settle the auction"),
)

DECK_MATTERS = {
    "peace": PEACE_MATTERS,
    "war": WAR_MATTERS,
    "single": SINGLE_MATTERS,
    "married": MARRIED_MATTERS,
    "heir": HEIR_MATTERS,
    "starvation": STARVATION_MATTERS,
    "plague": PLAGUE_MATTERS,
    "bankruptcy": BANKRUPTCY_MATTERS,
}

SUPPORT_PREVIEWS = (
    "Fund a royal remedy", "Appoint crown mediators", "Supply the local wardens",
    "Grant a limited charter", "Send trusted commissioners", "Back the petitioners",
)

LEVY_PREVIEWS = (
    "Enforce the crown's claim", "Place the burden locally", "Collect the disputed dues",
    "Uphold the strict custom", "Leave the officers to decide", "Demand service in return",
)


def existing_event_paths(deck_id: str) -> list[str]:
    path = DECK_DIR / f"{deck_id}.tres"
    if not path.exists():
        return []
    return [
        item for item in EVENT_PATH_PATTERN.findall(path.read_text())
        if "/expanded/" not in item
    ]


def existing_manifest_event_paths() -> list[str]:
    return [
        item for item in EVENT_PATH_PATTERN.findall(MANIFEST_PATH.read_text())
        if "/expanded/" not in item
    ]


def title_case(value: str) -> str:
    return " ".join(part.capitalize() for part in value.replace("-", " ").split())


def quote(value: str) -> str:
    return value.replace("\\", "\\\\").replace('"', '\\"')


def ext_resources(
    include_terminal: bool = False,
    include_conditional_weight: bool = False,
) -> list[str]:
    resources = [
        '[ext_resource type="Script" path="res://src/Data/EventChoice.cs" id="1"]',
        '[ext_resource type="Script" path="res://src/Data/Conditions/ConditionAbstract.cs" id="2"]',
        '[ext_resource type="Script" path="res://src/Data/Conditions/ResourceCondition.cs" id="3"]',
        '[ext_resource type="Script" path="res://src/Data/Conditions/FactionCondition.cs" id="4"]',
        '[ext_resource type="Script" path="res://src/Data/Conditions/DeckCondition.cs" id="5"]',
        '[ext_resource type="Script" path="res://src/Data/Effects/EffectAbstract.cs" id="6"]',
        '[ext_resource type="Script" path="res://src/Data/Effects/ResourceEffect.cs" id="7"]',
        '[ext_resource type="Script" path="res://src/Data/Effects/FactionEffect.cs" id="8"]',
        '[ext_resource type="Script" path="res://src/Data/Effects/FactionPowerScaledResourceEffect.cs" id="9"]',
        '[ext_resource type="Script" path="res://src/Data/Effects/DeckEffect.cs" id="10"]',
        '[ext_resource type="Script" path="res://src/Data/Weights/WeightModifierAbstract.cs" id="11"]',
        '[ext_resource type="Script" path="res://src/Data/Weights/ResourceWeightModifier.cs" id="12"]',
        '[ext_resource type="Script" path="res://src/Data/Weights/FactionWeightModifier.cs" id="13"]',
        '[ext_resource type="Script" path="res://src/Data/SingleEvent.cs" id="14"]',
    ]
    if include_terminal:
        resources.extend((
            '[ext_resource type="Script" path="res://src/Data/Effects/SuccessionEffect.cs" id="15"]',
            '[ext_resource type="Script" path="res://src/Data/Effects/GameOverEffect.cs" id="16"]',
        ))
    if include_conditional_weight:
        resources.append(
            '[ext_resource type="Script" path="res://src/Data/Weights/ConditionalWeightModifier.cs" id="17"]'
        )
    return resources


def resource_effect(resource_id: int, change: int, sub_id: str) -> str:
    resource_line = "" if resource_id == 0 else f"\nResourceId = {resource_id}"
    return f'[sub_resource type="Resource" id="{sub_id}"]\nscript = ExtResource("7"){resource_line}\nChange = {change}'


def faction_effect(faction_id: int, property_id: int, change: int, sub_id: str) -> str:
    faction_line = "" if faction_id == 0 else f"\nFactionId = {faction_id}"
    property_line = "" if property_id == 0 else f"\nProperty = {property_id}"
    return f'[sub_resource type="Resource" id="{sub_id}"]\nscript = ExtResource("8"){faction_line}{property_line}\nChange = {change}'


def routine_event(profile: DeckProfile, local_index: int, global_index: int) -> tuple[str, str, dict[str, object]]:
    matters = DECK_MATTERS.get(profile.deck_id, MATTERS)
    place = PLACES[(global_index // len(matters)) % len(PLACES)]
    matter = matters[global_index % len(matters)]
    matter_id, matter_title, pressure, benefit = matter
    faction_id, faction_icon, actor, capacity = FACTIONS[(global_index // 7) % len(FACTIONS)]
    resource_id = 1 if profile.deck_id == "bankruptcy" else (global_index // 5) % 2
    resource_name = "Food" if resource_id == 0 else "Gold"
    event_id = f"{profile.prefix}-{place}-{matter_id}"
    title = f"{title_case(place)} {title_case(matter_title)}"
    bold_pressure = pressure[0].upper() + pressure[1:]
    supporting_text = SUPPORTING_TEXT_TEMPLATES[global_index % len(SUPPORTING_TEXT_TEMPLATES)].format(
        court=profile.court,
        context=profile.context, actor=actor, benefit=benefit,
    )
    supporting_text = supporting_text[0].upper() + supporting_text[1:]
    if profile.deck_id == "plague":
        plague_pressure = PLAGUE_PRESSURES[local_index % len(PLAGUE_PRESSURES)]
        bold_pressure = plague_pressure[0].upper() + plague_pressure[1:]
        supporting_text = (
            f"{profile.court.capitalize()} ask how the crown will {benefit} "
            "while plague grips the realm."
        )
        icon_path = "decks/plague"
    elif profile.deck_id == "bankruptcy":
        supporting_text = (
            f"{profile.court.capitalize()} ask how the crown will {benefit} "
            "while its debts remain unpaid."
        )
        icon_path = "decks/bankruptcy"
    else:
        icon_path = f"factions/{faction_icon}"

    spend_change = 2 if global_index % 3 else 3
    gain_change = 4 if global_index % 4 else 5
    loyalty_gain = 4 if global_index % 5 else 5
    loyalty_loss = 1 if global_index % 3 else 2
    special_change = 5 if global_index % 4 else 6
    two_choice = global_index % 7 == 0

    blocks = [
        '[gd_resource type="Resource" script_class="SingleEvent" format=3]',
        *ext_resources(),
        resource_effect(resource_id, spend_change, "spend_resource"),
        faction_effect(faction_id, 1, loyalty_gain, "support_loyalty"),
        (
            '[sub_resource type="Resource" id="support_choice"]\n'
            'script = ExtResource("1")\n'
            f'PreviewText = "{SUPPORT_PREVIEWS[global_index % len(SUPPORT_PREVIEWS)]}"\n'
            f'ResultText = "Royal funding lets {actor} {benefit}, and {profile.context} accepts the decree."\n'
            'Effects = Array[ExtResource("6")]([SubResource("spend_resource"), SubResource("support_loyalty")])'
        ),
        resource_effect(resource_id, gain_change, "levy_resource"),
        faction_effect(faction_id, 1, loyalty_loss, "levy_loyalty"),
        (
            '[sub_resource type="Resource" id="levy_choice"]\n'
            'script = ExtResource("1")\n'
            f'PreviewText = "{LEVY_PREVIEWS[global_index % len(LEVY_PREVIEWS)]}"\n'
            f'ResultText = "The crown enforces its claim in the {matter_title} dispute, while {actor} resent the burden."\n'
            'Effects = Array[ExtResource("6")]([SubResource("levy_resource"), SubResource("levy_loyalty")])'
        ),
    ]

    choice_ids = ['SubResource("support_choice")', 'SubResource("levy_choice")']
    if not two_choice:
        gate_kind = global_index % 3
        if gate_kind == 0:
            gate = (
                '[sub_resource type="Resource" id="special_condition"]\n'
                'script = ExtResource("4")\n'
                + ("" if faction_id == 0 else f"FactionId = {faction_id}\n")
                + 'Metric = 3\nComparison = 4\nPowerBandValue = 2'
            )
            preview = f"Send experienced {capacity}"
        elif gate_kind == 1:
            gate = (
                '[sub_resource type="Resource" id="special_condition"]\n'
                'script = ExtResource("4")\n'
                + ("" if faction_id == 0 else f"FactionId = {faction_id}\n")
                + 'Metric = 4\nComparison = 4\nLoyaltyBandValue = 3'
            )
            preview = f"Trust the willing {actor}"
        else:
            gate = (
                '[sub_resource type="Resource" id="special_condition"]\n'
                'script = ExtResource("3")\n'
                + ("" if resource_id == 0 else f"ResourceId = {resource_id}\n")
                + 'Comparison = 4\nBandValue = 2'
            )
            preview = f"Guarantee the work with {resource_name.lower()}"

        scaled_resource_line = "" if resource_id == 0 else f"\nResourceId = {resource_id}"
        faction_line = "" if faction_id == 0 else f"\nScalingFactionId = {faction_id}"
        blocks.extend((
            gate,
            (
                '[sub_resource type="Resource" id="special_resource"]\n'
                f'script = ExtResource("9"){scaled_resource_line}{faction_line}\nBaseChange = {special_change}'
            ),
            faction_effect(faction_id, 1, 4, "special_loyalty"),
            (
                '[sub_resource type="Resource" id="special_choice"]\n'
                'script = ExtResource("1")\n'
                f'PreviewText = "{preview}"\n'
                f'ResultText = "{actor.capitalize()} use their established capacity to {benefit} while holding {profile.context} together."\n'
                'Conditions = Array[ExtResource("2")]([SubResource("special_condition")])\n'
                'Effects = Array[ExtResource("6")]([SubResource("special_resource"), SubResource("special_loyalty")])'
            ),
        ))
        choice_ids.append('SubResource("special_choice")')

    base_weight = 1.0 + (global_index % 3) if profile.deck_id == "default" else 4.0 + (global_index % 5)
    blocks.append(
        '[resource]\n'
        'script = ExtResource("14")\n'
        f'Id = "{event_id}"\n'
        f'Title = "{quote(title)}"\n'
        f'Description = "[img=32x32]res://assets/icons/{icon_path}.svg[/img]\n'
        f'[b]{quote(bold_pressure)}.[/b]\n{quote(supporting_text)}"\n'
        f'BaseWeight = {base_weight:.1f}\n'
        f'Choices = Array[ExtResource("1")]([{", ".join(choice_ids)}])\n'
        f'Cooldown = {3 + (global_index % 6)}'
    )
    content = "\n\n".join(blocks) + "\n"
    return event_id, content, {
        "id": event_id,
        "deck": profile.deck_id,
        "kind": "routine",
        "choices": len(choice_ids),
    }


def plague_onset_event() -> tuple[str, str, dict[str, object]]:
    event_id = "sickness-at-saltmarsh-quay"
    blocks = [
        '[gd_resource type="Resource" script_class="SingleEvent" format=3]',
        *ext_resources(),
        '[sub_resource type="Resource" id="plague_inactive"]\nscript = ExtResource("5")\nDeckId = "plague"\nMustBeActive = false',
        '[sub_resource type="Resource" id="add_plague_1"]\nscript = ExtResource("10")\nDeckId = "plague"',
        resource_effect(1, 2, "seal_cost"),
        faction_effect(3, 1, 2, "seal_loyalty"),
        '[sub_resource type="Resource" id="seal_choice"]\nscript = ExtResource("1")\nPreviewText = "Seal the afflicted quay"\nResultText = "Guards close Saltmarsh Quay, but sickness has already entered the kingdom."\nEffects = Array[ExtResource("6")]([SubResource("add_plague_1"), SubResource("seal_cost"), SubResource("seal_loyalty")])',
        '[sub_resource type="Resource" id="add_plague_2"]\nscript = ExtResource("10")\nDeckId = "plague"',
        resource_effect(0, 2, "hospice_food"),
        faction_effect(2, 1, 4, "hospice_loyalty"),
        '[sub_resource type="Resource" id="hospice_choice"]\nscript = ExtResource("1")\nPreviewText = "Open monastery hospices"\nResultText = "Monasteries receive the sick as plague bells begin to sound across the realm."\nEffects = Array[ExtResource("6")]([SubResource("add_plague_2"), SubResource("hospice_food"), SubResource("hospice_loyalty")])',
        '[resource]\nscript = ExtResource("14")\nId = "sickness-at-saltmarsh-quay"\nTitle = "Sickness at Saltmarsh Quay"\nDescription = "[img=32x32]res://assets/icons/decks/plague.svg[/img]\n[b]A foreign cog reaches Saltmarsh with fever below decks.[/b]\nBy dawn, dockhands and innkeepers bear the same swelling sickness."\nBaseWeight = 30.0\nConditions = Array[ExtResource("2")]([SubResource("plague_inactive")])\nChoices = Array[ExtResource("1")]([SubResource("seal_choice"), SubResource("hospice_choice")])\nCooldown = 12\nMaximumAppearances = 3',
    ]
    return event_id, "\n\n".join(blocks) + "\n", {
        "id": event_id, "deck": "default", "kind": "plague-onset", "choices": 2,
    }


def plague_recovery_event(index: int) -> tuple[str, str, dict[str, object]]:
    names = (
        ("the-clear-bells", "The Clear Bells", "For the first time in a season, dawn passes without a burial bell."),
        ("clean-water-ordinance", "The Clean Water Ordinance", "Physicians trace the worst sickness to fouled wells and crowded channels."),
        ("the-last-pesthouse", "The Last Pesthouse", "Only one pesthouse remains open, and its final patients can now stand unaided."),
        ("ashes-of-the-infected-quarter", "Ashes of the Infected Quarter", "Firebreaks and empty streets have halted sickness in the most afflicted ward."),
        ("return-of-the-market-carts", "Return of the Market Carts", "Carters gather beyond the gates, ready to restore trade if the roads are declared safe."),
        ("the-physicians-account", "The Physicians' Account", "The royal physicians present evidence that the epidemic has broken across every shire."),
    )
    event_id, title, description = names[index]
    blocks = [
        '[gd_resource type="Resource" script_class="SingleEvent" format=3]',
        *ext_resources(),
    ]
    choice_ids: list[str] = []
    choices = (
        ("Fund cleansing and fresh wells", "The crown funds clean water and careful burial, ending the plague at great expense.", 1, 3, 2, 4),
        ("Lift the cordons at once", "The cordons fall and commerce returns, though abandoned households receive little relief.", 1, 4, 3, 2),
        ("Reward the hospice wards", "Hospice workers carry the last patients home, and the plague passes into memory.", 0, 2, 2, 5),
    )
    for choice_index, (preview, result, resource_id, resource_change, faction_id, faction_change) in enumerate(choices):
        suffix = str(choice_index)
        blocks.extend((
            f'[sub_resource type="Resource" id="remove_{suffix}"]\nscript = ExtResource("10")\nOperation = 1\nReplacedOrRemovedDeckId = "plague"',
            resource_effect(resource_id, resource_change, f"resource_{suffix}"),
            faction_effect(faction_id, 1, faction_change, f"faction_{suffix}"),
            (
                f'[sub_resource type="Resource" id="choice_{suffix}"]\nscript = ExtResource("1")\n'
                f'PreviewText = "{preview}"\nResultText = "{result}"\n'
                f'Effects = Array[ExtResource("6")]([SubResource("remove_{suffix}"), SubResource("resource_{suffix}"), SubResource("faction_{suffix}")])'
            ),
        ))
        choice_ids.append(f'SubResource("choice_{suffix}")')
    blocks.append(
        f'[resource]\nscript = ExtResource("14")\nId = "{event_id}"\nTitle = "{quote(title)}"\n'
        f'Description = "[img=32x32]res://assets/icons/decks/plague.svg[/img]\n'
        f'[b]{description}[/b]\nThe council must decide how to end the cordons and account for the losses."\n'
        f'BaseWeight = {14.0 + index:.1f}\nChoices = Array[ExtResource("1")]([{", ".join(choice_ids)}])\nCooldown = 6'
    )
    return event_id, "\n\n".join(blocks) + "\n", {
        "id": event_id, "deck": "plague", "kind": "plague-recovery", "choices": 3,
    }


def plague_terminal_event(index: int) -> tuple[str, str, dict[str, object]]:
    fixtures = (
        ("fever-in-the-royal-chamber", "Fever in the Royal Chamber", "The ruler's fever worsens through the night, and the physicians withdraw before dawn."),
        ("the-black-bell-tolls", "The Black Bell Tolls", "Sickness crosses the palace cordon. Before the black bell finishes tolling, the ruler is dead."),
    )
    event_id, title, description = fixtures[index]
    blocks = [
        '[gd_resource type="Resource" script_class="SingleEvent" format=3]',
        *ext_resources(include_terminal=True),
        '[sub_resource type="Resource" id="heir_active"]\nscript = ExtResource("5")\nDeckId = "heir"',
        '[sub_resource type="Resource" id="succession"]\nscript = ExtResource("15")\nRulerSpecificDeckIds = PackedStringArray("married")\nNewRelationshipDeckId = "single"\nIntroductionEventId = "succession-introduction"',
        '[sub_resource type="Resource" id="succession_choice"]\nscript = ExtResource("1")\nPreviewText = "Continue as the heir"\nResultText = "The heir takes the crown while plague still grips the kingdom."\nConditions = Array[ExtResource("2")]([SubResource("heir_active")])\nEffects = Array[ExtResource("6")]([SubResource("succession")])',
        '[sub_resource type="Resource" id="heir_inactive"]\nscript = ExtResource("5")\nDeckId = "heir"\nMustBeActive = false',
        '[sub_resource type="Resource" id="game_over"]\nscript = ExtResource("16")\nCause = 1\nReason = "The ruler died of plague without a recognized heir. The dynasty has ended."',
        '[sub_resource type="Resource" id="game_over_choice"]\nscript = ExtResource("1")\nPreviewText = "The dynasty ends"\nResultText = "No recognized heir survives to claim the plague-stricken crown."\nConditions = Array[ExtResource("2")]([SubResource("heir_inactive")])\nEffects = Array[ExtResource("6")]([SubResource("game_over")])',
        '[sub_resource type="Resource" id="low_food"]\nscript = ExtResource("12")\nComparison = 1\nBandValue = 1\nWeightChange = 8.0',
        '[sub_resource type="Resource" id="church_opposed"]\nscript = ExtResource("13")\nFactionId = 2\nMetric = 4\nComparison = 1\nLoyaltyBandValue = 1\nWeightChange = 6.0',
        (
            f'[resource]\nscript = ExtResource("14")\nId = "{event_id}"\nTitle = "{title}"\n'
            f'Description = "[img=32x32]res://assets/icons/decks/plague.svg[/img]\n'
            f'[b]{description}[/b]\nThe court turns at once to the question of succession."\n'
            'BaseWeight = 1.0\nWeightModifiers = Array[ExtResource("11")]([SubResource("low_food"), SubResource("church_opposed")])\n'
            'Choices = Array[ExtResource("1")]([SubResource("succession_choice"), SubResource("game_over_choice")])\nCooldown = 20'
        ),
    ]
    return event_id, "\n\n".join(blocks) + "\n", {
        "id": event_id, "deck": "plague", "kind": "plague-terminal", "choices": 2,
    }


def bankruptcy_onset_event() -> tuple[str, str, dict[str, object]]:
    event_id = "the-empty-royal-vault"
    blocks = [
        '[gd_resource type="Resource" script_class="SingleEvent" format=3]',
        *ext_resources(include_conditional_weight=True),
        '[sub_resource type="Resource" id="low_gold"]\nscript = ExtResource("3")\nResourceId = 1\nComparison = 2',
        '[sub_resource type="Resource" id="bankruptcy_inactive"]\nscript = ExtResource("5")\nDeckId = "bankruptcy"\nMustBeActive = false',
        f'[sub_resource type="Resource" id="bankruptcy_priority"]\nscript = ExtResource("17")\nConditions = Array[ExtResource("2")]([SubResource("low_gold"), SubResource("bankruptcy_inactive")])\nWeightChange = {CRISIS_PRIORITY_WEIGHT:.1f}',
        '[sub_resource type="Resource" id="add_bankruptcy_1"]\nscript = ExtResource("10")\nDeckId = "bankruptcy"',
        faction_effect(0, 1, 2, "suspend_military"),
        faction_effect(1, 1, 1, "suspend_nobility"),
        '[sub_resource type="Resource" id="suspend_choice"]\nscript = ExtResource("1")\nPreviewText = "Suspend royal payments"\nResultText = "The crown suspends its payments and openly enters bankruptcy."\nEffects = Array[ExtResource("6")]([SubResource("add_bankruptcy_1"), SubResource("suspend_military"), SubResource("suspend_nobility")])',
        '[sub_resource type="Resource" id="add_bankruptcy_2"]\nscript = ExtResource("10")\nDeckId = "bankruptcy"',
        resource_effect(1, 6, "office_gold"),
        faction_effect(1, 1, 2, "office_loyalty"),
        '[sub_resource type="Resource" id="offices_choice"]\nscript = ExtResource("1")\nPreviewText = "Sell offices for ready coin"\nResultText = "Buyers fill the court with silver, but the crown remains bound by bankruptcy and purchased offices."\nEffects = Array[ExtResource("6")]([SubResource("add_bankruptcy_2"), SubResource("office_gold"), SubResource("office_loyalty")])',
        '[resource]\nscript = ExtResource("14")\nId = "the-empty-royal-vault"\nTitle = "The Empty Royal Vault"\nDescription = "[img=32x32]res://assets/icons/decks/bankruptcy.svg[/img]\n[b]The treasurer opens an empty vault before the assembled council.[/b]\nWages, loans, and court accounts are due, but the crown has no silver left to promise."\nBaseWeight = 0.0\nConditions = Array[ExtResource("2")]([SubResource("low_gold"), SubResource("bankruptcy_inactive")])\nWeightModifiers = Array[ExtResource("11")]([SubResource("bankruptcy_priority")])\nChoices = Array[ExtResource("1")]([SubResource("suspend_choice"), SubResource("offices_choice")])',
    ]
    return event_id, "\n\n".join(blocks) + "\n", {
        "id": event_id, "deck": "default", "kind": "bankruptcy-onset", "choices": 2,
    }


def bankruptcy_recovery_event(index: int) -> tuple[str, str, dict[str, object]]:
    names = (
        ("the-great-debt-roll", "The Great Debt Roll", "Auditors complete one trusted roll of every lawful royal debt."),
        ("accord-of-the-creditors", "Accord of the Creditors", "The crown's largest creditors gather to accept one common settlement."),
        ("redemption-of-the-regalia", "Redemption of the Regalia", "A season of careful payments brings the pawned regalia within reach."),
        ("the-restored-mint", "The Restored Mint", "Fresh silver and honest dies are ready to reopen the royal mint."),
        ("settlement-of-the-arrears", "Settlement of the Arrears", "Treasurers can finally settle the oldest wages and household accounts."),
        ("the-crowns-new-credit", "The Crown's New Credit", "Merchants offer the crown a final compact that can reopen lawful credit."),
    )
    event_id, title, description = names[index]
    blocks = [
        '[gd_resource type="Resource" script_class="SingleEvent" format=3]',
        *ext_resources(include_conditional_weight=True),
        '[sub_resource type="Resource" id="restored_gold"]\nscript = ExtResource("3")\nResourceId = 1\nComparison = 4\nBandValue = 2',
        f'[sub_resource type="Resource" id="recovery_priority"]\nscript = ExtResource("17")\nConditions = Array[ExtResource("2")]([SubResource("restored_gold")])\nWeightChange = {CRISIS_PRIORITY_WEIGHT:.1f}',
    ]
    choice_ids: list[str] = []
    choices = (
        ("Restructure the royal bonds", "Creditors accept longer bonds and the crown leaves bankruptcy under stricter accounts.", 1, 4, 1, 1, 1),
        ("Sell distant crown estates", "The sale of crown estates clears urgent debts and ends the bankruptcy.", 1, 6, 1, 0, 5),
        ("Cancel unfinished royal works", "Cancelled works release enough revenue to settle the crisis, though laborers curse the crown.", 1, 5, 3, 1, 2),
    )
    for choice_index, (preview, result, resource_id, resource_change, faction_id, property_id, faction_change) in enumerate(choices):
        suffix = str(choice_index)
        blocks.extend((
            f'[sub_resource type="Resource" id="remove_{suffix}"]\nscript = ExtResource("10")\nOperation = 1\nReplacedOrRemovedDeckId = "bankruptcy"',
            resource_effect(resource_id, resource_change, f"resource_{suffix}"),
            faction_effect(faction_id, property_id, faction_change, f"faction_{suffix}"),
            (
                f'[sub_resource type="Resource" id="choice_{suffix}"]\nscript = ExtResource("1")\n'
                f'PreviewText = "{preview}"\nResultText = "{result}"\n'
                f'Effects = Array[ExtResource("6")]([SubResource("remove_{suffix}"), SubResource("resource_{suffix}"), SubResource("faction_{suffix}")])'
            ),
        ))
        choice_ids.append(f'SubResource("choice_{suffix}")')
    blocks.append(
        f'[resource]\nscript = ExtResource("14")\nId = "{event_id}"\nTitle = "{quote(title)}"\n'
        f'Description = "[img=32x32]res://assets/icons/decks/bankruptcy.svg[/img]\n'
        f'[b]{description}[/b]\nThe council must choose which lasting burden will restore the crown\'s solvency."\n'
        'BaseWeight = 0.0\nConditions = Array[ExtResource("2")]([SubResource("restored_gold")])\n'
        f'WeightModifiers = Array[ExtResource("11")]([SubResource("recovery_priority")])\n'
        f'Choices = Array[ExtResource("1")]([{", ".join(choice_ids)}])\nCooldown = 6'
    )
    return event_id, "\n\n".join(blocks) + "\n", {
        "id": event_id, "deck": "bankruptcy", "kind": "bankruptcy-recovery", "choices": 3,
    }


def write_deck(profile: DeckProfile, event_paths: list[str]) -> None:
    lines = ['[gd_resource type="Resource" script_class="DeckResource" format=3]', ""]
    lines.append('[ext_resource type="Script" path="res://src/Data/EventAbstract.cs" id="1"]')
    event_ids: list[str] = []
    for index, event_path in enumerate(event_paths, start=2):
        resource_id = str(index)
        event_ids.append(f'ExtResource("{resource_id}")')
        lines.append(f'[ext_resource type="Resource" path="{event_path}" id="{resource_id}"]')
    icon_id = str(len(event_paths) + 2)
    weights_id = str(len(event_paths) + 3)
    deck_script_id = str(len(event_paths) + 4)
    lines.extend((
        f'[ext_resource type="Texture2D" path="res://assets/icons/decks/{profile.icon}.svg" id="{icon_id}"]',
        f'[ext_resource type="Script" path="res://src/Data/Weights/WeightModifierAbstract.cs" id="{weights_id}"]',
        f'[ext_resource type="Script" path="res://src/Data/DeckResource.cs" id="{deck_script_id}"]',
    ))
    modifier_ids: list[str] = []
    if profile.deck_id in ("default", "starvation", "bankruptcy"):
        condition_id = str(len(event_paths) + 5)
        resource_condition_id = str(len(event_paths) + 6)
        deck_condition_id = str(len(event_paths) + 7)
        conditional_weight_id = str(len(event_paths) + 8)
        lines.extend((
            f'[ext_resource type="Script" path="res://src/Data/Conditions/ConditionAbstract.cs" id="{condition_id}"]',
            f'[ext_resource type="Script" path="res://src/Data/Conditions/ResourceCondition.cs" id="{resource_condition_id}"]',
            f'[ext_resource type="Script" path="res://src/Data/Conditions/DeckCondition.cs" id="{deck_condition_id}"]',
            f'[ext_resource type="Script" path="res://src/Data/Weights/ConditionalWeightModifier.cs" id="{conditional_weight_id}"]',
            "",
        ))
        if profile.deck_id == "default":
            lines.extend((
                f'[sub_resource type="Resource" id="starvation_food_depleted"]\nscript = ExtResource("{resource_condition_id}")\nComparison = 2',
                f'[sub_resource type="Resource" id="starvation_inactive"]\nscript = ExtResource("{deck_condition_id}")\nDeckId = "starvation"\nMustBeActive = false',
                f'[sub_resource type="Resource" id="starvation_onset_priority"]\nscript = ExtResource("{conditional_weight_id}")\nConditions = Array[ExtResource("{condition_id}")]([SubResource("starvation_food_depleted"), SubResource("starvation_inactive")])\nWeightChange = {CRISIS_PRIORITY_WEIGHT:.1f}',
                f'[sub_resource type="Resource" id="bankruptcy_gold_depleted"]\nscript = ExtResource("{resource_condition_id}")\nResourceId = 1\nComparison = 2',
                f'[sub_resource type="Resource" id="bankruptcy_inactive"]\nscript = ExtResource("{deck_condition_id}")\nDeckId = "bankruptcy"\nMustBeActive = false',
                f'[sub_resource type="Resource" id="bankruptcy_onset_priority"]\nscript = ExtResource("{conditional_weight_id}")\nConditions = Array[ExtResource("{condition_id}")]([SubResource("bankruptcy_gold_depleted"), SubResource("bankruptcy_inactive")])\nWeightChange = {CRISIS_PRIORITY_WEIGHT:.1f}',
                "",
            ))
            modifier_ids.extend((
                'SubResource("starvation_onset_priority")',
                'SubResource("bankruptcy_onset_priority")',
            ))
        else:
            resource_id = 0 if profile.deck_id == "starvation" else 1
            resource_line = "" if resource_id == 0 else "\nResourceId = 1"
            lines.extend((
                f'[sub_resource type="Resource" id="recovery_resource"]\nscript = ExtResource("{resource_condition_id}"){resource_line}\nComparison = 4\nBandValue = 2',
                f'[sub_resource type="Resource" id="recovery_priority"]\nscript = ExtResource("{conditional_weight_id}")\nConditions = Array[ExtResource("{condition_id}")]([SubResource("recovery_resource")])\nWeightChange = {CRISIS_PRIORITY_WEIGHT:.1f}',
                "",
            ))
            modifier_ids.append('SubResource("recovery_priority")')
    else:
        lines.append("")

    lines.extend((
        "[resource]",
        f'script = ExtResource("{deck_script_id}")',
        f'Id = "{profile.deck_id}"',
        f'DisplayName = "{profile.display_name}"',
        f'Icon = ExtResource("{icon_id}")',
        f'BaseWeight = {profile.base_weight:.1f}',
    ))
    if modifier_ids:
        lines.append(
            f'WeightModifiers = Array[ExtResource("{weights_id}")]([{", ".join(modifier_ids)}])'
        )
    lines.append(f'Events = Array[ExtResource("1")]([{", ".join(event_ids)}])')
    if profile.suppression:
        suppressed = ", ".join(f'"{item}"' for item in profile.suppression)
        lines.append(f"SuppressedDeckIds = PackedStringArray({suppressed})")
    (DECK_DIR / f"{profile.deck_id}.tres").write_text("\n".join(lines) + "\n")


def write_manifest(existing_events: list[str], generated_paths: list[str]) -> None:
    deck_paths = [
        "default", "peace", "war", "single", "married", "heir", "starvation",
        "military-coup", "noble-rebellion", "church-interdict", "peasant-revolt", "plague", "bankruptcy",
    ]
    event_paths = existing_events + generated_paths
    lines = ['[gd_resource type="Resource" script_class="ContentManifest" format=3]', ""]
    lines.append('[ext_resource type="Script" path="res://src/Data/DeckResource.cs" id="1"]')
    deck_ids: list[str] = []
    next_id = 2
    for deck_id in deck_paths:
        resource_id = str(next_id)
        next_id += 1
        deck_ids.append(f'ExtResource("{resource_id}")')
        lines.append(f'[ext_resource type="Resource" path="res://content/decks/{deck_id}.tres" id="{resource_id}"]')
    event_base_id = str(next_id)
    next_id += 1
    lines.append(f'[ext_resource type="Script" path="res://src/Data/EventAbstract.cs" id="{event_base_id}"]')
    event_ids: list[str] = []
    for event_path in event_paths:
        resource_id = str(next_id)
        next_id += 1
        event_ids.append(f'ExtResource("{resource_id}")')
        lines.append(f'[ext_resource type="Resource" path="{event_path}" id="{resource_id}"]')
    manifest_id = str(next_id)
    lines.extend((
        f'[ext_resource type="Script" path="res://src/Data/ContentManifest.cs" id="{manifest_id}"]',
        "",
        "[resource]",
        f'script = ExtResource("{manifest_id}")',
        f'Decks = Array[ExtResource("1")]([{", ".join(deck_ids)}])',
        f'Events = Array[ExtResource("{event_base_id}")]([{", ".join(event_ids)}])',
        'InitialDeckIds = PackedStringArray("default", "peace", "single")',
    ))
    MANIFEST_PATH.write_text("\n".join(lines) + "\n")


def main() -> None:
    EVENT_DIR.mkdir(parents=True, exist_ok=True)
    for old_file in EVENT_DIR.glob("*.tres"):
        old_file.unlink()

    existing_manifest_events = existing_manifest_event_paths()
    if len(existing_manifest_events) != 136:
        raise RuntimeError(
            f"Expected the reviewed 136-event foundation, found {len(existing_manifest_events)} events."
        )

    existing_by_deck = {
        profile.deck_id: existing_event_paths(profile.deck_id)
        for profile in PROFILES
    }
    generated_by_deck: dict[str, list[str]] = {profile.deck_id: [] for profile in PROFILES}
    inventory: list[dict[str, object]] = []
    generated_paths: list[str] = []

    onset_id, onset_content, onset_record = plague_onset_event()
    onset_path = f"res://content/events/expanded/{onset_id}.tres"
    (EVENT_DIR / f"{onset_id}.tres").write_text(onset_content)
    generated_by_deck["default"].append(onset_path)
    generated_paths.append(onset_path)
    inventory.append(onset_record)

    onset_id, onset_content, onset_record = bankruptcy_onset_event()
    onset_path = f"res://content/events/expanded/{onset_id}.tres"
    (EVENT_DIR / f"{onset_id}.tres").write_text(onset_content)
    generated_by_deck["default"].append(onset_path)
    generated_paths.append(onset_path)
    inventory.append(onset_record)

    global_index = 0
    for profile in PROFILES:
        existing_count = len(existing_by_deck.get(profile.deck_id, []))
        special_count = 2 if profile.deck_id == "default" else 0
        if profile.deck_id == "plague":
            special_count = 8
        elif profile.deck_id == "bankruptcy":
            special_count = 6
        routine_count = profile.target_count - existing_count - special_count
        if routine_count < 0:
            raise RuntimeError(f"Target for {profile.deck_id} is below its existing event count.")
        for local_index in range(routine_count):
            event_id, content, record = routine_event(profile, local_index, global_index)
            path = f"res://content/events/expanded/{event_id}.tres"
            if (EVENT_DIR / f"{event_id}.tres").exists():
                raise RuntimeError(f"Generated duplicate event ID: {event_id}")
            (EVENT_DIR / f"{event_id}.tres").write_text(content)
            generated_by_deck[profile.deck_id].append(path)
            generated_paths.append(path)
            inventory.append(record)
            global_index += 1

    for index in range(6):
        event_id, content, record = plague_recovery_event(index)
        path = f"res://content/events/expanded/{event_id}.tres"
        (EVENT_DIR / f"{event_id}.tres").write_text(content)
        generated_by_deck["plague"].append(path)
        generated_paths.append(path)
        inventory.append(record)
    for index in range(2):
        event_id, content, record = plague_terminal_event(index)
        path = f"res://content/events/expanded/{event_id}.tres"
        (EVENT_DIR / f"{event_id}.tres").write_text(content)
        generated_by_deck["plague"].append(path)
        generated_paths.append(path)
        inventory.append(record)
    for index in range(6):
        event_id, content, record = bankruptcy_recovery_event(index)
        path = f"res://content/events/expanded/{event_id}.tres"
        (EVENT_DIR / f"{event_id}.tres").write_text(content)
        generated_by_deck["bankruptcy"].append(path)
        generated_paths.append(path)
        inventory.append(record)

    if len(generated_paths) != TARGET_EVENT_COUNT - len(existing_manifest_events):
        raise RuntimeError(
            f"Expected {TARGET_EVENT_COUNT - len(existing_manifest_events)} generated events, "
            f"created {len(generated_paths)}."
        )

    for profile in PROFILES:
        all_paths = existing_by_deck.get(profile.deck_id, []) + generated_by_deck[profile.deck_id]
        if len(all_paths) != profile.target_count:
            raise RuntimeError(
                f"Deck {profile.deck_id} expected {profile.target_count} events, found {len(all_paths)}."
            )
        write_deck(profile, all_paths)

    write_manifest(existing_manifest_events, generated_paths)
    INVENTORY_PATH.write_text(json.dumps({
        "schemaVersion": 1,
        "totalCatalogEvents": TARGET_EVENT_COUNT,
        "preservedFoundationEvents": len(existing_manifest_events),
        "generatedEvents": len(generated_paths),
        "deckTargets": {profile.deck_id: profile.target_count for profile in PROFILES},
        "events": inventory,
    }, indent=2) + "\n")
    print(
        f"Generated {len(generated_paths)} events; catalog now targets "
        f"{TARGET_EVENT_COUNT} events across 13 decks."
    )


if __name__ == "__main__":
    main()
