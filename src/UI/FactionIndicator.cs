using Godot;

namespace MedievalCardGame.UI;

public partial class FactionIndicator : Control
{
    public const int LoyaltyBlockCount = 5;

    private const float BaseIconSize = 40.0f;
    private const float MinimumIconScale = 0.5f;
    private const float MaximumIconScale = 2.0f;
    private const float StrengthMidpoint = 50.0f;
    private const float StrengthResponseScale = 50.0f;
    private const float LoyaltyRingRadius = 49.0f;
    private const float LoyaltyArcLength = Mathf.Pi * 1.5f;
    private const float LoyaltyArcStart = Mathf.Pi * 0.75f;
    private const float LoyaltyBlockGap = 0.08f;

    private Texture2D? _iconTexture;
    private Texture2D? _strengthConsequenceTexture;
    private Texture2D? _loyaltyConsequenceTexture;
    private string _displayName = string.Empty;
    private string _consequenceText = string.Empty;
    private Color _accentColor = Colors.White;
    private int _strength = 50;
    private int _loyalty;
    private int? _projectedLoyalty;
    private bool _hovered;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(122.0f, 116.0f);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Stop;
        MouseEntered += OnMouseEntered;
        MouseExited += OnMouseExited;
        UpdateTooltip();
    }

    public override void _Draw()
    {
        Vector2 center = Size / 2.0f;
        float iconScale = CalculateStrengthScale(_strength);
        float iconSize = BaseIconSize * iconScale;
        int loyaltyLevel = CalculateLoyaltyLevel(_loyalty);
        Color loyaltyColor = GetLoyaltyColor(loyaltyLevel);

        DrawCircle(
            center,
            LoyaltyRingRadius + 8.0f,
            WithAlpha(_accentColor, _hovered ? 0.18f : 0.09f));
        DrawCircle(
            center,
            LoyaltyRingRadius + 2.0f,
            new Color(0.025f, 0.02f, 0.018f, 0.86f));
        for (int index = 0; index < LoyaltyBlockCount; index++)
        {
            DrawLoyaltyBlock(
                center,
                LoyaltyRingRadius,
                index,
                new Color(0.28f, 0.24f, 0.21f, 0.75f),
                5.0f);
            if (index <= loyaltyLevel)
            {
                DrawLoyaltyBlock(center, LoyaltyRingRadius, index, loyaltyColor, 7.0f);
            }
        }

        DrawLoyaltyConsequencePreview(center, LoyaltyRingRadius, loyaltyLevel);

        if (_iconTexture is not null)
        {
            Rect2 iconRect = new(center - Vector2.One * iconSize / 2.0f, Vector2.One * iconSize);
            DrawTextureRect(_iconTexture, iconRect, tile: false);
        }

        DrawStrengthConsequencePreview();
        DrawLoyaltyConsequenceGlyph();
    }

    public void Configure(string displayName, Texture2D? iconTexture, Color accentColor)
    {
        _displayName = displayName;
        _iconTexture = iconTexture;
        _accentColor = accentColor;
        UpdateTooltip();
        QueueRedraw();
    }

    public void SetState(int strength, int loyalty)
    {
        _strength = strength;
        _loyalty = loyalty;
        UpdateTooltip();
        QueueRedraw();
    }

    public void SetConsequencePreview(
        Texture2D? strengthTexture,
        Texture2D? loyaltyTexture,
        int? projectedLoyalty,
        string description)
    {
        _strengthConsequenceTexture = strengthTexture;
        _loyaltyConsequenceTexture = loyaltyTexture;
        _projectedLoyalty = projectedLoyalty;
        _consequenceText = description;
        UpdateTooltip();
        QueueRedraw();
    }

    public static float CalculateStrengthScale(int strength)
    {
        float ratio = SigmoidRatio(strength, StrengthMidpoint, StrengthResponseScale);
        return Mathf.Lerp(MinimumIconScale, MaximumIconScale, ratio);
    }

    public static int CalculateLoyaltyLevel(int loyalty)
    {
        return loyalty switch
        {
            < -60 => 0,
            < -20 => 1,
            < 20 => 2,
            < 60 => 3,
            _ => 4,
        };
    }

    public static int CalculateLoyaltyLevelChange(int currentLoyalty, int projectedLoyalty)
    {
        return CalculateLoyaltyLevel(projectedLoyalty) - CalculateLoyaltyLevel(currentLoyalty);
    }

    private void OnMouseEntered()
    {
        _hovered = true;
        QueueRedraw();
    }

    private void OnMouseExited()
    {
        _hovered = false;
        QueueRedraw();
    }

    private void UpdateTooltip()
    {
        string consequence = string.IsNullOrWhiteSpace(_consequenceText)
            ? string.Empty
            : $"\n{_consequenceText}";
        TooltipText = $"{_displayName}\nStrength: {GetStrengthBand(_strength)}"
            + $"\nLoyalty: {GetLoyaltyBand(CalculateLoyaltyLevel(_loyalty))}{consequence}";
    }

    private void DrawLoyaltyConsequencePreview(
        Vector2 center,
        float ringRadius,
        int currentLevel)
    {
        if (!_projectedLoyalty.HasValue)
        {
            return;
        }

        int levelChange = CalculateLoyaltyLevelChange(_loyalty, _projectedLoyalty.Value);
        if (levelChange == 0)
        {
            return;
        }

        int projectedLevel = currentLevel + levelChange;
        bool increasing = levelChange > 0;
        Color previewColor = increasing
            ? WithAlpha(GetLoyaltyColor(projectedLevel), 0.65f)
            : new Color(0.84f, 0.25f, 0.22f, 0.68f);
        int firstChangedLevel = Mathf.Min(currentLevel, projectedLevel) + 1;
        int lastChangedLevel = Mathf.Max(currentLevel, projectedLevel);
        for (int index = firstChangedLevel; index <= lastChangedLevel; index++)
        {
            DrawLoyaltyBlock(center, ringRadius, index, previewColor, 10.0f);
        }
    }

    private void DrawStrengthConsequencePreview()
    {
        if (_strengthConsequenceTexture is null)
        {
            return;
        }

        const float iconSize = 30.0f;
        Vector2 center = new(Size.X - 19.0f, 19.0f);
        DrawCircle(center, 18.0f, new Color(0.035f, 0.027f, 0.024f, 0.96f));
        DrawTextureRect(
            _strengthConsequenceTexture,
            new Rect2(center - Vector2.One * iconSize / 2.0f, Vector2.One * iconSize),
            tile: false);
    }

    private void DrawLoyaltyConsequenceGlyph()
    {
        if (_loyaltyConsequenceTexture is null)
        {
            return;
        }

        const float iconSize = 26.0f;
        Vector2 center = new(Size.X - 19.0f, Size.Y - 19.0f);
        DrawCircle(center, 16.0f, new Color(0.035f, 0.027f, 0.024f, 0.96f));
        DrawTextureRect(
            _loyaltyConsequenceTexture,
            new Rect2(center - Vector2.One * iconSize / 2.0f, Vector2.One * iconSize),
            tile: false);
    }

    private void DrawLoyaltyBlock(
        Vector2 center,
        float ringRadius,
        int index,
        Color color,
        float width)
    {
        float blockLength = (LoyaltyArcLength - LoyaltyBlockGap * (LoyaltyBlockCount - 1))
            / LoyaltyBlockCount;
        float blockStart = LoyaltyArcStart + index * (blockLength + LoyaltyBlockGap);
        DrawArc(
            center,
            ringRadius,
            blockStart,
            blockStart + blockLength,
            12,
            color,
            width,
            true);
    }

    private static float SigmoidRatio(float value, float midpoint, float responseScale)
    {
        return 0.5f + 0.5f * Mathf.Tanh((value - midpoint) / responseScale);
    }

    private static string GetStrengthBand(int strength)
    {
        return strength switch
        {
            < 20 => "Frail",
            < 40 => "Weak",
            < 60 => "Established",
            < 80 => "Strong",
            _ => "Dominant",
        };
    }

    private static string GetLoyaltyBand(int loyaltyLevel)
    {
        return loyaltyLevel switch
        {
            0 => "Hostile",
            1 => "Opposed",
            2 => "Uncertain",
            3 => "Supportive",
            _ => "Devoted",
        };
    }

    private static Color GetLoyaltyColor(int loyaltyLevel)
    {
        Color hostile = new("c84d4a");
        Color uncertain = new("c89b52");
        Color devoted = new("68ad78");
        float loyaltyRatio = loyaltyLevel / (float)(LoyaltyBlockCount - 1);
        return loyaltyRatio < 0.5f
            ? hostile.Lerp(uncertain, loyaltyRatio * 2.0f)
            : uncertain.Lerp(devoted, (loyaltyRatio - 0.5f) * 2.0f);
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        return new Color(color.R, color.G, color.B, alpha);
    }
}
