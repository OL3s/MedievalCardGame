using Godot;
using MedievalCardGame.Application;

namespace MedievalCardGame.UI;

public partial class FactionIndicator : Control
{
    public const int StrengthSegmentCount = 4;
    public const float MinimumWidth = 116.0f;
    public const float CompactHeight = 116.0f;
    public const float NamedHeight = 136.0f;

    private const float IconSize = 50.0f;
    private const float RingCenterY = 58.0f;
    private const float RingRadius = 45.0f;
    private const float RingArcLength = Mathf.Pi * 1.5f;
    private const float RingArcStart = Mathf.Pi * 0.75f;
    private const float SegmentGap = 0.08f;
    private const float EndpointMarkerGap = 0.07f;
    private const float EndpointMarkerLength = 0.22f;
    private const int StrongValueChangeThreshold = 10;
    private static readonly Color LabelColor = new("d8c8a0");

    private Texture2D? _iconTexture;
    private IReadOnlyList<Texture2D?> _loyaltyTextures = Array.Empty<Texture2D?>();
    private int? _loyaltyConsequenceDelta;
    private Label? _nameLabel;
    private string _displayName = string.Empty;
    private string _consequenceText = string.Empty;
    private Color _accentColor = Colors.White;
    private int _strength = 50;
    private int _loyalty;
    private int? _strengthConsequenceDelta;
    private bool _showName;
    private bool _hovered;

    public override void _Ready()
    {
        _showName = GameSettings.ShowFactionNames;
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
        string description)
    {
        _strengthConsequenceDelta = strengthDelta;
        _loyaltyConsequenceDelta = loyaltyDelta;
        _consequenceText = description;
        UpdateTooltip();
        QueueRedraw();
    }

    public static int CalculateStrengthLevel(int strength)
    {
        return strength switch
        {
            < 20 => 0,
            < 40 => 1,
            < 60 => 2,
            < 80 => 3,
            _ => 4,
        };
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
        if (delta == 0)
        {
            return 0.0f;
        }

        return delta <= -StrongValueChangeThreshold || delta >= StrongValueChangeThreshold
            ? 0.72f
            : 0.42f;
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
        TooltipText = $"{_displayName}\nStrength: {GetStrengthBand(CalculateStrengthLevel(_strength))}"
            + $"\nLoyalty: {GetLoyaltyBand(CalculateLoyaltyLevel(_loyalty))}{consequence}";
    }

    private void DrawStrengthConsequencePreview(Vector2 center, float ringRadius)
    {
        if (!_strengthConsequenceDelta.HasValue || _strengthConsequenceDelta.Value == 0)
        {
            return;
        }

        int delta = _strengthConsequenceDelta.Value;
        bool increasing = delta > 0;
        int previewSegment = CalculateStrengthPreviewSegment(_strength, delta);
        float alpha = CalculateStrengthPreviewAlpha(delta);
        Color previewColor = increasing
            ? new Color(0.88f, 0.86f, 0.82f, alpha)
            : new Color(0.19f, 0.17f, 0.16f, alpha);
        DrawRingSegment(center, ringRadius, previewSegment, previewColor, 11.0f);

        int currentLevel = CalculateStrengthLevel(_strength);
        if ((increasing && currentLevel == StrengthSegmentCount)
            || (!increasing && currentLevel == 0))
        {
            DrawEndpointMarker(center, ringRadius, increasing, alpha);
        }
    }

    private void DrawLoyaltyExpression(Vector2 indicatorCenter)
    {
        int loyaltyLevel = CalculateLoyaltyLevel(_loyalty);
        int textureIndex = _loyaltyConsequenceDelta switch
        {
            <= -StrongValueChangeThreshold => 0,
            < 0 => 1,
            >= StrongValueChangeThreshold => 4,
            > 0 => 3,
            _ => loyaltyLevel,
        };
        Texture2D? texture = textureIndex < _loyaltyTextures.Count
            ? _loyaltyTextures[textureIndex]
            : null;
        if (texture is null && loyaltyLevel < _loyaltyTextures.Count)
        {
            texture = _loyaltyTextures[loyaltyLevel];
        }

        if (texture is null)
        {
            return;
        }

        const float iconSize = 30.0f;
        Vector2 center = indicatorCenter + new Vector2(38.0f, -36.0f);
        DrawCircle(center, 18.0f, new Color(0.035f, 0.027f, 0.024f, 0.96f));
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
        Vector2 markerCenter = expressionCenter + new Vector2(9.0f, 11.0f);
        DrawCircle(markerCenter, 9.0f, new Color(0.035f, 0.027f, 0.024f, 0.98f));

        bool increasing = delta > 0;
        int arrowCount = Mathf.Abs(delta) >= StrongValueChangeThreshold ? 2 : 1;
        Color color = increasing
            ? new Color(0.91f, 0.88f, 0.78f, 1.0f)
            : new Color(0.75f, 0.7f, 0.65f, 1.0f);
        float firstY = markerCenter.Y - (arrowCount == 2 ? 3.0f : 0.0f);
        for (int index = 0; index < arrowCount; index++)
        {
            float y = firstY + index * 6.0f;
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
        float blockLength = (RingArcLength - SegmentGap * (StrengthSegmentCount - 1))
            / StrengthSegmentCount;
        float blockStart = RingArcStart + index * (blockLength + SegmentGap);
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

    private void DrawEndpointMarker(
        Vector2 center,
        float ringRadius,
        bool increasing,
        float alpha)
    {
        float edge = increasing ? RingArcStart + RingArcLength : RingArcStart;
        float markerStart = increasing
            ? edge + EndpointMarkerGap
            : edge - EndpointMarkerGap - EndpointMarkerLength;
        float markerEnd = markerStart + EndpointMarkerLength;
        float markerAlpha = Mathf.Max(alpha, 0.65f);

        if (!increasing)
        {
            DrawArc(
                center,
                ringRadius,
                markerStart,
                markerEnd,
                6,
                new Color(0.56f, 0.53f, 0.49f, markerAlpha),
                13.0f,
                true);
        }

        Color markerColor = increasing
            ? new Color(0.88f, 0.86f, 0.82f, markerAlpha)
            : new Color(0.12f, 0.105f, 0.1f, 0.96f);
        DrawArc(
            center,
            ringRadius,
            markerStart,
            markerEnd,
            6,
            markerColor,
            increasing ? 11.0f : 7.0f,
            true);
    }

    private static string GetStrengthBand(int strengthLevel)
    {
        return strengthLevel switch
        {
            0 => "Frail",
            1 => "Weak",
            2 => "Established",
            3 => "Strong",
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

    private Color GetDisplayColor()
    {
        return _accentColor.Lerp(LabelColor, 0.25f);
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        return new Color(color.R, color.G, color.B, alpha);
    }
}
