using Godot;

namespace MedievalCardGame.Dev;

internal static class DevUi
{
    public static readonly Color Background = new("17110f");
    public static readonly Color PanelBackground = new("211813");
    public static readonly Color Border = new("80633d");
    public static readonly Color Gold = new("f0c46d");
    public static readonly Color Text = new("d8c8a0");
    public static readonly Color MutedText = new("8f806b");

    public static StyleBoxFlat PanelStyle(
        Color background,
        Color border,
        int radius = 10,
        int borderWidth = 1)
    {
        return new StyleBoxFlat
        {
            BgColor = background,
            BorderColor = border,
            BorderWidthLeft = borderWidth,
            BorderWidthTop = borderWidth,
            BorderWidthRight = borderWidth,
            BorderWidthBottom = borderWidth,
            CornerRadiusTopLeft = radius,
            CornerRadiusTopRight = radius,
            CornerRadiusBottomRight = radius,
            CornerRadiusBottomLeft = radius,
        };
    }

    public static Button Button(string text, int fontSize = 18)
    {
        Button button = new()
        {
            Text = text,
            CustomMinimumSize = new Vector2(0.0f, 52.0f),
            FocusMode = Control.FocusModeEnum.All,
        };
        button.AddThemeFontSizeOverride("font_size", fontSize);
        button.AddThemeColorOverride("font_color", Text);
        button.AddThemeColorOverride("font_disabled_color", new Color("5f5549"));
        button.AddThemeStyleboxOverride(
            "normal",
            PanelStyle(new Color("241a16"), new Color("5d472e"), 10));
        button.AddThemeStyleboxOverride(
            "hover",
            PanelStyle(new Color("342319"), Border, 10));
        button.AddThemeStyleboxOverride(
            "pressed",
            PanelStyle(new Color("18110e"), new Color("a77c3f"), 10));
        button.AddThemeStyleboxOverride(
            "focus",
            PanelStyle(Colors.Transparent, Gold, 10, 3));
        return button;
    }

    public static Label Label(string text, int fontSize, Color color)
    {
        Label label = new()
        {
            Text = text,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }
}
