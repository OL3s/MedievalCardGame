using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.UI;

public static class HudAssets
{
    private static readonly string[] LoyaltyNames =
    {
        "Hostile",
        "Opposed",
        "Uncertain",
        "Supportive",
        "Devoted",
    };

    private static readonly string[] LoyaltyPaths =
    {
        "res://assets/icons/loyalty/really-negative.svg",
        "res://assets/icons/loyalty/negative.svg",
        "res://assets/icons/loyalty/neutral.svg",
        "res://assets/icons/loyalty/positive.svg",
        "res://assets/icons/loyalty/really-positive.svg",
    };

    public static int LoyaltyStateCount => LoyaltyPaths.Length;

    public static string GetFactionIconPath(FactionId factionId)
    {
        return factionId switch
        {
            FactionId.Military => "res://assets/icons/factions/military.svg",
            FactionId.Nobility => "res://assets/icons/factions/nobility.svg",
            FactionId.Church => "res://assets/icons/factions/church.svg",
            FactionId.Peasantry => "res://assets/icons/factions/peasantry.svg",
            _ => string.Empty,
        };
    }

    public static Color GetFactionColor(FactionId factionId)
    {
        return factionId switch
        {
            FactionId.Military => new Color("b65a4a"),
            FactionId.Nobility => new Color("9d78b5"),
            FactionId.Church => new Color("d1b56d"),
            FactionId.Peasantry => new Color("7fa260"),
            _ => Colors.White,
        };
    }

    public static string GetResourceSheetPath(KingdomResourceId resourceId)
    {
        return resourceId switch
        {
            KingdomResourceId.Food => "res://assets/sprites/resources/food_sheet.svg",
            KingdomResourceId.Treasury => "res://assets/sprites/resources/treasury_sheet.svg",
            _ => string.Empty,
        };
    }

    public static string GetResourceIconPath(KingdomResourceId resourceId)
    {
        return resourceId switch
        {
            KingdomResourceId.Food => "res://assets/icons/resources/food.svg",
            KingdomResourceId.Treasury => "res://assets/icons/resources/treasury.svg",
            _ => string.Empty,
        };
    }

    public static Color GetResourceColor(KingdomResourceId resourceId)
    {
        return resourceId switch
        {
            KingdomResourceId.Food => new Color("8ea65b"),
            KingdomResourceId.Treasury => new Color("d5aa4e"),
            _ => Colors.White,
        };
    }

    public static string GetLoyaltyName(int level)
    {
        return LoyaltyNames[Mathf.Clamp(level, 0, LoyaltyNames.Length - 1)];
    }

    public static string GetLoyaltyIconPath(int level)
    {
        return LoyaltyPaths[Mathf.Clamp(level, 0, LoyaltyPaths.Length - 1)];
    }
}
