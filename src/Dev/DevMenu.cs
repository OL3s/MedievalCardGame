using Godot;
using MedievalCardGame.UI;

namespace MedievalCardGame.Dev;

public partial class DevMenu : Control
{
    public event Action? AssetGalleryRequested;
    public event Action? BackRequested;

    private Button _assetGalleryButton = null!;

    public override void _Ready()
    {
        BuildInterface();
        InputMethodTracker.Initialize();
        Callable.From(_assetGalleryButton.GrabFocus).CallDeferred();
    }

    public override void _Input(InputEvent inputEvent)
    {
        InputMethodTracker.Observe(inputEvent);
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!inputEvent.IsActionPressed("ui_cancel"))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        BackRequested?.Invoke();
    }

    private void BuildInterface()
    {
        AddChild(new ColorRect
        {
            Color = DevUi.Background,
            AnchorRight = 1.0f,
            AnchorBottom = 1.0f,
            MouseFilter = MouseFilterEnum.Ignore,
        });

        CenterContainer center = new()
        {
            AnchorRight = 1.0f,
            AnchorBottom = 1.0f,
        };
        AddChild(center);

        PanelContainer panel = new()
        {
            CustomMinimumSize = new Vector2(520.0f, 0.0f),
        };
        panel.AddThemeStyleboxOverride(
            "panel",
            DevUi.PanelStyle(DevUi.PanelBackground, DevUi.Border, 16));
        center.AddChild(panel);

        MarginContainer margin = new();
        margin.AddThemeConstantOverride("margin_left", 36);
        margin.AddThemeConstantOverride("margin_top", 32);
        margin.AddThemeConstantOverride("margin_right", 36);
        margin.AddThemeConstantOverride("margin_bottom", 32);
        panel.AddChild(margin);

        VBoxContainer column = new();
        column.AddThemeConstantOverride("separation", 14);
        margin.AddChild(column);

        Label kicker = DevUi.Label("DEBUG BUILD", 13, new Color("5e9ca0"));
        kicker.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(kicker);

        Label title = DevUi.Label("DEVELOPER TOOLS", 34, DevUi.Gold);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(title);

        Label description = DevUi.Label(
            "Choose a presentation or authoring workspace.",
            16,
            DevUi.MutedText);
        description.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(description);

        HSeparator separator = new();
        separator.AddThemeStyleboxOverride(
            "separator",
            DevUi.PanelStyle(new Color("80633d"), Colors.Transparent, 0, 0));
        column.AddChild(separator);

        _assetGalleryButton = DevUi.Button("ASSET GALLERY", 20);
        _assetGalleryButton.TooltipText = "Browse every imported image in its production presentation";
        _assetGalleryButton.Pressed += () => AssetGalleryRequested?.Invoke();
        column.AddChild(_assetGalleryButton);

        Button eventEditorButton = DevUi.Button("EVENT EDITOR  /  COMING LATER");
        eventEditorButton.Disabled = true;
        eventEditorButton.TooltipText = "Reserved for the future event authoring workspace";
        column.AddChild(eventEditorButton);

        Button backButton = DevUi.Button("BACK TO MAIN MENU");
        backButton.Pressed += () => BackRequested?.Invoke();
        column.AddChild(backButton);
    }
}
