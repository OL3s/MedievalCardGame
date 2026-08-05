using Godot;

namespace MedievalCardGame.UI;

public partial class ResourceIndicator : Control
{
    public const int FrameCount = 5;
    public const int MaximumDisplayValue = 100;

    private const int FrameSize = 128;

    private readonly AtlasTexture _frameTexture = new();
    private Texture2D? _consequenceTexture;
    private string _displayName = string.Empty;
    private string _consequenceText = string.Empty;
    private Color _accentColor = Colors.White;
    private int _frameIndex = 2;
    private bool _hovered;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(150.0f, 102.0f);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Stop;
        MouseEntered += OnMouseEntered;
        MouseExited += OnMouseExited;
        UpdateTooltip();
    }

    public override void _Draw()
    {
        Vector2 center = Size / 2.0f;
        float iconSize = Mathf.Min(96.0f, Size.Y - 8.0f);
        DrawCircle(
            center,
            iconSize * 0.52f,
            WithAlpha(_accentColor, _hovered ? 0.18f : 0.08f));
        DrawCircle(center, iconSize * 0.45f, new Color(0.025f, 0.02f, 0.018f, 0.72f));

        if (_frameTexture.Atlas is not null)
        {
            Rect2 destination = new(
                center - Vector2.One * iconSize / 2.0f,
                Vector2.One * iconSize);
            DrawTextureRect(_frameTexture, destination, tile: false);
        }

        DrawConsequencePreview();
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

    public void SetConsequencePreview(Texture2D? texture, string description)
    {
        _consequenceTexture = texture;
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

    private void DrawConsequencePreview()
    {
        if (_consequenceTexture is null)
        {
            return;
        }

        const float iconSize = 34.0f;
        Vector2 center = new(Size.X * 0.5f + 39.0f, 19.0f);
        DrawCircle(center, 20.0f, new Color(0.035f, 0.027f, 0.024f, 0.96f));
        DrawTextureRect(
            _consequenceTexture,
            new Rect2(center - Vector2.One * iconSize / 2.0f, Vector2.One * iconSize),
            tile: false);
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
