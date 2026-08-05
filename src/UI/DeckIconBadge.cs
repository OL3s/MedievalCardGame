using Godot;

namespace MedievalCardGame.UI;

public static class DeckIconBadge
{
    public static PanelContainer Create(Texture2D? texture, string tooltip)
    {
        PanelContainer badge = new()
        {
            CustomMinimumSize = new Vector2(44.0f, 40.0f),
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
            CornerRadiusTopLeft = 10,
            CornerRadiusTopRight = 10,
            CornerRadiusBottomRight = 10,
            CornerRadiusBottomLeft = 10,
            ContentMarginLeft = 10.0f,
            ContentMarginTop = 8.0f,
            ContentMarginRight = 10.0f,
            ContentMarginBottom = 8.0f,
        });

        badge.AddChild(new TextureRect
        {
            Texture = texture,
            CustomMinimumSize = new Vector2(34.0f, 34.0f),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });
        return badge;
    }
}
