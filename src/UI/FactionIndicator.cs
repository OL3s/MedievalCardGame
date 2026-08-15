using Godot;
using MedievalCardGame.Application;
using MedievalCardGame.Domain;

namespace MedievalCardGame.UI;

public partial class FactionIndicator : ConsequenceIndicator
{
    public const int StrengthSegmentCount = 4;
    public const float MinimumWidth = 116.0f;
    public const float CompactHeight = 116.0f;
    public const float NamedHeight = 136.0f;

    private const float IconSize = 50.0f;
    private const float RingCenterY = 58.0f;
    private const float RingRadius = 45.0f;
    private static readonly Color LabelColor = new("d8c8a0");

    private Texture2D? _iconTexture;
    private IReadOnlyList<Texture2D?> _loyaltyTextures = Array.Empty<Texture2D?>();
    private int? _loyaltyConsequenceDelta;
    private Label? _nameLabel;
    private string _displayName = string.Empty;
    private string _consequenceText = string.Empty;
    private Color _accentColor = Colors.White;
    private int _strength = 50;
    private int _loyalty = KingdomState.NeutralFactionLoyalty;
    private int? _strengthConsequenceDelta;
    private int? _projectedStrength;
    private int? _projectedLoyalty;
    private bool _showName;
    private bool _hovered;

    public override void _Ready()
    {
        _showName = GameSettings.ShowIndicatorNames;
        CustomMinimumSize = new Vector2(MinimumWidth, _showName ? NamedHeight : CompactHeight);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Stop;
        MouseEntered += OnMouseEntered;
        MouseExited += OnMouseExited;
        CreateNameLabel();
        UpdateTooltip();
    }

    public override void _Draw()
    {
        Vector2 center = new(Size.X / 2.0f, _showName ? RingCenterY : Size.Y / 2.0f);
        int strengthLevel = CalculateStrengthLevel(_strength);
        Color factionColor = GetDisplayColor();

        DrawCircle(
            center,
            RingRadius + 8.0f,
            WithAlpha(_accentColor, _hovered ? 0.18f : 0.09f));
        DrawCircle(
            center,
            RingRadius + 2.0f,
            new Color(0.025f, 0.02f, 0.018f, 0.86f));
        for (int index = 0; index < StrengthSegmentCount; index++)
        {
            DrawRingSegment(
                center,
                RingRadius,
                index,
                WithAlpha(factionColor, 0.24f),
                5.0f);
            if (index < strengthLevel)
            {
                DrawRingSegment(center, RingRadius, index, factionColor, 7.0f);
            }
        }

        DrawOverflow(center, RingRadius, StrengthSegmentCount, _strength, 8.0f, 1.0f);

        DrawStrengthConsequencePreview(center, RingRadius);

        if (_iconTexture is not null)
        {
            Rect2 iconRect = new(center - Vector2.One * IconSize / 2.0f, Vector2.One * IconSize);
            DrawTextureRect(_iconTexture, iconRect, tile: false);
        }

        DrawLoyaltyExpression(center);
    }

    public void Configure(
        string displayName,
        Texture2D? iconTexture,
        Color accentColor,
        IReadOnlyList<Texture2D?> loyaltyTextures)
    {
        _displayName = displayName;
        _iconTexture = iconTexture;
        _accentColor = accentColor;
        _loyaltyTextures = loyaltyTextures;
        UpdateNameLabel();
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
        int? strengthDelta,
        int? loyaltyDelta,
        string description,
        int? projectedStrength = null,
        int? projectedLoyalty = null)
    {
        _strengthConsequenceDelta = strengthDelta;
        _loyaltyConsequenceDelta = loyaltyDelta;
        _projectedStrength = projectedStrength;
        _projectedLoyalty = projectedLoyalty;
        _consequenceText = description;
        SetConsequenceActive(
            strengthDelta.GetValueOrDefault() != 0
            || loyaltyDelta.GetValueOrDefault() != 0);
        UpdateTooltip();
        QueueRedraw();
    }

