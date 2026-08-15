using Godot;
using MedievalCardGame.Application;

namespace MedievalCardGame.UI;

public partial class ResourceIndicator : ConsequenceIndicator
{
    public const int FrameCount = 5;
    public const int SegmentCount = 4;
    public const int MaximumDisplayValue = 100;
    public const float MinimumWidth = DeckIconBadge.BadgeWidth;
    public const float CompactHeight = DeckIconBadge.BadgeHeight;
    public const float NamedHeight = 70.0f;
    public const float FocusedNamedHeight = NamedHeight * 1.2f;

    private const int FrameSize = 128;
    private const float IconSize = 30.0f;
    private const float RingRadius = 20.0f;
    private const float OverflowWidth = 2.0f;
    private const float OverflowRingInset = 5.0f;
    private readonly AtlasTexture _frameTexture = new();
    private string _displayName = string.Empty;
    private string _consequenceText = string.Empty;
    private Color _accentColor = Colors.White;
    private int _value = 50;
    private int _frameIndex = 2;
    private int? _consequenceDelta;
    private int? _projectedValue;
    private Label? _nameLabel;
    private bool _showName;
    private bool _hovered;

    public override void _Ready()
    {
        _showName = GameSettings.ShowIndicatorNames;
        CustomMinimumSize = new Vector2(MinimumWidth, _showName ? NamedHeight : CompactHeight);
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Stop;
        MouseEntered += OnMouseEntered;
        MouseExited += OnMouseExited;
        CreateNameLabel();
        UpdateTooltip();
    }

    public override void _Draw()
    {
        Vector2 center = new(Size.X / 2.0f, _showName ? CompactHeight / 2.0f : Size.Y / 2.0f);
        DrawCircle(
            center,
            RingRadius + 4.0f,
            WithAlpha(_accentColor, _hovered ? 0.18f : 0.08f));
        DrawCircle(
            center,
            RingRadius + 1.0f,
            new Color(0.025f, 0.02f, 0.018f, 0.78f));
        for (int index = 0; index < SegmentCount; index++)
        {
            DrawRingSegment(
                center,
                index,
                WithAlpha(_accentColor, 0.24f),
                4.0f);
            if (index < _frameIndex)
            {
                DrawRingSegment(center, index, _accentColor, 6.0f);
            }
        }

        DrawOverflow(
            center,
            RingRadius,
            SegmentCount,
            _value,
            OverflowWidth,
            OverflowRingInset,
            1.0f);

        DrawConsequencePreview(center);

        if (_frameTexture.Atlas is not null)
        {
            Rect2 destination = new(
                center - Vector2.One * IconSize / 2.0f,
                Vector2.One * IconSize);
            DrawTextureRect(_frameTexture, destination, tile: false);
        }
    }

    public void Configure(string displayName, Texture2D? textureSheet, Color accentColor)
    {
        _displayName = displayName;
        _accentColor = accentColor;
        _frameTexture.Atlas = textureSheet;
        _frameTexture.FilterClip = true;
        UpdateFrameRegion();
        UpdateNameLabel();
        UpdateTooltip();
        QueueRedraw();
    }

    public void SetValue(int value)
    {
        _value = value;
        int nextFrame = CalculateFrameIndex(value);
        if (_frameIndex != nextFrame)
        {
            _frameIndex = nextFrame;
            UpdateFrameRegion();
        }

        UpdateTooltip();
        QueueRedraw();
    }

    public void SetConsequencePreview(int? delta, string description, int? projectedValue = null)
    {
        _consequenceDelta = delta;
        _projectedValue = projectedValue;
        _consequenceText = description;
        SetConsequenceActive(delta.GetValueOrDefault() != 0);
        UpdateTooltip();
        QueueRedraw();
    }

    public static int CalculateFrameIndex(int value, int maximumValue = MaximumDisplayValue)
    {
        if (maximumValue <= 0)
        {
            return 0;
        }

        float ratio = Mathf.Clamp(value / (float)maximumValue, 0.0f, 1.0f);
        return Mathf.Min(Mathf.FloorToInt(ratio * FrameCount), FrameCount - 1);
    }

