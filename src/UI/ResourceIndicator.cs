using Godot;

namespace MedievalCardGame.UI;

public partial class ResourceIndicator : Control
{
    public const int FrameCount = 5;
    public const int SegmentCount = 4;
    public const int MaximumDisplayValue = 100;
    public const float MinimumWidth = 126.0f;

    private const int FrameSize = 128;
    private const float IconSize = 76.0f;
    private const float RingRadius = 42.0f;
    private const float RingArcLength = Mathf.Pi * 1.5f;
    private const float RingArcStart = Mathf.Pi * 0.75f;
    private const float SegmentGap = 0.08f;
    private const float EndpointMarkerGap = 0.07f;
    private const float EndpointMarkerLength = 0.22f;
    private const int StrongValueChangeThreshold = 10;

    private readonly AtlasTexture _frameTexture = new();
    private string _displayName = string.Empty;
    private string _consequenceText = string.Empty;
    private Color _accentColor = Colors.White;
    private int _frameIndex = 2;
    private int? _consequenceDelta;
    private bool _hovered;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(MinimumWidth, 102.0f);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Stop;
        MouseEntered += OnMouseEntered;
        MouseExited += OnMouseExited;
        UpdateTooltip();
    }

    public override void _Draw()
    {
        Vector2 center = Size / 2.0f;
        DrawCircle(
            center,
            RingRadius + 7.0f,
            WithAlpha(_accentColor, _hovered ? 0.18f : 0.08f));
        DrawCircle(
            center,
            RingRadius + 2.0f,
            new Color(0.025f, 0.02f, 0.018f, 0.78f));
        for (int index = 0; index < SegmentCount; index++)
        {
            DrawRingSegment(
                center,
                index,
                WithAlpha(_accentColor, 0.24f),
                5.0f);
            if (index < _frameIndex)
            {
                DrawRingSegment(center, index, _accentColor, 7.0f);
            }
        }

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
        UpdateTooltip();
        QueueRedraw();
    }

    public void SetValue(int value)
    {
        int nextFrame = CalculateFrameIndex(value);
        if (_frameIndex != nextFrame)
        {
            _frameIndex = nextFrame;
            UpdateFrameRegion();
        }

        UpdateTooltip();
        QueueRedraw();
    }

    public void SetConsequencePreview(int? delta, string description)
    {
        _consequenceDelta = delta;
        _consequenceText = description;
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
        if (delta == 0)
        {
            return 0.0f;
        }

        return delta <= -StrongValueChangeThreshold || delta >= StrongValueChangeThreshold
            ? 0.72f
            : 0.42f;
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
        TooltipText = $"{_displayName}: {GetLevelBand(_frameIndex)}{consequence}";
    }

    private void DrawConsequencePreview(Vector2 center)
    {
        if (!_consequenceDelta.HasValue || _consequenceDelta.Value == 0)
        {
            return;
        }

        int delta = _consequenceDelta.Value;
        float alpha = CalculatePreviewAlpha(delta);
        Color previewColor = delta > 0
            ? new Color(0.88f, 0.86f, 0.82f, alpha)
            : new Color(0.19f, 0.17f, 0.16f, alpha);
        DrawRingSegment(center, CalculatePreviewSegment(_frameIndex, delta), previewColor, 11.0f);

        bool increasing = delta > 0;
        if ((increasing && _frameIndex == FrameCount - 1)
            || (!increasing && _frameIndex == 0))
        {
            DrawEndpointMarker(center, increasing, alpha);
        }
    }

    private void DrawRingSegment(
        Vector2 center,
        int index,
        Color color,
        float width)
    {
        float segmentLength = (RingArcLength - SegmentGap * (SegmentCount - 1)) / SegmentCount;
        float segmentStart = RingArcStart + index * (segmentLength + SegmentGap);
        DrawArc(
            center,
            RingRadius,
            segmentStart,
            segmentStart + segmentLength,
            12,
            color,
            width,
            true);
    }

    private void DrawEndpointMarker(Vector2 center, bool increasing, float alpha)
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
                RingRadius,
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
            RingRadius,
            markerStart,
            markerEnd,
            6,
            markerColor,
            increasing ? 11.0f : 7.0f,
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
