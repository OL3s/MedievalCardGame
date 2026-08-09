using Godot;

namespace MedievalCardGame.UI;

public static class DeckIconBadge
{
    public const float BadgeWidth = 54.0f;
    public const float BadgeHeight = 54.0f;

    public static PanelContainer Create(Texture2D? texture, string tooltip)
    {
        PanelContainer badge = new()
        {
            CustomMinimumSize = new Vector2(BadgeWidth, BadgeHeight),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            MouseFilter = Control.MouseFilterEnum.Stop,
            TooltipText = tooltip,
        };
        badge.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.11f, 0.085f, 0.065f, 1.0f),
            BorderColor = new Color("80633d"),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 16,
            CornerRadiusTopRight = 16,
            CornerRadiusBottomRight = 16,
            CornerRadiusBottomLeft = 16,
            ContentMarginLeft = 9.0f,
            ContentMarginTop = 9.0f,
            ContentMarginRight = 9.0f,
            ContentMarginBottom = 9.0f,
        });

        badge.AddChild(new TextureRect
        {
            Texture = texture,
            CustomMinimumSize = new Vector2(36.0f, 36.0f),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        return badge;
    }
}
