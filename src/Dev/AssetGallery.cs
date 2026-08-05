using Godot;
using MedievalCardGame.UI;

namespace MedievalCardGame.Dev;

public partial class AssetGallery : Control
{
    private static readonly ResourceSpec[] Resources =
    {
        new(
            "Food",
            "res://assets/icons/resources/food.svg",
            "res://assets/sprites/resources/food_sheet.svg",
            new Color("8ea65b")),
        new(
            "Treasury",
            "res://assets/icons/resources/treasury.svg",
            "res://assets/sprites/resources/treasury_sheet.svg",
            new Color("d5aa4e")),
        new(
            "Stability",
            "res://assets/icons/resources/stability.svg",
            "res://assets/sprites/resources/stability_sheet.svg",
            new Color("668eb0")),
        new(
            "Prestige",
            "res://assets/icons/resources/prestige.svg",
            "res://assets/sprites/resources/prestige_sheet.svg",
            new Color("a77db5")),
    };

    private static readonly NamedAsset[] Factions =
    {
        new("Military", "res://assets/icons/factions/military.svg", new Color("b65a4a")),
        new("Nobility", "res://assets/icons/factions/nobility.svg", new Color("9d78b5")),
        new("Church", "res://assets/icons/factions/church.svg", new Color("d1b56d")),
        new("Peasantry", "res://assets/icons/factions/peasantry.svg", new Color("7fa260")),
        new("Merchants", "res://assets/icons/factions/merchants.svg", new Color("5e9ca0")),
    };

    private static readonly NamedPath[] Decks =
    {
        new("Royal Court", "res://assets/icons/decks/default.svg"),
        new("Peace", "res://assets/icons/decks/peace.svg"),
        new("War", "res://assets/icons/decks/war.svg"),
        new("Single", "res://assets/icons/decks/single.svg"),
        new("Married", "res://assets/icons/decks/married.svg"),
        new("Heir", "res://assets/icons/decks/heir.svg"),
        new("Starvation", "res://assets/icons/decks/starvation.svg"),
    };

    private static readonly NamedPath[] Loyalty =
    {
        new("Hostile", "res://assets/icons/loyalty/really-negative.svg"),
        new("Opposed", "res://assets/icons/loyalty/negative.svg"),
        new("Uncertain", "res://assets/icons/loyalty/neutral.svg"),
        new("Supportive", "res://assets/icons/loyalty/positive.svg"),
        new("Devoted", "res://assets/icons/loyalty/really-positive.svg"),
    };

    private static readonly int[] LoyaltyValues = { -61, -40, 0, 40, 60 };

    private static readonly NamedPath[] Changes =
    {
        new("Really negative", "res://assets/icons/changes/really-negative.svg"),
        new("Negative", "res://assets/icons/changes/negative.svg"),
        new("Neutral", "res://assets/icons/changes/neutral.svg"),
        new("Positive", "res://assets/icons/changes/positive.svg"),
        new("Really positive", "res://assets/icons/changes/really-positive.svg"),
    };

    private static readonly string[] ResourceTierNames =
    {
        "Depleted",
        "Scarce",
        "Steady",
        "Abundant",
        "Overflowing",
    };

    private readonly HashSet<string> _presentedPaths = new(StringComparer.Ordinal);
    private readonly List<DevPreviewPanel> _previewPanels = new();
    private readonly List<string> _discoveredPaths = new();
    private readonly List<Control> _sectionAnchors = new();
    private VBoxContainer _content = null!;
    private ScrollContainer _scroll = null!;
    private Label _coverageLabel = null!;
    private Button _backButton = null!;
    private Button _groundButton = null!;
    private Button _gridButton = null!;
    private OptionButton _categorySelect = null!;
    private bool _useLightGround;
    private bool _showGrid = true;

    public event Action? BackRequested;

