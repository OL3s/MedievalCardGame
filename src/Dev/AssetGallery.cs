using Godot;
using MedievalCardGame.Content;
using MedievalCardGame.Data;
using MedievalCardGame.Domain;
using MedievalCardGame.UI;

namespace MedievalCardGame.Dev;

public partial class AssetGallery : Control
{
    public ContentCatalog? Catalog { get; set; }

    private static readonly int[] PowerBandValues =
    {
        KingdomState.MinimumNormalFactionPower,
        FactionBands.WeakPowerMinimum,
        FactionBands.EstablishedPowerMinimum,
        FactionBands.StrongPowerMinimum,
        FactionBands.DominantPowerMinimum,
    };

    private static readonly int[] LoyaltyValues =
    {
        KingdomState.MinimumNormalFactionLoyalty,
        FactionBands.OpposedLoyaltyMinimum,
        FactionBands.UncertainLoyaltyMinimum,
        FactionBands.SupportiveLoyaltyMinimum,
        FactionBands.DevotedLoyaltyMinimum,
    };

    private static readonly ConsequenceSpec[] ConsequenceStates =
    {
        new("Loss III", -20, 3),
        new("Loss II", -10, 2),
        new("Loss I", -5, 1),
        new("Gain I", 5, 1),
        new("Gain II", 10, 2),
        new("Gain III", 20, 3),
    };

    private static readonly OverflowPreviewSpec[] OverflowPreviewStates =
    {
        new("Enter debt", 0, -50),
        new("Deepen debt", -50, -25),
        new("Recover debt", -50, 25),
        new("Enter overcharge", 100, 50),
        new("Deepen overcharge", 150, 25),
        new("Spend overcharge", 150, -25),
    };

    private static readonly OverflowTierSpec[] OverflowTierStates =
    {
        new("Debt I", -25),
        new("Debt II", -50),
        new("Debt III", -75),
        new("Debt IV", -100),
        new("Overcharge I", 125),
        new("Overcharge II", 150),
        new("Overcharge III", 175),
        new("Overcharge IV", 200),
    };

    private static readonly OverflowTierSpec[] OverflowContrastStates =
    {
        new("Debt II", -50),
        new("Overcharge II", 150),
    };

