using Godot;

namespace MedievalCardGame.Dev;

public partial class DevPreviewPanel : PanelContainer
{
    public bool ShowGrid { get; set; }
    public bool UseLightGround { get; set; }

    public void RefreshPresentation()
    {
        Color background = UseLightGround ? new Color("d8c8a0") : new Color("241a16");
        Color border = UseLightGround ? new Color("80633d") : new Color("5d472e");
        AddThemeStyleboxOverride("panel", DevUi.PanelStyle(background, border, 10));

        if (FindChild("PreviewTitle", recursive: true, owned: false) is Label title)
        {
            title.AddThemeColorOverride(
                "font_color",
                UseLightGround ? new Color("3b2a20") : DevUi.Text);
        }

        if (FindChild("PreviewPath", recursive: true, owned: false) is Label path)
        {
            path.AddThemeColorOverride(
                "font_color",
                UseLightGround ? new Color("66513c") : DevUi.MutedText);
        }

        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!ShowGrid)
        {
            return;
        }

        Color color = UseLightGround
            ? new Color(0.18f, 0.14f, 0.11f, 0.16f)
            : new Color(0.8f, 0.7f, 0.52f, 0.12f);
        const float step = 16.0f;
        for (float x = step; x < Size.X; x += step)
        {
            DrawLine(new Vector2(x, 0.0f), new Vector2(x, Size.Y), color);
        }

        for (float y = step; y < Size.Y; y += step)
        {
            DrawLine(new Vector2(0.0f, y), new Vector2(Size.X, y), color);
        }
    }
}