    public override void _Ready()
    {
        DiscoverAssets("res://assets", _discoveredPaths);
        _discoveredPaths.Sort(StringComparer.Ordinal);
        BuildShell();
        BuildResourceSheets();
        BuildStandaloneResources();
        BuildFactions();
        BuildLoyalty();
        BuildDecks();
        BuildChanges();
        BuildInputGlyphs();
        BuildUnclassifiedAssets();
        UpdateCoverage();
        RefreshPreviewGrounds();
        InputMethodTracker.Initialize();
        Callable.From(_backButton.GrabFocus).CallDeferred();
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

    private void BuildShell()
    {
        AddChild(new ColorRect
        {
            Color = DevUi.Background,
            AnchorRight = 1.0f,
            AnchorBottom = 1.0f,
            MouseFilter = MouseFilterEnum.Ignore,
        });

        VBoxContainer root = new()
        {
            AnchorRight = 1.0f,
            AnchorBottom = 1.0f,
        };
        AddChild(root);

        PanelContainer header = new();
        header.AddThemeStyleboxOverride(
            "panel",
            DevUi.PanelStyle(new Color("211813"), new Color("80633d"), 0));
        root.AddChild(header);

        MarginContainer headerMargin = new();
        headerMargin.AddThemeConstantOverride("margin_left", 24);
        headerMargin.AddThemeConstantOverride("margin_top", 14);
        headerMargin.AddThemeConstantOverride("margin_right", 24);
        headerMargin.AddThemeConstantOverride("margin_bottom", 14);
        header.AddChild(headerMargin);

        HBoxContainer headerRow = new();
        headerRow.AddThemeConstantOverride("separation", 12);
        headerMargin.AddChild(headerRow);

        _backButton = DevUi.Button("BACK", 15);
        _backButton.CustomMinimumSize = new Vector2(105.0f, 44.0f);
        _backButton.Pressed += () => BackRequested?.Invoke();
        headerRow.AddChild(_backButton);

        VBoxContainer titleColumn = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        headerRow.AddChild(titleColumn);
        titleColumn.AddChild(DevUi.Label("ASSET GALLERY", 28, DevUi.Gold));
        _coverageLabel = DevUi.Label("DISCOVERING ASSETS", 12, DevUi.MutedText);
        titleColumn.AddChild(_coverageLabel);

        _categorySelect = new OptionButton
        {
            CustomMinimumSize = new Vector2(230.0f, 44.0f),
            FocusMode = FocusModeEnum.All,
            TooltipText = "Jump to an asset category",
        };
        _categorySelect.AddThemeFontSizeOverride("font_size", 14);
        _categorySelect.AddThemeColorOverride("font_color", DevUi.Text);
        _categorySelect.AddThemeStyleboxOverride(
            "normal",
            DevUi.PanelStyle(new Color("241a16"), new Color("5d472e"), 10));
        _categorySelect.AddThemeStyleboxOverride(
            "hover",
            DevUi.PanelStyle(new Color("342319"), DevUi.Border, 10));
        _categorySelect.AddThemeStyleboxOverride(
            "focus",
            DevUi.PanelStyle(Colors.Transparent, DevUi.Gold, 10, 3));
        _categorySelect.ItemSelected += JumpToCategory;
        headerRow.AddChild(_categorySelect);

        _groundButton = DevUi.Button("GROUND: DARK", 14);
        _groundButton.CustomMinimumSize = new Vector2(160.0f, 44.0f);
        _groundButton.Pressed += ToggleGround;
        headerRow.AddChild(_groundButton);

        _gridButton = DevUi.Button("GRID: ON", 14);
        _gridButton.CustomMinimumSize = new Vector2(125.0f, 44.0f);
        _gridButton.Pressed += ToggleGrid;
        headerRow.AddChild(_gridButton);

        _scroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        root.AddChild(_scroll);

        MarginContainer contentMargin = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        contentMargin.AddThemeConstantOverride("margin_left", 24);
        contentMargin.AddThemeConstantOverride("margin_top", 22);
        contentMargin.AddThemeConstantOverride("margin_right", 24);
        contentMargin.AddThemeConstantOverride("margin_bottom", 36);
        _scroll.AddChild(contentMargin);

        _content = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        _content.AddThemeConstantOverride("separation", 22);
        contentMargin.AddChild(_content);
    }

    private void BuildResourceSheets()
    {
        VBoxContainer section = CreateSection(
            "REALM RESOURCE SHEETS",
            "Native atlas strips plus all five frames through the production ResourceIndicator.");

        foreach (ResourceSpec resource in Resources)
        {
            section.AddChild(DevUi.Label(resource.Name.ToUpperInvariant(), 19, resource.Color));
            Texture2D? texture = LoadTexture(resource.SheetPath);
            _presentedPaths.Add(resource.SheetPath);

            ScrollContainer stripScroll = new()
            {
                CustomMinimumSize = new Vector2(0.0f, 174.0f),
                HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
                VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            };
            DevPreviewPanel stripPanel = CreatePreviewPanel(new Vector2(690.0f, 162.0f));
            stripPanel.TooltipText = resource.SheetPath;
            stripPanel.AddChild(CreateTexturePreview(texture, new Vector2(640.0f, 128.0f)));
            stripScroll.AddChild(stripPanel);
            section.AddChild(stripScroll);

            HFlowContainer frames = CreateFlow();
            section.AddChild(frames);
            for (int index = 0; index < ResourceIndicator.FrameCount; index++)
            {
                ResourceIndicator indicator = new();
                indicator.Configure(resource.Name, texture, resource.Color);
                indicator.SetValue(index * 20);
                frames.AddChild(CreatePreviewCard(
                    ResourceTierNames[index],
                    indicator,
                    resource.SheetPath,
                    new Vector2(154.0f, 154.0f)));
            }
        }
    }

    private void BuildStandaloneResources()
    {
        VBoxContainer section = CreateSection(
            "STANDALONE RESOURCE IDENTITIES",
            "Rendered through RichTextLabel at the production 32x32 event-prose size.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);

        foreach (ResourceSpec resource in Resources)
        {
            _presentedPaths.Add(resource.IconPath);
            RichTextLabel preview = RichPreview(
                $"[center][img=32x32]{resource.IconPath}[/img][/center]",
                new Vector2(100.0f, 62.0f));
            flow.AddChild(CreatePreviewCard(
                resource.Name,
                preview,
                resource.IconPath,
                new Vector2(170.0f, 130.0f)));
        }
    }

    private void BuildFactions()
    {
        VBoxContainer section = CreateSection(
            "FACTION PORTRAITS",
            "Production 50x50 portraits inside the real Strength ring and neutral Loyalty badge.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);
        Texture2D?[] loyaltyTextures = LoadLoyaltyTextures();

        foreach (NamedAsset faction in Factions)
        {
            _presentedPaths.Add(faction.Path);
            FactionIndicator indicator = new();
            indicator.Configure(
                faction.Name,
                LoadTexture(faction.Path),
                faction.Color,
                loyaltyTextures);
            indicator.SetState(50, 0);
            flow.AddChild(CreatePreviewCard(
                faction.Name,
                indicator,
                faction.Path,
                new Vector2(170.0f, 190.0f)));
        }
    }

    private void BuildLoyalty()
    {
        VBoxContainer section = CreateSection(
            "LOYALTY EXPRESSIONS",
            "Each face at its production 30x30 badge size and live FactionIndicator position.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);
        Texture2D?[] loyaltyTextures = LoadLoyaltyTextures();
        Texture2D? portrait = LoadTexture(Factions[0].Path);

        for (int index = 0; index < Loyalty.Length; index++)
        {
            NamedPath loyalty = Loyalty[index];
            _presentedPaths.Add(loyalty.Path);
            FactionIndicator indicator = new();
            indicator.Configure("Military", portrait, Factions[0].Color, loyaltyTextures);
            indicator.SetState(50, LoyaltyValues[index]);
            flow.AddChild(CreatePreviewCard(
                loyalty.Name,
                indicator,
                loyalty.Path,
                new Vector2(170.0f, 190.0f)));
        }
    }

    private void BuildDecks()
    {
        VBoxContainer section = CreateSection(
            "ACTIVE DECK ICONS",
            "Production 34x34 symbols inside the shared active-deck badge.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);

        foreach (NamedPath deck in Decks)
        {
            _presentedPaths.Add(deck.Path);
            PanelContainer badge = DeckIconBadge.Create(LoadTexture(deck.Path), deck.Name);
            flow.AddChild(CreatePreviewCard(
                deck.Name,
                badge,
                deck.Path,
                new Vector2(170.0f, 140.0f)));
        }
    }

    private void BuildChanges()
    {
        VBoxContainer section = CreateSection(
            "QUALITATIVE CHANGE GLYPHS",
            "Production 24x24 glyph paired with a 32x32 resource identity.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);

        foreach (NamedPath change in Changes)
        {
            _presentedPaths.Add(change.Path);
            RichTextLabel preview = RichPreview(
                $"[center][img=32x32]{Resources[1].IconPath}[/img]"
                    + $"[img=24x24]{change.Path}[/img][/center]",
                new Vector2(115.0f, 62.0f));
            flow.AddChild(CreatePreviewCard(
                change.Name,
                preview,
                change.Path,
                new Vector2(180.0f, 132.0f)));
        }
    }

    private void BuildInputGlyphs()
    {
        VBoxContainer section = CreateSection(
            "INPUT GLYPHS",
            "Rendered through InputGlyphs with the same BBCode dimensions used by menus and cards.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);

        InputAsset[] inputs =
        {
            new("Pointer drag", "res://assets/icons/input/pointer-drag.svg", InputGlyphs.PointerDrag()),
            new("Touch drag", "res://assets/icons/input/touch-drag.svg", InputGlyphs.TouchDrag()),
            new("Left stick", "res://assets/icons/input/left-stick.svg", InputGlyphs.LeftStick()),
            new("Arrow keys", "res://assets/icons/input/arrow-keys.svg", InputGlyphs.ArrowKeys()),
            new("Gamepad directions", "res://assets/icons/input/directions.svg", InputGlyphs.GamepadDirections()),
            new("Number keys", "res://assets/icons/input/number-keys.svg", InputGlyphs.NumberKeys()),
            new("South face", "res://assets/icons/input/face-south.svg", InputGlyphs.FaceSouth()),
            new("East face", "res://assets/icons/input/face-east.svg", InputGlyphs.FaceEast()),
            new("Enter", "res://assets/icons/input/enter.svg", InputGlyphs.Enter()),
            new("Escape", "res://assets/icons/input/escape.svg", InputGlyphs.Escape()),
        };

        foreach (InputAsset input in inputs)
        {
            _presentedPaths.Add(input.Path);
            RichTextLabel preview = RichPreview(
                InputGlyphs.Center(input.BbCode),
                new Vector2(115.0f, 64.0f));
            flow.AddChild(CreatePreviewCard(
                input.Name,
                preview,
                input.Path,
                new Vector2(180.0f, 132.0f)));
        }
    }

    private void BuildUnclassifiedAssets()
    {
        List<string> unclassified = _discoveredPaths
            .Where(path => !_presentedPaths.Contains(path))
            .ToList();
        if (unclassified.Count == 0)
        {
            return;
        }

        VBoxContainer section = CreateSection(
            "UNCLASSIFIED ASSETS",
            "Automatically discovered files without a semantic production presenter yet.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);

        foreach (string path in unclassified)
        {
            _presentedPaths.Add(path);
            TextureRect preview = CreateTexturePreview(LoadTexture(path), new Vector2(96.0f, 96.0f));
            flow.AddChild(CreatePreviewCard(
                System.IO.Path.GetFileNameWithoutExtension(path),
                preview,
                path,
                new Vector2(190.0f, 180.0f)));
        }
    }

    private VBoxContainer CreateSection(string title, string description)
    {
        PanelContainer panel = new();
        panel.AddThemeStyleboxOverride(
            "panel",
            DevUi.PanelStyle(new Color("1d1512"), new Color("4b3827"), 12));
        _content.AddChild(panel);
        _categorySelect.AddItem(title);
        _sectionAnchors.Add(panel);

        MarginContainer margin = new();
        margin.AddThemeConstantOverride("margin_left", 20);
        margin.AddThemeConstantOverride("margin_top", 18);
        margin.AddThemeConstantOverride("margin_right", 20);
        margin.AddThemeConstantOverride("margin_bottom", 20);
        panel.AddChild(margin);

        VBoxContainer section = new();
        section.AddThemeConstantOverride("separation", 12);
        margin.AddChild(section);
        section.AddChild(DevUi.Label(title, 23, DevUi.Gold));
        Label descriptionLabel = DevUi.Label(description, 14, DevUi.MutedText);
        descriptionLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        section.AddChild(descriptionLabel);
        return section;
    }

    private void JumpToCategory(long index)
    {
        if (index < 0 || index >= _sectionAnchors.Count)
        {
            return;
        }

        Callable.From(() => _scroll.EnsureControlVisible(_sectionAnchors[(int)index])).CallDeferred();
    }

    private HFlowContainer CreateFlow()
    {
        HFlowContainer flow = new()
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        flow.AddThemeConstantOverride("h_separation", 12);
        flow.AddThemeConstantOverride("v_separation", 12);
        return flow;
    }

    private DevPreviewPanel CreatePreviewCard(
        string title,
        Control preview,
        string path,
        Vector2 minimumSize)
    {
        DevPreviewPanel card = CreatePreviewPanel(minimumSize);
        card.TooltipText = path;

        MarginContainer margin = new();
        margin.AddThemeConstantOverride("margin_left", 10);
        margin.AddThemeConstantOverride("margin_top", 10);
        margin.AddThemeConstantOverride("margin_right", 10);
        margin.AddThemeConstantOverride("margin_bottom", 10);
        card.AddChild(margin);

        VBoxContainer column = new();
        column.AddThemeConstantOverride("separation", 6);
        margin.AddChild(column);

        Label titleLabel = DevUi.Label(title, 14, DevUi.Text);
        titleLabel.Name = "PreviewTitle";
        titleLabel.HorizontalAlignment = HorizontalAlignment.Center;
        titleLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        column.AddChild(titleLabel);

        CenterContainer center = new()
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        center.AddChild(preview);
        column.AddChild(center);

        Label pathLabel = DevUi.Label(ShortPath(path), 10, DevUi.MutedText);
        pathLabel.Name = "PreviewPath";
        pathLabel.HorizontalAlignment = HorizontalAlignment.Center;
        pathLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        column.AddChild(pathLabel);
        return card;
    }

    private DevPreviewPanel CreatePreviewPanel(Vector2 minimumSize)
    {
        DevPreviewPanel panel = new()
        {
            CustomMinimumSize = minimumSize,
            MouseFilter = MouseFilterEnum.Stop,
        };
        _previewPanels.Add(panel);
        return panel;
    }

    private static TextureRect CreateTexturePreview(Texture2D? texture, Vector2 size)
    {
        return new TextureRect
        {
            Texture = texture,
            CustomMinimumSize = size,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
    }

    private static RichTextLabel RichPreview(string bbCode, Vector2 size)
    {
        return new RichTextLabel
        {
            Text = bbCode,
            CustomMinimumSize = size,
            BbcodeEnabled = true,
            FitContent = false,
            ScrollActive = false,
            MouseFilter = MouseFilterEnum.Ignore,
        };
    }

    private Texture2D?[] LoadLoyaltyTextures()
    {
        Texture2D?[] textures = new Texture2D?[Loyalty.Length];
        for (int index = 0; index < Loyalty.Length; index++)
        {
            textures[index] = LoadTexture(Loyalty[index].Path);
        }

        return textures;
    }

    private static Texture2D? LoadTexture(string path)
    {
        Texture2D? texture = GD.Load<Texture2D>(path);
        if (texture is null)
        {
            GD.PushWarning($"Developer gallery could not load texture: {path}");
        }

        return texture;
    }

    private void ToggleGround()
    {
        _useLightGround = !_useLightGround;
        _groundButton.Text = _useLightGround ? "GROUND: PARCHMENT" : "GROUND: DARK";
        RefreshPreviewGrounds();
    }

    private void ToggleGrid()
    {
        _showGrid = !_showGrid;
        _gridButton.Text = _showGrid ? "GRID: ON" : "GRID: OFF";
        RefreshPreviewGrounds();
    }

    private void RefreshPreviewGrounds()
    {
        foreach (DevPreviewPanel panel in _previewPanels)
        {
            panel.UseLightGround = _useLightGround;
            panel.ShowGrid = _showGrid;
            panel.RefreshPresentation();
        }
    }

    private void UpdateCoverage()
    {
        int covered = _discoveredPaths.Count(path => _presentedPaths.Contains(path));
        _coverageLabel.Text = $"{covered} / {_discoveredPaths.Count} IMAGE ASSETS PRESENTED"
            + (_discoveredPaths.Count == covered ? "  /  COMPLETE" : "  /  REVIEW UNCLASSIFIED");
        _coverageLabel.AddThemeColorOverride(
            "font_color",
            _discoveredPaths.Count == covered ? new Color("68ad78") : new Color("d06a4f"));
    }

    private static void DiscoverAssets(string directoryPath, ICollection<string> results)
    {
        DirAccess? directory = DirAccess.Open(directoryPath);
        if (directory is null)
        {
            return;
        }

        directory.ListDirBegin();
        while (true)
        {
            string entry = directory.GetNext();
            if (string.IsNullOrEmpty(entry))
            {
                break;
            }

            if (entry.StartsWith('.'))
            {
                continue;
            }

            string path = $"{directoryPath}/{entry}";
            if (directory.CurrentIsDir())
            {
                DiscoverAssets(path, results);
            }
            else if (IsImagePath(path))
            {
                results.Add(path);
            }
        }

        directory.ListDirEnd();
    }

    private static bool IsImagePath(string path)
    {
        string extension = System.IO.Path.GetExtension(path);
        return extension.Equals(".svg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".png", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".webp", StringComparison.OrdinalIgnoreCase);
    }

    private static string ShortPath(string path)
    {
        const string prefix = "res://assets/";
        return path.StartsWith(prefix, StringComparison.Ordinal)
            ? path[prefix.Length..]
            : path;
    }

    private sealed record ResourceSpec(string Name, string IconPath, string SheetPath, Color Color);
    private sealed record NamedAsset(string Name, string Path, Color Color);
    private sealed record NamedPath(string Name, string Path);
    private sealed record InputAsset(string Name, string Path, string BbCode);
}