    public static int CalculateStrengthLevel(int strength)
    {
        return (int)FactionBands.GetPowerBand(strength);
    }

    public static int CalculateLoyaltyLevel(int loyalty)
    {
        return (int)FactionBands.GetLoyaltyBand(loyalty);
    }

    public static int CalculateStrengthPreviewSegment(int strength, int delta)
    {
        int currentLevel = CalculateStrengthLevel(strength);
        return delta switch
        {
            > 0 => Mathf.Min(currentLevel, StrengthSegmentCount - 1),
            < 0 => Mathf.Max(currentLevel - 1, 0),
            _ => Mathf.Clamp(currentLevel, 0, StrengthSegmentCount - 1),
        };
    }

    public static float CalculateStrengthPreviewAlpha(int delta)
    {
        return CalculateConsequenceAlpha(delta);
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

    private void CreateNameLabel()
    {
        _nameLabel = new Label
        {
            Name = "FactionNameLabel",
            AnchorRight = 1.0f,
            OffsetTop = 113.0f,
            OffsetBottom = 135.0f,
            MouseFilter = MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _nameLabel.AddThemeFontSizeOverride("font_size", 13);
        AddChild(_nameLabel);
        UpdateNameLabel();
    }

    private void UpdateNameLabel()
    {
        if (_nameLabel is null)
        {
            return;
        }

        _nameLabel.Text = _displayName.ToUpperInvariant();
        _nameLabel.Visible = _showName;
        _nameLabel.AddThemeColorOverride(
            "font_color",
            GetDisplayColor());
    }

    private void UpdateTooltip()
    {
        string consequence = string.IsNullOrWhiteSpace(_consequenceText)
            ? string.Empty
            : $"\n{_consequenceText}";
        string strengthOverflow = _strength switch
        {
            < KingdomState.MinimumNormalFactionPower => " (Debt)",
            > KingdomState.MaximumNormalFactionPower => " (Overcharged)",
            _ => string.Empty,
        };
        string loyaltyOverflow = _loyalty switch
        {
            < KingdomState.MinimumNormalFactionLoyalty => " (Debt)",
            > KingdomState.MaximumNormalFactionLoyalty => " (Overcharged)",
            _ => string.Empty,
        };
        TooltipText = $"{_displayName}\nStrength: {FactionBands.GetPowerBand(_strength)}{strengthOverflow}"
            + $"\nLoyalty: {FactionBands.GetLoyaltyBand(_loyalty)}{loyaltyOverflow}{consequence}";
    }

    private void DrawStrengthConsequencePreview(Vector2 center, float ringRadius)
    {
        if (!_strengthConsequenceDelta.HasValue || _strengthConsequenceDelta.Value == 0)
        {
            return;
        }

        int delta = _strengthConsequenceDelta.Value;
        long projectedStrength = _projectedStrength ?? (long)_strength + delta;
        bool increasing = delta > 0;
        int previewSegment = CalculateStrengthPreviewSegment(_strength, delta);
        float alpha = CalculateStrengthPreviewAlpha(delta);
        float segmentFraction = CalculateConsequenceFraction(delta);
        int currentLevel = CalculateStrengthLevel(_strength);
        bool atEndpoint = (increasing && currentLevel == StrengthSegmentCount)
            || (!increasing && currentLevel == 0);
        Color previewColor = increasing
            ? WithAlpha(GainPreviewColor, alpha)
            : WithAlpha(LossPreviewColor, alpha);
        DrawRingSegmentFraction(
            center,
            ringRadius,
            previewSegment,
            previewColor,
            11.0f,
            segmentFraction,
            atEndpoint ? !increasing : increasing);

        if (projectedStrength is < KingdomState.MinimumNormalFactionPower
            or > KingdomState.MaximumNormalFactionPower)
        {
            DrawOverflow(
                center,
                ringRadius,
                StrengthSegmentCount,
                projectedStrength,
                11.0f,
                Mathf.Max(alpha, 0.72f));
        }
    }

    private void DrawLoyaltyExpression(Vector2 indicatorCenter)
    {
        int loyaltyLevel = CalculateLoyaltyLevel(_loyalty);
        Texture2D? texture = loyaltyLevel < _loyaltyTextures.Count
            ? _loyaltyTextures[loyaltyLevel]
            : null;
        if (texture is null)
        {
            return;
        }

        const float iconSize = 30.0f;
        Vector2 center = indicatorCenter + new Vector2(0.0f, 35.0f);
        DrawCircle(center, 18.0f, new Color(0.035f, 0.027f, 0.024f, 0.96f));
        DrawOverflow(center, 17.0f, StrengthSegmentCount, _loyalty, 5.0f, 1.0f);
        if (_loyaltyConsequenceDelta is int previewDelta && previewDelta != 0)
        {
            long projectedLoyalty = _projectedLoyalty ?? (long)_loyalty + previewDelta;
            if (projectedLoyalty is < KingdomState.MinimumNormalFactionLoyalty
                or > KingdomState.MaximumNormalFactionLoyalty)
            {
                DrawOverflow(
                    center,
                    17.0f,
                    StrengthSegmentCount,
                    projectedLoyalty,
                    7.0f,
                    Mathf.Max(CalculateConsequenceAlpha(previewDelta), 0.72f));
            }
        }

        DrawTextureRect(
            texture,
            new Rect2(center - Vector2.One * iconSize / 2.0f, Vector2.One * iconSize),
            tile: false);

        if (_loyaltyConsequenceDelta is int delta && delta != 0)
        {
            DrawLoyaltyConsequenceMarker(center, delta);
        }
    }

    private void DrawLoyaltyConsequenceMarker(Vector2 expressionCenter, int delta)
    {
        Vector2 markerCenter = expressionCenter + new Vector2(15.0f, 0.0f);
        DrawCircle(markerCenter, 9.0f, new Color(0.035f, 0.027f, 0.024f, 0.98f));

        bool increasing = delta > 0;
        int arrowCount = CalculateConsequenceMagnitude(delta);
        Color color = increasing
            ? new Color("68ad78")
            : new Color("d06a4f");
        float arrowGap = 5.0f;
        float firstY = markerCenter.Y - (arrowCount - 1) * arrowGap / 2.0f;
        for (int index = 0; index < arrowCount; index++)
        {
            float y = firstY + index * arrowGap;
            float tipY = y + (increasing ? -3.0f : 3.0f);
            float baseY = y + (increasing ? 2.0f : -2.0f);
            DrawColoredPolygon(
                new Vector2[]
                {
                    new(markerCenter.X, tipY),
                    new(markerCenter.X - 3.5f, baseY),
                    new(markerCenter.X + 3.5f, baseY),
                },
                color);
        }
    }

    private void DrawRingSegment(
        Vector2 center,
        float ringRadius,
        int index,
        Color color,
        float width)
    {
        Vector2 arc = CalculateSegmentArc(StrengthSegmentCount, index, 1.0f, increasing: true);
        DrawArc(
            center,
            ringRadius,
            arc.X,
            arc.Y,
            12,
            color,
            width,
            true);
    }

    private void DrawRingSegmentFraction(
        Vector2 center,
        float ringRadius,
        int index,
        Color color,
        float width,
        float fraction,
        bool increasing)
    {
        Vector2 arc = CalculateSegmentArc(
            StrengthSegmentCount,
            index,
            fraction,
            increasing);
        DrawArc(
            center,
            ringRadius,
            arc.X,
            arc.Y,
            12,
            color,
            width,
            true);
    }

    private Color GetDisplayColor()
    {
        return _accentColor.Lerp(LabelColor, 0.25f);
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        return new Color(color.R, color.G, color.B, alpha);
    }
}
