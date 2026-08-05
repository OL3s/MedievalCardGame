using Godot;

namespace MedievalCardGame.UI;

public partial class FactionIndicator : Control
{
    private const float BaseIconSize = 40.0f;
    private const float MinimumIconScale = 0.5f;
    private const float MaximumIconScale = 2.0f;
    private const float StrengthMidpoint = 50.0f;
    private const float StrengthResponseScale = 50.0f;
    private const float LoyaltyResponseScale = 100.0f;
    private const float LoyaltyRingRadius = 49.0f;
    private const float LoyaltyArcLength = Mathf.Pi * 1.5f;
    private const float LoyaltyArcStart = Mathf.Pi * 0.75f;

    private Texture2D? _iconTexture;
    private Texture2D? _strengthConsequenceTexture;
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
        float loyaltyRatio = CalculateLoyaltyRatio(_loyalty);
        Color loyaltyColor = GetLoyaltyColor(loyaltyRatio);

        DrawCircle(
            center,
            LoyaltyRingRadius + 8.0f,
            WithAlpha(_accentColor, _hovered ? 0.18f : 0.09f));
        DrawCircle(
            center,
            LoyaltyRingRadius + 2.0f,
            new Color(0.025f, 0.02f, 0.018f, 0.86f));
        DrawArc(
            center,
            LoyaltyRingRadius,
            LoyaltyArcStart,
            LoyaltyArcStart + LoyaltyArcLength,
            48,
            new Color(0.28f, 0.24f, 0.21f, 0.75f),
            5.0f,
            true);

        if (loyaltyRatio > 0.0f)
        {
            float loyaltyArcEnd = LoyaltyArcStart + LoyaltyArcLength * loyaltyRatio;
            DrawArc(
                center,
                LoyaltyRingRadius,
                LoyaltyArcStart,
                loyaltyArcEnd,
                48,
                loyaltyColor,
                6.0f,
                true);
            DrawCircle(
                center + Vector2.FromAngle(loyaltyArcEnd) * LoyaltyRingRadius,
                3.5f,
                loyaltyColor);
        }

        DrawLoyaltyConsequencePreview(center, LoyaltyRingRadius, loyaltyRatio);

        if (_iconTexture is not null)
        {
            Rect2 iconRect = new(center - Vector2.One * iconSize / 2.0f, Vector2.One * iconSize);
            DrawTextureRect(_iconTexture, iconRect, tile: false);
        }

        DrawStrengthConsequencePreview();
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
        int? projectedLoyalty,
        string description)
    {
        _strengthConsequenceTexture = strengthTexture;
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

    public static float CalculateLoyaltyRatio(int loyalty)
    {
        return SigmoidRatio(loyalty, 0.0f, LoyaltyResponseScale);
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
            + $"\nLoyalty: {GetLoyaltyBand(_loyalty)}{consequence}";
    }

    private void DrawLoyaltyConsequencePreview(
        Vector2 center,
        float ringRadius,
        float currentRatio)
    {
        if (!_projectedLoyalty.HasValue)
        {
            return;
        }

        float projectedRatio = CalculateLoyaltyRatio(_projectedLoyalty.Value);
        if (Mathf.IsEqualApprox(currentRatio, projectedRatio))
        {
            return;
        }

        bool increasing = projectedRatio > currentRatio;
        float currentEnd = LoyaltyArcStart + LoyaltyArcLength * currentRatio;
        float projectedEnd = LoyaltyArcStart + LoyaltyArcLength * projectedRatio;
        float segmentStart = Mathf.Min(currentEnd, projectedEnd);
        float segmentEnd = Mathf.Max(currentEnd, projectedEnd);
        Color previewColor = increasing
            ? WithAlpha(GetLoyaltyColor(projectedRatio), 0.62f)
            : new Color(0.84f, 0.25f, 0.22f, 0.68f);

        DrawArc(
            center,
            ringRadius,
            segmentStart,
            segmentEnd,
            24,
            previewColor,
            10.0f,
            true);
        DrawCircle(
            center + Vector2.FromAngle(projectedEnd) * ringRadius,
            4.5f,
            previewColor);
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

    private static string GetLoyaltyBand(int loyalty)
    {
        return loyalty switch
        {
            < -60 => "Hostile",
            < -20 => "Opposed",
            < 20 => "Uncertain",
            < 60 => "Supportive",
            _ => "Devoted",
        };
    }

    private static Color GetLoyaltyColor(float loyaltyRatio)
    {
        Color hostile = new("c84d4a");
        Color uncertain = new("c89b52");
        Color devoted = new("68ad78");
        return loyaltyRatio < 0.5f
            ? hostile.Lerp(uncertain, loyaltyRatio * 2.0f)
            : uncertain.Lerp(devoted, (loyaltyRatio - 0.5f) * 2.0f);
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        return new Color(color.R, color.G, color.B, alpha);
    }
}