    private static readonly NamedPath[] Changes =
    {
        new("Really negative", "res://assets/icons/changes/really-negative.svg"),
        new("Negative", "res://assets/icons/changes/negative.svg"),
        new("Neutral", "res://assets/icons/changes/neutral.svg"),
        new("Positive", "res://assets/icons/changes/positive.svg"),
        new("Really positive", "res://assets/icons/changes/really-positive.svg"),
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

    public int MaximumExportScroll
    {
        get
        {
            VScrollBar scrollBar = _scroll.GetVScrollBar();
            return Mathf.Max(0, Mathf.CeilToInt(scrollBar.MaxValue - scrollBar.Page));
        }
    }

    public int ExportPageHeight => Mathf.Max(1, Mathf.FloorToInt(_scroll.Size.Y));

    public IReadOnlyList<string> GetExportManifestLines()
    {
        List<string> lines = new()
        {
            $"image_assets={_presentedPaths.Count}/{_discoveredPaths.Count}",
            $"sections={_sectionAnchors.Count}",
        };
        for (int index = 0; index < _categorySelect.ItemCount; index++)
        {
            lines.Add($"section_{index + 1:000}={_categorySelect.GetItemText(index)}");
        }

        return lines;
    }

    public override void _Ready()
    {
        DiscoverAssets("res://assets", _discoveredPaths);
        _discoveredPaths.Sort(StringComparer.Ordinal);
        BuildShell();
        BuildDynastyShields();
        BuildResourceSheets();
        BuildIndicatorFocusStates();
        BuildResourceConsequences();
        BuildResourceOverflowStates();
        BuildResourceOverflowPreviews();
        BuildStandaloneResources();
        BuildFactions();
        BuildPowerBands();
        BuildLoyalty();
        BuildLoyaltyConsequences();
        BuildPowerConsequences();
        BuildPowerOverflowStates();
        BuildPowerOverflowPreviews();
        BuildDecks();
        BuildChanges();
        BuildInputGlyphs();
        BuildUnclassifiedAssets();
        UpdateCoverage();
        RefreshPreviewGrounds();
        InputMethodTracker.Initialize();
        Callable.From(_backButton.GrabFocus).CallDeferred();
    }

    private void BuildDynastyShields()
    {
        VBoxContainer section = CreateSection(
            "DYNASTY HERALDRY",
            $"Deterministic production shields derived from run IDs. "
                + $"{DynastyHeraldry.CombinationCount:N0} readable version-{DynastyHeraldry.Version} combinations.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);

        for (int index = 0; index < Enum.GetValues<HeraldicCharge>().Length; index++)
        {
            HeraldicColor fieldColor = (HeraldicColor)(index % Enum.GetValues<HeraldicColor>().Length);
            HeraldicColor chargeColor = fieldColor < HeraldicColor.Crimson
                ? (HeraldicColor)(4 + (index % 8))
                : (HeraldicColor)(index % 4);
            DynastyShieldDesign design = new(
                (ShieldShape)(index % Enum.GetValues<ShieldShape>().Length),
                (ShieldPattern)(index % Enum.GetValues<ShieldPattern>().Length),
                fieldColor,
                (HeraldicCharge)index,
                chargeColor);
            DynastyShield shield = new()
            {
                CustomMinimumSize = new Vector2(112.0f, 112.0f),
            };
            shield.SetDesign(design);
            flow.AddChild(CreatePreviewCard(
                design.Charge.ToString(),
                shield,
                $"generated:shield-v{DynastyHeraldry.Version}",
                new Vector2(175.0f, 175.0f)));
        }

        section.AddChild(DevUi.Label("RUN CONTEXT SIZES", 17, DevUi.Gold));
        HFlowContainer sizes = CreateFlow();
        section.AddChild(sizes);
        DynastyShieldDesign contextDesign = DynastyHeraldry.Generate(
            "01234567-89ab-cdef-0123-456789abcdef");
        foreach ((string name, float size) in new[]
                 {
                     ("Gameplay / 50", 50.0f),
                     ("History / 64", 64.0f),
                     ("Run End / 116", 116.0f),
                 })
        {
            DynastyShield shield = new()
            {
                CustomMinimumSize = Vector2.One * size,
            };
            shield.SetDesign(contextDesign);
            sizes.AddChild(CreatePreviewCard(
                name,
                shield,
                $"generated:shield-v{DynastyHeraldry.Version}",
                new Vector2(175.0f, 175.0f)));
        }

        section.AddChild(DevUi.Label("SHAPE × FIELD PATTERN MATRIX", 17, DevUi.Gold));
        HFlowContainer matrix = CreateFlow();
        section.AddChild(matrix);
        foreach (ShieldShape shape in Enum.GetValues<ShieldShape>())
        {
            foreach (ShieldPattern pattern in Enum.GetValues<ShieldPattern>())
            {
                DynastyShield shield = new()
                {
                    CustomMinimumSize = new Vector2(72.0f, 72.0f),
                };
                shield.SetDesign(new DynastyShieldDesign(
                    shape,
                    pattern,
                    HeraldicColor.Gold,
                    HeraldicCharge.Crown,
                    HeraldicColor.Navy));
                matrix.AddChild(CreatePreviewCard(
                    $"{shape} / {pattern}",
                    shield,
                    $"generated:shield-v{DynastyHeraldry.Version}",
                    new Vector2(145.0f, 150.0f)));
            }
        }

        section.AddChild(DevUi.Label("EDGE-SAFE CHARGE MATRIX", 17, DevUi.Gold));
        HFlowContainer edgeMatrix = CreateFlow();
        section.AddChild(edgeMatrix);
        HeraldicCharge[] broadCharges =
        [
            HeraldicCharge.Comet,
            HeraldicCharge.Fish,
            HeraldicCharge.Anchor,
            HeraldicCharge.Ship,
        ];
        foreach (ShieldShape shape in Enum.GetValues<ShieldShape>())
        {
            foreach (HeraldicCharge charge in broadCharges)
            {
                DynastyShield shield = new()
                {
                    CustomMinimumSize = new Vector2(72.0f, 72.0f),
                };
                shield.SetDesign(new DynastyShieldDesign(
                    shape,
                    ShieldPattern.Saltire,
                    HeraldicColor.PaleBlue,
                    charge,
                    HeraldicColor.Crimson));
                edgeMatrix.AddChild(CreatePreviewCard(
                    $"{shape} / {charge}",
                    shield,
                    $"generated:shield-v{DynastyHeraldry.Version}",
                    new Vector2(145.0f, 150.0f)));
            }
        }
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

    public void PrepareExport()
    {
        SnapIndicatorTransitions(this);
        _backButton.ReleaseFocus();
    }

    public void SetExportScroll(int value)
    {
        _scroll.ScrollVertical = Mathf.Clamp(value, 0, MaximumExportScroll);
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

        foreach (KingdomResourceId resourceId in Enum.GetValues<KingdomResourceId>())
        {
            string displayName = resourceId.ToString();
            string sheetPath = HudAssets.GetResourceSheetPath(resourceId);
            Color color = HudAssets.GetResourceColor(resourceId);
            section.AddChild(DevUi.Label(displayName.ToUpperInvariant(), 19, color));
            Texture2D? texture = LoadTexture(sheetPath);
            _presentedPaths.Add(sheetPath);

            ScrollContainer stripScroll = new()
            {
                CustomMinimumSize = new Vector2(0.0f, 174.0f),
                HorizontalScrollMode = ScrollContainer.ScrollMode.Auto,
                VerticalScrollMode = ScrollContainer.ScrollMode.Disabled,
            };
            DevPreviewPanel stripPanel = CreatePreviewPanel(new Vector2(690.0f, 162.0f));
            stripPanel.TooltipText = sheetPath;
            stripPanel.AddChild(CreateTexturePreview(texture, new Vector2(640.0f, 128.0f)));
            stripScroll.AddChild(stripPanel);
            section.AddChild(stripScroll);

            HFlowContainer frames = CreateFlow();
            section.AddChild(frames);
            foreach (ResourceBand band in Enum.GetValues<ResourceBand>())
            {
                ResourceIndicator indicator = new();
                indicator.Configure(displayName, texture, color);
                indicator.SetValue(ResourceBands.GetMinimum(band));
                frames.AddChild(CreatePreviewCard(
                    band.ToString(),
                    indicator,
                    sheetPath,
                    new Vector2(154.0f, 154.0f)));
            }
        }
    }

    private void BuildResourceConsequences()
    {
        VBoxContainer section = CreateSection(
            "RESOURCE CONSEQUENCE PREVIEWS",
            "Every realm asset with the same directional one-third, two-thirds, and full-segment production previews used by factions.");

        foreach (KingdomResourceId resourceId in Enum.GetValues<KingdomResourceId>())
        {
            string displayName = resourceId.ToString();
            string sheetPath = HudAssets.GetResourceSheetPath(resourceId);
            Color color = HudAssets.GetResourceColor(resourceId);
            section.AddChild(DevUi.Label(displayName.ToUpperInvariant(), 19, color));
            HFlowContainer flow = CreateFlow();
            section.AddChild(flow);
            Texture2D? texture = LoadTexture(sheetPath);

            foreach (ConsequenceSpec consequence in ConsequenceStates)
            {
                ResourceIndicator indicator = new();
                indicator.Configure(displayName, texture, color);
                indicator.SetValue(50);
                indicator.SetConsequencePreview(
                    consequence.Delta,
                    $"Expected: {consequence.Name}");
                flow.AddChild(CreatePreviewCard(
                    $"{consequence.Name} / {consequence.Magnitude}/3 segment",
                    indicator,
                    sheetPath,
                    new Vector2(185.0f, 172.0f)));
            }
        }
    }

    private void BuildIndicatorFocusStates()
    {
        VBoxContainer section = CreateSection(
            "INDICATOR FOCUS STATES",
            "Default, focused, and unfocused production presentation for faction and resource indicators.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);
        Texture2D?[] loyaltyTextures = LoadLoyaltyTextures();
        string factionPath = HudAssets.GetFactionIconPath(FactionId.Military);
        string resourcePath = HudAssets.GetResourceSheetPath(KingdomResourceId.Food);

        foreach (ConsequenceFocusState state in Enum.GetValues<ConsequenceFocusState>())
        {
            FactionIndicator faction = new();
            faction.Configure(
                "Military",
                LoadTexture(factionPath),
                HudAssets.GetFactionColor(FactionId.Military),
                loyaltyTextures);
            faction.SetState(50, KingdomState.NeutralFactionLoyalty);
            faction.SetFocusState(state);
            flow.AddChild(CreatePreviewCard(
                $"Faction / {state}",
                faction,
                factionPath,
                new Vector2(185.0f, 205.0f)));

            ResourceIndicator resource = new();
            resource.Configure(
                "Food",
                LoadTexture(resourcePath),
                HudAssets.GetResourceColor(KingdomResourceId.Food));
            resource.SetValue(50);
            resource.SetFocusState(state);
            flow.AddChild(CreatePreviewCard(
                $"Resource / {state}",
                resource,
                resourcePath,
                new Vector2(185.0f, 185.0f)));
        }
    }

    private void BuildResourceOverflowPreviews()
    {
        VBoxContainer section = CreateSection(
            "RESOURCE DEBT AND OVERCHARGE PREVIEWS",
            "Production previews entering, deepening, and recovering persistent debt or overcharge.");

        foreach (KingdomResourceId resourceId in Enum.GetValues<KingdomResourceId>())
        {
            string displayName = resourceId.ToString();
            string sheetPath = HudAssets.GetResourceSheetPath(resourceId);
            Color color = HudAssets.GetResourceColor(resourceId);
            section.AddChild(DevUi.Label(displayName.ToUpperInvariant(), 19, color));
            HFlowContainer flow = CreateFlow();
            section.AddChild(flow);
            Texture2D? texture = LoadTexture(sheetPath);

            foreach (OverflowPreviewSpec preview in OverflowPreviewStates)
            {
                ResourceIndicator indicator = new();
                indicator.Configure(displayName, texture, color);
                indicator.SetValue(preview.Value);
                indicator.SetConsequencePreview(
                    preview.Delta,
                    $"Expected: {preview.Name}");
                flow.AddChild(CreatePreviewCard(
                    $"{preview.Name} / {preview.Value} to {preview.Value + preview.Delta}",
                    indicator,
                    sheetPath,
                    new Vector2(185.0f, 172.0f)));
            }
        }
    }

    private void BuildResourceOverflowStates()
    {
        VBoxContainer section = CreateSection(
            "PERSISTENT RESOURCE DEBT AND OVERCHARGE",
            "All four exact debt and overcharge tiers through the production resource controls; block tags remain capped to zero through four.");

        foreach (KingdomResourceId resourceId in Enum.GetValues<KingdomResourceId>())
        {
            string displayName = resourceId.ToString();
            string sheetPath = HudAssets.GetResourceSheetPath(resourceId);
            Color color = HudAssets.GetResourceColor(resourceId);
            section.AddChild(DevUi.Label(displayName.ToUpperInvariant(), 19, color));
            HFlowContainer flow = CreateFlow();
            section.AddChild(flow);
            Texture2D? texture = LoadTexture(sheetPath);

            foreach (OverflowTierSpec tier in OverflowTierStates)
            {
                ResourceIndicator indicator = new();
                indicator.Configure(displayName, texture, color);
                indicator.SetValue(tier.Value);
                flow.AddChild(CreatePreviewCard(
                    $"{tier.Name} / {tier.Value}",
                    indicator,
                    sheetPath,
                    new Vector2(185.0f, 172.0f)));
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

        foreach (KingdomResourceId resourceId in Enum.GetValues<KingdomResourceId>())
        {
            string iconPath = HudAssets.GetResourceIconPath(resourceId);
            _presentedPaths.Add(iconPath);
            RichTextLabel preview = RichPreview(
                $"[center][img=32x32]{iconPath}[/img][/center]",
                new Vector2(100.0f, 62.0f));
            flow.AddChild(CreatePreviewCard(
                resourceId.ToString(),
                preview,
                iconPath,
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

        foreach (FactionId factionId in Enum.GetValues<FactionId>())
        {
            string iconPath = HudAssets.GetFactionIconPath(factionId);
            _presentedPaths.Add(iconPath);
            FactionIndicator indicator = new();
            indicator.Configure(
                factionId.ToString(),
                LoadTexture(iconPath),
                HudAssets.GetFactionColor(factionId),
                loyaltyTextures);
            indicator.SetState(50, KingdomState.NeutralFactionLoyalty);
            flow.AddChild(CreatePreviewCard(
                factionId.ToString(),
                indicator,
                iconPath,
                new Vector2(170.0f, 190.0f)));
        }
    }

    private void BuildPowerBands()
    {
        VBoxContainer section = CreateSection(
            "FACTION POWER BANDS",
            "All five domain-authored Power bands at their exact lower boundaries through the production faction control.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);
        Texture2D?[] loyaltyTextures = LoadLoyaltyTextures();
        string portraitPath = HudAssets.GetFactionIconPath(FactionId.Military);
        Texture2D? portrait = LoadTexture(portraitPath);

        for (int index = 0; index < PowerBandValues.Length; index++)
        {
            int power = PowerBandValues[index];
            FactionIndicator indicator = new();
            indicator.Configure(
                "Military",
                portrait,
                HudAssets.GetFactionColor(FactionId.Military),
                loyaltyTextures);
            indicator.SetState(power, KingdomState.NeutralFactionLoyalty);
            flow.AddChild(CreatePreviewCard(
                $"{FactionBands.GetPowerBand(power)} / {GetPowerRange(index)}",
                indicator,
                portraitPath,
                new Vector2(190.0f, 190.0f)));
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
        string portraitPath = HudAssets.GetFactionIconPath(FactionId.Military);
        Texture2D? portrait = LoadTexture(portraitPath);

        for (int index = 0; index < HudAssets.LoyaltyStateCount; index++)
        {
            string loyaltyPath = HudAssets.GetLoyaltyIconPath(index);
            _presentedPaths.Add(loyaltyPath);
            FactionIndicator indicator = new();
            indicator.Configure(
                "Military",
                portrait,
                HudAssets.GetFactionColor(FactionId.Military),
                loyaltyTextures);
            indicator.SetState(50, LoyaltyValues[index]);
            flow.AddChild(CreatePreviewCard(
                $"{HudAssets.GetLoyaltyName(index)} / {GetLoyaltyRange(index)}",
                indicator,
                loyaltyPath,
                new Vector2(170.0f, 190.0f)));
        }
    }

    private void BuildLoyaltyConsequences()
    {
        VBoxContainer section = CreateSection(
            "LOYALTY CONSEQUENCE PREVIEWS",
            "The current face with all three production gain and loss arrow magnitudes.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);
        Texture2D?[] loyaltyTextures = LoadLoyaltyTextures();
        string portraitPath = HudAssets.GetFactionIconPath(FactionId.Military);
        Texture2D? portrait = LoadTexture(portraitPath);

        foreach (ConsequenceSpec consequence in ConsequenceStates)
        {
            FactionIndicator indicator = new();
            indicator.Configure(
                "Military",
                portrait,
                HudAssets.GetFactionColor(FactionId.Military),
                loyaltyTextures);
            indicator.SetState(50, KingdomState.NeutralFactionLoyalty);
            indicator.SetConsequencePreview(
                null,
                consequence.Delta,
                $"Expected Loyalty: {consequence.Name}");
            flow.AddChild(CreatePreviewCard(
                $"{consequence.Name} / {consequence.Magnitude} arrow"
                    + (consequence.Magnitude == 1 ? string.Empty : "s"),
                indicator,
                HudAssets.GetLoyaltyIconPath(2),
                new Vector2(185.0f, 190.0f)));
        }
    }

    private void BuildPowerConsequences()
    {
        VBoxContainer section = CreateSection(
            "POWER CONSEQUENCE PREVIEWS",
            "Directional one-third, two-thirds, and full-segment production previews for gains and losses.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);
        Texture2D?[] loyaltyTextures = LoadLoyaltyTextures();
        string portraitPath = HudAssets.GetFactionIconPath(FactionId.Military);
        Texture2D? portrait = LoadTexture(portraitPath);

        foreach (ConsequenceSpec consequence in ConsequenceStates)
        {
            FactionIndicator indicator = new();
            indicator.Configure(
                "Military",
                portrait,
                HudAssets.GetFactionColor(FactionId.Military),
                loyaltyTextures);
            indicator.SetState(50, KingdomState.NeutralFactionLoyalty);
            indicator.SetConsequencePreview(
                consequence.Delta,
                null,
                $"Expected Power: {consequence.Name}");
            flow.AddChild(CreatePreviewCard(
                $"{consequence.Name} / {consequence.Magnitude}/3 segment",
                indicator,
                portraitPath,
                new Vector2(185.0f, 190.0f)));
        }
    }

    private void BuildPowerOverflowPreviews()
    {
        VBoxContainer section = CreateSection(
            "POWER DEBT AND OVERCHARGE PREVIEWS",
            "Production previews entering, deepening, and recovering persistent Strength debt or overcharge.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);
        Texture2D?[] loyaltyTextures = LoadLoyaltyTextures();
        string portraitPath = HudAssets.GetFactionIconPath(FactionId.Military);
        Texture2D? portrait = LoadTexture(portraitPath);

        foreach (OverflowPreviewSpec preview in OverflowPreviewStates)
        {
            FactionIndicator indicator = new();
            indicator.Configure(
                "Military",
                portrait,
                HudAssets.GetFactionColor(FactionId.Military),
                loyaltyTextures);
            indicator.SetState(preview.Value, KingdomState.NeutralFactionLoyalty);
            indicator.SetConsequencePreview(
                preview.Delta,
                null,
                $"Expected Power: {preview.Name}");
            flow.AddChild(CreatePreviewCard(
                $"{preview.Name} / {preview.Value} to {preview.Value + preview.Delta}",
                indicator,
                portraitPath,
                new Vector2(185.0f, 190.0f)));
        }
    }

    private void BuildPowerOverflowStates()
    {
        VBoxContainer section = CreateSection(
            "PERSISTENT POWER DEBT AND OVERCHARGE",
            "All four exact Strength debt and overcharge tiers while event-facing Power bands remain zero through four.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);
        Texture2D?[] loyaltyTextures = LoadLoyaltyTextures();
        string portraitPath = HudAssets.GetFactionIconPath(FactionId.Military);
        Texture2D? portrait = LoadTexture(portraitPath);

        foreach (OverflowTierSpec tier in OverflowTierStates)
        {
            FactionIndicator indicator = new();
            indicator.Configure(
                "Military",
                portrait,
                HudAssets.GetFactionColor(FactionId.Military),
                loyaltyTextures);
            indicator.SetState(tier.Value, KingdomState.NeutralFactionLoyalty);
            flow.AddChild(CreatePreviewCard(
                $"{tier.Name} / {tier.Value}",
                indicator,
                portraitPath,
                new Vector2(185.0f, 190.0f)));
        }

        section.AddChild(DevUi.Label("FACTION COLOR CONTRAST", 19, DevUi.Text));
        HFlowContainer contrastFlow = CreateFlow();
        section.AddChild(contrastFlow);
        foreach (FactionId factionId in Enum.GetValues<FactionId>())
        {
            string factionPath = HudAssets.GetFactionIconPath(factionId);
            Texture2D? factionPortrait = LoadTexture(factionPath);
            foreach (OverflowTierSpec tier in OverflowContrastStates)
            {
                FactionIndicator indicator = new();
                indicator.Configure(
                    factionId.ToString(),
                    factionPortrait,
                    HudAssets.GetFactionColor(factionId),
                    loyaltyTextures);
                indicator.SetState(tier.Value, KingdomState.NeutralFactionLoyalty);
                contrastFlow.AddChild(CreatePreviewCard(
                    $"{factionId} / {tier.Name}",
                    indicator,
                    factionPath,
                    new Vector2(185.0f, 190.0f)));
            }
        }
    }

    private void BuildDecks()
    {
        VBoxContainer section = CreateSection(
            "ACTIVE DECK ICONS",
            "Catalog-authored icons inside the same production DeckIconBadge used by gameplay.");
        HFlowContainer flow = CreateFlow();
        section.AddChild(flow);

        ContentCatalog? catalog = Catalog;
        if (catalog is null)
        {
            if (!ContentCatalogLoader.TryLoad(
                    ContentCatalogLoader.DefaultManifestPath,
                    out ContentCatalog? loadedCatalog,
                    out string error)
                || loadedCatalog is null)
            {
                section.AddChild(DevUi.Label(error, 16, DevUi.MutedText));
                return;
            }

            catalog = loadedCatalog;
        }

        foreach (DeckResource deck in catalog.Decks.Values.OrderBy(
                     deck => deck.Id,
                     StringComparer.Ordinal))
        {
            string iconPath = deck.Icon?.ResourcePath ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(iconPath))
            {
                _presentedPaths.Add(iconPath);
            }

            DeckIconBadge badge = DeckIconBadge.Create(deck.Icon, deck.DisplayName);
            flow.AddChild(CreatePreviewCard(
                deck.DisplayName,
                badge,
                iconPath,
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
            string goldIconPath = HudAssets.GetResourceIconPath(KingdomResourceId.Gold);
            RichTextLabel preview = RichPreview(
                $"[center][img=32x32]{goldIconPath}[/img]"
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

    private static string GetPowerRange(int index)
    {
        int minimum = PowerBandValues[index];
        int maximum = index + 1 < PowerBandValues.Length
            ? PowerBandValues[index + 1] - 1
            : int.MaxValue;
        return index == PowerBandValues.Length - 1
            ? $"{minimum} or higher"
            : $"{minimum}..{maximum}";
    }

    private static string GetLoyaltyRange(int index)
    {
        int minimum = LoyaltyValues[index];
        int maximum = index + 1 < LoyaltyValues.Length
            ? LoyaltyValues[index + 1] - 1
            : int.MaxValue;
        return index == LoyaltyValues.Length - 1
            ? $"{minimum} or higher"
            : $"{minimum}..{maximum}";
    }

    private Texture2D?[] LoadLoyaltyTextures()
    {
        Texture2D?[] textures = new Texture2D?[HudAssets.LoyaltyStateCount];
        for (int index = 0; index < HudAssets.LoyaltyStateCount; index++)
        {
            textures[index] = LoadTexture(HudAssets.GetLoyaltyIconPath(index));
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

    private static void SnapIndicatorTransitions(Node parent)
    {
        foreach (Node child in parent.GetChildren())
        {
            if (child is ConsequenceIndicator indicator)
            {
                indicator.SnapFocusTransition();
            }

            SnapIndicatorTransitions(child);
        }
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

    private sealed record NamedPath(string Name, string Path);
    private sealed record ConsequenceSpec(string Name, int Delta, int Magnitude);
    private sealed record OverflowPreviewSpec(string Name, int Value, int Delta);
    private sealed record OverflowTierSpec(string Name, int Value);
    private sealed record InputAsset(string Name, string Path, string BbCode);
}