    public static int CalculatePreviewSegment(int currentLevel, int delta)
    {
        return delta switch
        {
            > 0 => Mathf.Min(currentLevel, SegmentCount - 1),
            < 0 => Mathf.Max(currentLevel - 1, 0),
            _ => Mathf.Clamp(currentLevel, 0, SegmentCount - 1),
        };
    }

    public static float CalculatePreviewAlpha(int delta)
    {
        return CalculateConsequenceAlpha(delta);
    }

    private void UpdateFrameRegion()
    {
        _frameTexture.Region = new Rect2(_frameIndex * FrameSize, 0, FrameSize, FrameSize);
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
        string overflow = _value switch
        {
            < 0 => " (Debt)",
            > MaximumDisplayValue => " (Overcharged)",
            _ => string.Empty,
        };
        TooltipText = $"{_displayName}: {GetLevelBand(_frameIndex)}{overflow}{consequence}";
    }

    private void CreateNameLabel()
    {
        _nameLabel = new Label
        {
            Name = "ResourceNameLabel",
            AnchorRight = 1.0f,
            OffsetTop = CompactHeight,
            OffsetBottom = NamedHeight,
            MouseFilter = MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _nameLabel.AddThemeFontSizeOverride("font_size", 10);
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
        _nameLabel.AddThemeColorOverride("font_color", _accentColor.Lerp(Colors.White, 0.25f));
    }

    private void DrawConsequencePreview(Vector2 center)
    {
        if (!_consequenceDelta.HasValue || _consequenceDelta.Value == 0)
        {
            return;
        }

        int delta = _consequenceDelta.Value;
        long projectedValue = _projectedValue ?? (long)_value + delta;
        float alpha = CalculatePreviewAlpha(delta);
        float segmentFraction = CalculateConsequenceFraction(delta);
        Color previewColor = delta > 0
            ? WithAlpha(GainPreviewColor, alpha)
            : WithAlpha(LossPreviewColor, alpha);

        bool increasing = delta > 0;
        bool atEndpoint = (increasing && _frameIndex == FrameCount - 1)
            || (!increasing && _frameIndex == 0);
        int previewSegment = CalculatePreviewSegment(_frameIndex, delta);
        bool previewIncreasing = atEndpoint ? !increasing : increasing;
        if (!increasing && _frameIndex == 0)
        {
            DrawRingSegmentFraction(
                center,
                previewSegment,
                WithAlpha(LossPreviewKeylineColor, Mathf.Max(alpha, 0.62f)),
                11.0f,
                segmentFraction,
                previewIncreasing);
        }

        DrawRingSegmentFraction(
            center,
            previewSegment,
            previewColor,
            9.0f,
            segmentFraction,
            previewIncreasing);
        if (projectedValue is < 0 or > MaximumDisplayValue)
        {
            DrawOverflow(
                center,
                RingRadius,
                SegmentCount,
                projectedValue,
                OverflowWidth,
                OverflowRingInset,
                Mathf.Max(alpha, 0.72f));
        }
    }

    private void DrawRingSegment(
        Vector2 center,
        int index,
        Color color,
        float width)
    {
        Vector2 arc = CalculateSegmentArc(SegmentCount, index, 1.0f, increasing: true);
        DrawArc(
            center,
            RingRadius,
            arc.X,
            arc.Y,
            12,
            color,
            width,
            true);
    }

    private void DrawRingSegmentFraction(
        Vector2 center,
        int index,
        Color color,
        float width,
        float fraction,
        bool increasing)
    {
        Vector2 arc = CalculateSegmentArc(SegmentCount, index, fraction, increasing);
        DrawArc(
            center,
            RingRadius,
            arc.X,
            arc.Y,
            12,
            color,
            width,
            true);
    }

    private static string GetLevelBand(int frameIndex)
    {
        return frameIndex switch
        {
            0 => "Depleted",
            1 => "Scarce",
            2 => "Steady",
            3 => "Abundant",
            _ => "Overflowing",
        };
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        return new Color(color.R, color.G, color.B, alpha);
    }
}
