using Godot;
using MedievalCardGame.Data;
using MedievalCardGame.Data.Conditions;
using MedievalCardGame.Domain;

namespace MedievalCardGame.UI;

public partial class ChoiceConditionView : HBoxContainer
{
    public const float RailWidth = 38.0f;
    private const float GlyphSize = 18.0f;
    private const string PositivePath = "res://assets/icons/changes/positive.svg";
    private const string NegativePath = "res://assets/icons/changes/negative.svg";
    private const string NeutralPath = "res://assets/icons/changes/neutral.svg";

    public int RequirementCount => GetChildCount();

    public static ChoiceConditionView Create(
        EventChoice choice,
        Func<string, DeckResource?> resolveDeck)
    {
        ChoiceConditionView view = new()
        {
            Name = "ChoiceConditions",
            CustomMinimumSize = new Vector2(RailWidth, 0.0f),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        view.AddThemeConstantOverride("separation", 2);

        foreach (ConditionAbstract condition in choice.Conditions)
        {
            view.AddChild(CreateRequirement(condition, resolveDeck));
        }

        return view;
    }

    private static VBoxContainer CreateRequirement(
        ConditionAbstract condition,
        Func<string, DeckResource?> resolveDeck)
    {
        (Texture2D? identity, Texture2D? reason, string description) = condition switch
        {
            FactionCondition faction => DescribeFactionCondition(faction),
            ResourceCondition resource => DescribeResourceCondition(resource),
            DeckCondition deck => DescribeDeckCondition(deck, resolveDeck(deck.DeckId)),
            _ => (null, LoadTexture(NeutralPath), "Additional requirement met"),
        };

        VBoxContainer column = new()
        {
            CustomMinimumSize = new Vector2(GlyphSize, GlyphSize * 2.0f + 2.0f),
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Stop,
            TooltipText = description,
        };
        column.AddThemeConstantOverride("separation", 2);
        column.AddChild(CreateGlyph(identity));
        column.AddChild(CreateGlyph(reason));
        return column;
    }

    private static (Texture2D? Identity, Texture2D? Reason, string Description)
        DescribeFactionCondition(FactionCondition condition)
    {
        Texture2D? identity = LoadTexture(HudAssets.GetFactionIconPath(condition.FactionId));
        return condition.Metric switch
        {
            FactionMetric.PowerBand => (
                identity,
                LoadTexture(GetComparisonIconPath(condition.Comparison)),
                $"{condition.FactionId} Power: {DescribeComparison(
                    condition.Comparison,
                    condition.PowerBandValue.ToString())}"),
            FactionMetric.LoyaltyBand => (
                identity,
                LoadTexture(HudAssets.GetLoyaltyIconPath((int)condition.LoyaltyBandValue)),
                $"{condition.FactionId} Loyalty: {DescribeComparison(
                    condition.Comparison,
                    condition.LoyaltyBandValue.ToString())}"),
            _ => (
                identity,
                LoadTexture(GetComparisonIconPath(condition.Comparison)),
                $"{condition.FactionId} {condition.Metric} requirement met"),
        };
    }

    private static (Texture2D? Identity, Texture2D? Reason, string Description)
        DescribeResourceCondition(ResourceCondition condition)
    {
        return (
            LoadTexture(HudAssets.GetResourceIconPath(condition.ResourceId)),
            LoadTexture(GetComparisonIconPath(condition.Comparison)),
            $"{condition.ResourceId}: {DescribeComparison(
                condition.Comparison,
                condition.BandValue.ToString())}");
    }

    private static (Texture2D? Identity, Texture2D? Reason, string Description)
        DescribeDeckCondition(DeckCondition condition, DeckResource? deck)
    {
        string deckName = deck?.DisplayName ?? condition.DeckId;
        return (
            deck?.Icon,
            LoadTexture(condition.MustBeActive ? PositivePath : NegativePath),
            condition.MustBeActive ? $"{deckName} is active" : $"{deckName} is inactive");
    }

    private static TextureRect CreateGlyph(Texture2D? texture)
    {
        return new TextureRect
        {
            Texture = texture,
            CustomMinimumSize = Vector2.One * GlyphSize,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
    }

    private static string GetComparisonIconPath(ComparisonOperator comparison)
    {
        return comparison switch
        {
            ComparisonOperator.LessThan or ComparisonOperator.LessThanOrEqual => NegativePath,
            ComparisonOperator.GreaterThan or ComparisonOperator.GreaterThanOrEqual => PositivePath,
            _ => NeutralPath,
        };
    }

    private static string DescribeComparison(ComparisonOperator comparison, string target)
    {
        return comparison switch
        {
            ComparisonOperator.LessThan => $"below {target}",
            ComparisonOperator.LessThanOrEqual => $"{target} or lower",
            ComparisonOperator.Equal => target,
            ComparisonOperator.NotEqual => $"not {target}",
            ComparisonOperator.GreaterThanOrEqual => $"{target} or better",
            ComparisonOperator.GreaterThan => $"above {target}",
            _ => target,
        };
    }

    private static Texture2D? LoadTexture(string path)
    {
        return string.IsNullOrWhiteSpace(path) ? null : GD.Load<Texture2D>(path);
    }
}
