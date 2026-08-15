using Godot;
using MedievalCardGame.Data;
using MedievalCardGame.Data.Conditions;
using MedievalCardGame.Data.Effects;
using MedievalCardGame.Data.Weights;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Content;

public static class DemoContent
{
    public static ContentCatalog CreateCatalog()
    {
        DeckResource defaultDeck = Deck("default", "Royal Court", 5.0f);
        DeckResource peaceDeck = Deck("peace", "Peace", 3.0f);
        DeckResource warDeck = Deck("war", "War", 5.0f, "peace");
        DeckResource singleDeck = Deck("single", "Unwed", 2.0f);
        DeckResource marriedDeck = Deck("married", "Royal Household", 2.0f, "single");
        DeckResource heirDeck = Deck("heir", "Heir", 2.0f);
        DeckResource starvationDeck = Deck("starvation", "Starvation", 8.0f);

        SingleEvent successionIntroduction = Event(
            "succession-introduction",
            "A New Crown",
            "[img=32x32]res://assets/icons/decks/heir.svg[/img]\n"
            + "The bells toll for the dead ruler. Before dawn, the heir kneels beneath the old crown.",
            1.0f,
            Choice(
                "Rise and face the realm",
                "The dynasty survives. The court now measures a new sovereign.",
                Array.Empty<EffectAbstract>()));

        SingleEvent weddingFeast = Event(
            "wedding-feast",
            "The Wedding Feast",
            "[img=32x32]res://assets/icons/decks/married.svg[/img]\n"
            + "Candles blaze across the great hall while rival houses watch the new royal union.",
            1.0f,
            Choice(
                "Toast the realm",
                "The celebration binds the court, though the cellars and coffers are lighter.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Food, -5),
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, 6),
                }));

        defaultDeck.Events.Add(Event(
            "lean-harvest",
            "A Lean Harvest",
            "[img=32x32]res://assets/icons/resources/food.svg[/img]\n"
            + "[b]Rain flattened the southern fields.[/b]\n"
            + "Villagers gather beneath the keep, waiting to learn who will eat.",
            8.0f,
            Choice(
                "Open the royal granaries",
                "Grain carts roll into the villages. The people cheer as gold pays the cost.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Food, 12),
                    Resource(KingdomResourceId.Gold, -8),
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, 8),
                }),
            Choice(
                "Protect the crown's reserve",
                "The gates remain shut. The court approves; hungry families do not.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Food, -6),
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, 5),
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, -8),
                }),
            cooldown: 2));

        defaultDeck.Events.Add(Event(
            "guild-charter",
            "The Guild's Petition",
            "[img=32x32]res://assets/icons/resources/gold.svg[/img]\n"
            + "[b]The merchants offer an immediate levy.[/b]\n"
            + "In exchange, they demand freedom from noble tolls.",
            7.0f,
            Choice(
                "Grant the charter",
                "Gold fills the royal coffers and guild banners rise above the market. The old houses take offense.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, 12),
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, -6),
                    Faction(FactionId.Nobility, FactionProperty.Power, -4),
                }),
            Choice(
                "Uphold the noble tolls",
                "The lords praise tradition. Several caravans quietly choose roads beyond your border.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, -5),
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, 7),
                    Faction(FactionId.Nobility, FactionProperty.Power, 5),
                }),
            cooldown: 2));

        SingleEvent marketTownFounded = Event(
            "market-town-founded",
            "A Market Town Takes Root",
            "[img=32x32]res://assets/icons/resources/gold.svg[/img]\n"
            + "[b]A crossroads settlement has grown into a chartered market town.[/b]\n"
            + "Its guildhall is already collecting tolls in the crown's name.",
            3.5f,
            Choice(
                "Enter the town in the royal ledger",
                "The new town is recognized. Its tolls now reach the royal ledger.",
                Array.Empty<EffectAbstract>()),
            cooldown: 4);
        marketTownFounded.MaximumAppearances = 3;
        marketTownFounded.OnDrawEffects.Add(Resource(KingdomResourceId.Gold, 4));
        defaultDeck.Events.Add(marketTownFounded);

        defaultDeck.Events.Add(Event(
            "noble-estates",
            "Disputed Noble Estates",
            "[img=32x32]res://assets/icons/factions/nobility.svg[/img]\n"
            + "[b]Two houses claim the same river estates.[/b] Each demands the crown settle the feud.",
            5.0f,
            Choice(
                "Confirm the royal seizure",
                "Royal agents take the estates. Gold fills the coffers, but the nobles remember the insult.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, 10),
                    Faction(FactionId.Nobility, FactionProperty.Power, -10),
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, -12),
                }),
            Choice(
                "Divide the lands",
                "The rival houses accept a narrow settlement and retain their local strength.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, 8),
                }),
            Choice(
                "Buy their peace",
                "Silver settles the claim, and both houses renew their obligations to the crown.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, -15),
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, 12),
                    Faction(FactionId.Nobility, FactionProperty.Power, 4),
                },
                conditions: new ConditionAbstract[]
                {
                    new ResourceCondition
                    {
                        ResourceId = KingdomResourceId.Gold,
                        Comparison = ComparisonOperator.GreaterThanOrEqual,
                        Value = 15,
                    },
                }),
            cooldown: 3));

        defaultDeck.Events.Add(Event(
            "monastery-scandal",
            "A Scandal at the Abbey",
            "[img=32x32]res://assets/icons/factions/church.svg[/img]\n"
            + "[b]Witnesses accuse an abbey of selling sacred offices.[/b] The bishops await your judgment.",
            5.0f,
            Choice(
                "Investigate the abbey",
                "The inquiry exposes the guilty clergy and restores confidence in the altar.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, -6),
                    Faction(FactionId.Church, FactionProperty.Loyalty, 10),
                }),
            Choice(
                "Close the monastery",
                "The crown takes its lands. Religious authority weakens, and the bishops denounce the decree.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, 12),
                    Faction(FactionId.Church, FactionProperty.Power, -10),
                    Faction(FactionId.Church, FactionProperty.Loyalty, -15),
                }),
            Choice(
                "Fund a public penance",
                "The abbey feeds the poor and rebuilds its reputation under royal supervision.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, -12),
                    Faction(FactionId.Church, FactionProperty.Loyalty, 14),
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, 5),
                },
                conditions: new ConditionAbstract[]
                {
                    new ResourceCondition
                    {
                        ResourceId = KingdomResourceId.Gold,
                        Comparison = ComparisonOperator.GreaterThanOrEqual,
                        Value = 12,
                    },
                }),
            cooldown: 3));

        defaultDeck.Events.Add(Event(
            "royal-road",
            "The Royal Road",
            "[img=32x32]res://assets/icons/factions/peasantry.svg[/img]\n"
            + "[b]Engineers propose a stone road through three farming districts.[/b] It would bind the realm, but demand labor.",
            4.0f,
            Choice(
                "Order compulsory labor",
                "The road rises quickly. Fields go untended and exhausted workers return home angry.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Peasantry, FactionProperty.Power, -8),
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, -12),
                }),
            Choice(
                "Pay the workers",
                "Paid crews complete the road while villages keep faith with the crown.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, -14),
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, 10),
                },
                conditions: new ConditionAbstract[]
                {
                    new ResourceCondition
                    {
                        ResourceId = KingdomResourceId.Gold,
                        Comparison = ComparisonOperator.GreaterThanOrEqual,
                        Value = 14,
                    },
                }),
            Choice(
                "Postpone the road",
                "The villages keep their hands for harvest, but the realm remains divided by mud and distance.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, 4),
                }),
            cooldown: 3));

        defaultDeck.Events.Add(Event(
            "royal-muster",
            "The Royal Muster",
            "[img=32x32]res://assets/icons/factions/military.svg[/img]\n"
            + "[b]The marshal asks to drill the realm's scattered garrisons.[/b] Readiness can be restored before a crisis arrives.",
            4.0f,
            Choice(
                "Fund new equipment",
                "Fresh weapons and trained officers strengthen the garrisons.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, -16),
                    Faction(FactionId.Military, FactionProperty.Power, 10),
                    Faction(FactionId.Military, FactionProperty.Loyalty, 6),
                },
                conditions: new ConditionAbstract[]
                {
                    new ResourceCondition
                    {
                        ResourceId = KingdomResourceId.Gold,
                        Comparison = ComparisonOperator.GreaterThanOrEqual,
                        Value = 16,
                    },
                }),
            Choice(
                "Call unpaid drills",
                "The men learn their formations, but resent the lost time and empty purses.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Military, FactionProperty.Power, 4),
                    Faction(FactionId.Military, FactionProperty.Loyalty, -7),
                }),
            Choice(
                "Keep the garrisons home",
                "The musters are cancelled. Readiness fades, though the gold remains untouched.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Military, FactionProperty.Power, -5),
                }),
            cooldown: 3));

        SingleEvent starvationBegins = Event(
            "starvation-begins",
            "The Last Sacks of Grain",
            "[img=32x32]res://assets/icons/decks/starvation.svg[/img]\n"
            + "Storehouse ledgers reveal a truth the court can no longer hide: the kingdom is starving.",
            2.0f,
            Choice(
                "Order strict rationing",
                "Ration seals appear on every market stall. Starvation now shapes every decision.",
                new EffectAbstract[]
                {
                    new DeckEffect { Operation = DeckOperation.Add, Deck = starvationDeck },
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, -5),
                }));
        starvationBegins.Conditions.Add(new ResourceCondition
        {
            ResourceId = KingdomResourceId.Food,
            Comparison = ComparisonOperator.LessThanOrEqual,
            Value = 20,
        });
        starvationBegins.Conditions.Add(new DeckCondition { DeckId = "starvation", MustBeActive = false });
        starvationBegins.WeightModifiers.Add(new ResourceWeightModifier
        {
            ResourceId = KingdomResourceId.Food,
            Comparison = ComparisonOperator.LessThanOrEqual,
            Value = 10,
            WeightChange = 100.0f,
        });
        defaultDeck.Events.Add(starvationBegins);

        SingleEvent borderInvasion = Event(
            "border-invasion",
            "Border Invasion",
            "[img=32x32]res://assets/icons/factions/military.svg[/img]\n"
            + "[b]Foreign riders have crossed the northern border.[/b]\n"
            + "Their duke demands silver [img=24x24]res://assets/icons/changes/negative.svg[/img], "
            + "or the villages will burn.",
            6.0f,
            Choice(
                "Attack the invaders",
                "The army rides north beneath the royal banner and leaves casualties behind. Peace gives way to war.",
                new EffectAbstract[]
                {
                    new DeckEffect
                    {
                        Operation = DeckOperation.Replace,
                        ReplacedOrRemovedDeckId = "peace",
                        Deck = warDeck,
                    },
                    Resource(KingdomResourceId.Food, -5),
                    Faction(FactionId.Military, FactionProperty.Loyalty, 8),
                    Faction(FactionId.Military, FactionProperty.Power, -8),
                },
                conditions: new ConditionAbstract[]
                {
                    new FactionCondition
                    {
                        FactionId = FactionId.Military,
                        Metric = FactionMetric.PowerBand,
                        Comparison = ComparisonOperator.GreaterThanOrEqual,
                        PowerBandValue = FactionPowerBand.Weak,
                    },
                }),
            Choice(
                "Accept their demands",
                "The riders take silver and hostages before turning back across the border.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, -8),
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, -6),
                    Faction(FactionId.Military, FactionProperty.Loyalty, -5),
                }),
            Choice(
                "Hire mercenaries",
                "Paid companies drive the invaders back, but their contracts drain the gold.",
                new EffectAbstract[]
                {
                    new DeckEffect
                    {
                        Operation = DeckOperation.Replace,
                        ReplacedOrRemovedDeckId = "peace",
                        Deck = warDeck,
                    },
                    Resource(KingdomResourceId.Gold, -25),
                    Faction(FactionId.Military, FactionProperty.Power, 6),
                },
                conditions: new ConditionAbstract[]
                {
                    new ResourceCondition
                    {
                        ResourceId = KingdomResourceId.Gold,
                        Comparison = ComparisonOperator.GreaterThanOrEqual,
                        Value = 25,
                    },
                }),
            cooldown: 3);
        peaceDeck.Events.Add(borderInvasion);

        peaceDeck.Events.Add(Event(
            "border-fort",
            "The Border Fort",
            "[img=32x32]res://assets/icons/factions/military.svg[/img]\n"
            + "[b]A ruined fort commands the only pass through the northern hills.[/b] The marshal asks for men and stone.",
            4.0f,
            Choice(
                "Garrison the fort",
                "A disciplined garrison retakes the walls. The pass is guarded without drawing the realm into war.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, -10),
                    Faction(FactionId.Military, FactionProperty.Loyalty, 6),
                },
                conditions: new ConditionAbstract[]
                {
                    new FactionCondition
                    {
                        FactionId = FactionId.Military,
                        Metric = FactionMetric.PowerBand,
                        Comparison = ComparisonOperator.GreaterThanOrEqual,
                        PowerBandValue = FactionPowerBand.Established,
                    },
                    new ResourceCondition
                    {
                        ResourceId = KingdomResourceId.Gold,
                        Comparison = ComparisonOperator.GreaterThanOrEqual,
                        Value = 10,
                    },
                }),
            Choice(
                "Lease it to a noble house",
                "A border lord takes the keys and expands his private retinue in the crown's name.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Nobility, FactionProperty.Power, 6),
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, 7),
                    Faction(FactionId.Military, FactionProperty.Loyalty, -4),
                }),
            Choice(
                "Leave the pass open",
                "The ruin stands empty. Traders pass freely, but raiders now test the frontier.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Military, FactionProperty.Loyalty, -6),
                }),
            cooldown: 3));

        warDeck.Events.Add(Event(
            "campaign-supplies",
            "The Cost of Campaign",
            "[img=32x32]res://assets/icons/decks/war.svg[/img]\n"
            + "The marshal warns that the army has three days of supplies. Someone must bear the burden.",
            8.0f,
            Choice(
                "Buy supplies at any price",
                "The army marches with full wagons while moneylenders count the remaining gold.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, -15),
                    Faction(FactionId.Military, FactionProperty.Loyalty, 7),
                }),
            Choice(
                "Requisition village stores",
                "The soldiers eat. The villages remember who emptied their barns.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Food, -12),
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, -12),
                    Faction(FactionId.Military, FactionProperty.Loyalty, 4),
                })));

        warDeck.Events.Add(Event(
            "bloody-battle",
            "A Bloody Battle",
            "[img=32x32]res://assets/icons/decks/war.svg[/img]\n"
            + "[b]The enemy has formed a shield wall across the river crossing.[/b] The marshal asks how much blood the crown will spend.",
            6.0f,
            Choice(
                "Order the assault",
                "The crossing is taken after brutal fighting. The army's victory costs seasoned soldiers.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Military, FactionProperty.Power, -15),
                    Faction(FactionId.Military, FactionProperty.Loyalty, 8),
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, -5),
                },
                conditions: new ConditionAbstract[]
                {
                    new FactionCondition
                    {
                        FactionId = FactionId.Military,
                        Metric = FactionMetric.PowerBand,
                        Comparison = ComparisonOperator.GreaterThanOrEqual,
                        PowerBandValue = FactionPowerBand.Established,
                    },
                }),
            Choice(
                "Outflank the crossing",
                "The army marches for days through marshland and finds a weaker ford. The campaign continues.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Food, -10),
                    Faction(FactionId.Military, FactionProperty.Loyalty, 3),
                }),
            Choice(
                "Withdraw to the hills",
                "The army saves its strength, but the enemy claims the crossing and the court hears of retreat.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Military, FactionProperty.Loyalty, -8),
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, -5),
                }),
            cooldown: 3));

        warDeck.Events.Add(Event(
            "peace-envoy",
            "An Envoy Under White Cloth",
            "[img=32x32]res://assets/icons/decks/peace.svg[/img]\n"
            + "The enemy offers to restore the old border if both crowns withdraw before winter.",
            5.0f,
            Choice(
                "Sign the peace",
                "The armies turn home. Some call it prudence; others whisper of surrender.",
                new EffectAbstract[]
                {
                    new DeckEffect
                    {
                        Operation = DeckOperation.Replace,
                        ReplacedOrRemovedDeckId = "war",
                        Deck = peaceDeck,
                    },
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, 6),
                    Faction(FactionId.Military, FactionProperty.Loyalty, -4),
                }),
            Choice(
                "Send the envoy away",
                "The war continues beneath approving cheers from the marshal's table.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Food, -7),
                    Faction(FactionId.Military, FactionProperty.Loyalty, 6),
                }),
            cooldown: 2));

        singleDeck.Events.Add(Event(
            "marriage-proposal",
            "A Marriage Proposal",
            "[img=32x32]res://assets/icons/factions/nobility.svg[/img]\n"
            + "[b]House Valmere offers a royal marriage.[/b]\n"
            + "Their ships, influence, and rivals await your answer.",
            5.0f,
            Choice(
                "Accept the union",
                "The betrothal is proclaimed from the cathedral steps.",
                new EffectAbstract[]
                {
                    new DeckEffect
                    {
                        Operation = DeckOperation.Replace,
                        ReplacedOrRemovedDeckId = "single",
                        Deck = marriedDeck,
                    },
                    Resource(KingdomResourceId.Gold, -10),
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, 8),
                },
                nextEvent: weddingFeast),
            Choice(
                "Decline with courtesy",
                "The proposal leaves unopened. Your independence impresses some and insults others.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, -5),
                }),
            cooldown: 4));

        SingleEvent childBorn = Event(
            "child-born",
            "A Child Is Born",
            "[img=32x32]res://assets/icons/decks/heir.svg[/img]\n"
            + "A royal child draws breath as bells ring across the capital. The line may continue beyond you.",
            6.0f,
            Choice(
                "Present the heir at court",
                "The nobles swear before the cradle. A successor now stands behind the throne.",
                new EffectAbstract[]
                {
                    new DeckEffect { Operation = DeckOperation.Add, Deck = heirDeck },
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, 10),
                }),
            Choice(
                "Keep the child from court",
                "The heir is protected, but rumors grow in the halls beyond the nursery.",
                new EffectAbstract[]
                {
                    new DeckEffect { Operation = DeckOperation.Add, Deck = heirDeck },
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, -4),
                }),
            cooldown: 3);
        childBorn.Conditions.Add(new DeckCondition { DeckId = "heir", MustBeActive = false });
        marriedDeck.Events.Add(childBorn);

        marriedDeck.Events.Add(Event(
            "household-accounts",
            "The Royal Household",
            "[img=32x32]res://assets/icons/decks/married.svg[/img]\n"
            + "Your consort asks whether the royal household should favor splendor or careful accounts this season.",
            4.0f,
            Choice(
                "Host a splendid court",
                "Poets praise the season while clerks calculate its cost.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, -10),
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, 5),
                }),
            Choice(
                "Keep a modest household",
                "The ledgers improve, though visiting nobles find little to celebrate.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Gold, 7),
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, -4),
                }),
            cooldown: 2));

        heirDeck.Events.Add(Event(
            "heir-lessons",
            "Lessons for the Heir",
            "[img=32x32]res://assets/icons/decks/heir.svg[/img]\n"
            + "The tutors disagree over which voice should shape the future ruler.",
            5.0f,
            Choice(
                "Send the heir to the chapel",
                "The bishops gain a diligent pupil and a reason to invest in the dynasty.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Church, FactionProperty.Loyalty, 8),
                    Faction(FactionId.Military, FactionProperty.Loyalty, -3),
                }),
            Choice(
                "Send the heir to the war room",
                "Maps and campaign journals replace sermons at the heir's desk.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Military, FactionProperty.Loyalty, 8),
                    Faction(FactionId.Church, FactionProperty.Loyalty, -3),
                }),
            cooldown: 3));

        starvationDeck.Events.Add(Event(
            "empty-markets",
            "Empty Market Stalls",
            "[img=32x32]res://assets/icons/decks/starvation.svg[/img]\n"
            + "The capital wakes to bare tables. Grain can still be found abroad, but only at a punishing price.",
            8.0f,
            Choice(
                "Purchase foreign grain",
                "Ships unload beneath armed guard. For now, the markets fill and starvation recedes.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Food, 22),
                    Resource(KingdomResourceId.Gold, -20),
                    new DeckEffect
                    {
                        Operation = DeckOperation.Remove,
                        ReplacedOrRemovedDeckId = "starvation",
                    },
                }),
            Choice(
                "Stretch the remaining flour",
                "Thin loaves postpone disaster, but hunger remains in every street.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Food, 6),
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, -7),
                })));

        starvationDeck.Events.Add(Event(
            "famine-labor",
            "Fields Without Hands",
            "[img=32x32]res://assets/icons/factions/peasantry.svg[/img]\n"
            + "[b]Famine has emptied whole hamlets.[/b] The remaining workers cannot tend every field before winter.",
            6.0f,
            Choice(
                "Release grain for seed",
                "Families sow what they can. The next harvest has a chance, though the royal stores run low.",
                new EffectAbstract[]
                {
                    Resource(KingdomResourceId.Food, -8),
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, 8),
                },
                conditions: new ConditionAbstract[]
                {
                    new ResourceCondition
                    {
                        ResourceId = KingdomResourceId.Food,
                        Comparison = ComparisonOperator.GreaterThanOrEqual,
                        Value = 8,
                    },
                }),
            Choice(
                "Draft the able-bodied",
                "Royal work gangs gather the harvest, but weakened villages lose more of their hands.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Peasantry, FactionProperty.Power, -12),
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, -12),
                    Resource(KingdomResourceId.Food, 6),
                }),
            Choice(
                "Ask the monasteries for relief",
                "Church granaries open to the hungry, and the clergy gain standing among the villages.",
                new EffectAbstract[]
                {
                    Faction(FactionId.Church, FactionProperty.Power, 5),
                    Faction(FactionId.Church, FactionProperty.Loyalty, 7),
                    Faction(FactionId.Peasantry, FactionProperty.Loyalty, 5),
                },
                conditions: new ConditionAbstract[]
                {
                    new FactionCondition
                    {
                        FactionId = FactionId.Church,
                        Metric = FactionMetric.PowerBand,
                        Comparison = ComparisonOperator.GreaterThanOrEqual,
                        PowerBandValue = FactionPowerBand.Weak,
                    },
                }),
            cooldown: 3));

        SingleEvent breadRiot = Event(
            "bread-riot-death",
            "The Castle Gates Break",
            "[img=32x32]res://assets/icons/factions/peasantry.svg[/img]\n"
            + "Starving crowds overwhelm the guard. The crown falls in the smoke of the great hall.",
            1.0f,
            Choice(
                "Continue as the heir",
                "The ruler is dead, but the bloodline escapes through the eastern gate.",
                new EffectAbstract[]
                {
                    new SuccessionEffect
                    {
                        RulerSpecificDeckIds = new[] { "married" },
                        NewRelationshipDeck = singleDeck,
                        IntroductionEvent = successionIntroduction,
                    },
                    Faction(FactionId.Nobility, FactionProperty.Loyalty, 10),
                },
                conditions: new ConditionAbstract[]
                {
                    new DeckCondition { DeckId = "heir", MustBeActive = true },
                }),
            Choice(
                "The dynasty ends",
                "No recognized heir survives to claim the crown.",
                new EffectAbstract[]
                {
                    new GameOverEffect
                    {
                        Cause = GameOverCause.NoHeir,
                        Reason = "The ruler died without an heir. The dynasty has ended.",
                    },
                },
                conditions: new ConditionAbstract[]
                {
                    new DeckCondition { DeckId = "heir", MustBeActive = false },
                }),
            cooldown: 3);
        breadRiot.Conditions.Add(new ResourceCondition
        {
            ResourceId = KingdomResourceId.Food,
            Comparison = ComparisonOperator.LessThanOrEqual,
            Value = 0,
        });
        breadRiot.Conditions.Add(new FactionCondition
        {
            FactionId = FactionId.Peasantry,
            Metric = FactionMetric.Influence,
            Comparison = ComparisonOperator.LessThan,
            Value = -1000,
        });
        breadRiot.WeightModifiers.Add(new ResourceWeightModifier
        {
            ResourceId = KingdomResourceId.Food,
            Comparison = ComparisonOperator.LessThanOrEqual,
            Value = 0,
            WeightChange = 500.0f,
        });
        breadRiot.WeightModifiers.Add(new FactionWeightModifier
        {
            FactionId = FactionId.Peasantry,
            Metric = FactionMetric.Influence,
            Comparison = ComparisonOperator.LessThan,
            Value = -2000,
            WeightChange = 200.0f,
        });
        starvationDeck.Events.Add(breadRiot);

        return new ContentCatalog(
            new[]
            {
                defaultDeck,
                peaceDeck,
                warDeck,
                singleDeck,
                marriedDeck,
                heirDeck,
                starvationDeck,
            },
            new EventAbstract[] { successionIntroduction, weddingFeast },
            new[] { "default", "peace", "single" });
    }

    public static KingdomState CreateInitialState() => CreateCatalog().CreateInitialState();

    private static DeckResource Deck(
        string id,
        string displayName,
        float weight,
        params string[] suppressedDeckIds)
    {
        return new DeckResource
        {
            Id = id,
            DisplayName = displayName,
            Icon = GD.Load<Texture2D>($"res://assets/icons/decks/{id}.svg"),
            BaseWeight = weight,
            SuppressedDeckIds = suppressedDeckIds,
        };
    }

    private static SingleEvent Event(
        string id,
        string title,
        string description,
        float weight,
        EventChoice firstChoice,
        EventChoice? secondChoice = null,
        EventChoice? thirdChoice = null,
        int cooldown = 0)
    {
        SingleEvent eventResource = new()
        {
            Id = id,
            Title = title,
            Description = description,
            BaseWeight = weight,
            Cooldown = cooldown,
        };

        eventResource.Choices.Add(firstChoice);
        if (secondChoice is not null)
        {
            eventResource.Choices.Add(secondChoice);
        }

        if (thirdChoice is not null)
        {
            eventResource.Choices.Add(thirdChoice);
        }

        return eventResource;
    }

    private static EventChoice Choice(
        string previewText,
        string resultText,
        IEnumerable<EffectAbstract> effects,
        IEnumerable<ConditionAbstract>? conditions = null,
        EventAbstract? nextEvent = null)
    {
        EventChoice choice = new()
        {
            PreviewText = previewText,
            ResultText = resultText,
            NextEvent = nextEvent,
        };

        foreach (EffectAbstract effect in effects)
        {
            choice.Effects.Add(effect);
        }

        if (conditions is not null)
        {
            foreach (ConditionAbstract condition in conditions)
            {
                choice.Conditions.Add(condition);
            }
        }

        return choice;
    }

    private static ResourceEffect Resource(KingdomResourceId resourceId, int amount)
    {
        return new ResourceEffect
        {
            ResourceId = resourceId,
            Operation = ValueOperation.Add,
            Value = amount,
        };
    }

    private static FactionEffect Faction(
        FactionId factionId,
        FactionProperty property,
        int amount)
    {
        return new FactionEffect
        {
            FactionId = factionId,
            Property = property,
            Operation = ValueOperation.Add,
            Value = amount,
        };
    }
}
