using Godot;
using MedievalCardGame.Application;
using MedievalCardGame.Diagnostics;
using MedievalCardGame.Domain;
using MedievalCardGame.Persistence;

namespace MedievalCardGame.UI;

public partial class MainMenu : Control
{
    public event Action? ContinueRequested;
    public event Action? NewRunRequested;
    public event Action? AbandonRunRequested;
    public event Action? DevToolsRequested;
    public event Action? ExitRequested;

    public bool ContinueAvailable { get; set; }
    public ContinueRunInfo? ContinueRunInfo { get; set; }
    public bool FocusDevToolsOnReady { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public PlayerProfile Profile { get; set; } = PlayerProfile.Empty;

    private VBoxContainer _mainChoices = null!;
    private PanelContainer _optionsPanel = null!;
    private PanelContainer _historyPanel = null!;
    private Button _continueButton = null!;
    private Button _newRunButton = null!;
    private Button _optionsButton = null!;
    private Button _historyButton = null!;
    private Button _devToolsButton = null!;
    private Button _exitButton = null!;
    private Button _backButton = null!;
    private Button _historyBackButton = null!;
    private Button _resetSettingsButton = null!;
    private Button _abandonRunButton = null!;
    private Button _keepRunButton = null!;
    private Button _confirmAbandonButton = null!;
    private CheckButton _tutorialToggle = null!;
    private CheckButton _fullscreenToggle = null!;
    private OptionButton _previewResolutionOption = null!;
    private CheckButton _showIndicatorNamesToggle = null!;
    private CheckButton _reduceMotionToggle = null!;
    private CheckButton _tapToAdvanceToggle = null!;
    private Control _abandonRunConfirmation = null!;
    private Label _statusLabel = null!;
    private ProgressBar _profileProgressBar = null!;
    private Label _profileLevelLabel = null!;
    private Label _profileXpLabel = null!;
    private Control _activeRunIdentity = null!;
    private DynastyShield _activeRunShield = null!;
    private Label _activeRunLabel = null!;
    private VBoxContainer _historyEntries = null!;
    private RichTextLabel _navigationHint = null!;
    private BaseButton[] _mainControls = Array.Empty<BaseButton>();
    private BaseButton[] _optionsControls = Array.Empty<BaseButton>();

    public override void _Ready()
    {
        _mainChoices = GetNode<VBoxContainer>("%MainChoices");
        _optionsPanel = GetNode<PanelContainer>("%OptionsPanel");
        _historyPanel = GetNode<PanelContainer>("%HistoryPanel");
        _continueButton = GetNode<Button>("%ContinueButton");
        _newRunButton = GetNode<Button>("%NewRunButton");
        _optionsButton = GetNode<Button>("%OptionsButton");
        _historyButton = GetNode<Button>("%HistoryButton");
        _devToolsButton = GetNode<Button>("%DevToolsButton");
        _exitButton = GetNode<Button>("%ExitButton");
        _backButton = GetNode<Button>("%OptionsBackButton");
        _historyBackButton = GetNode<Button>("%HistoryBackButton");
        _resetSettingsButton = GetNode<Button>("%ResetSettingsButton");
        _abandonRunButton = GetNode<Button>("%AbandonRunButton");
        _keepRunButton = GetNode<Button>("%KeepRunButton");
        _confirmAbandonButton = GetNode<Button>("%ConfirmAbandonButton");
        _tutorialToggle = GetNode<CheckButton>("%TutorialToggle");
        _fullscreenToggle = GetNode<CheckButton>("%FullscreenToggle");
        _previewResolutionOption = GetNode<OptionButton>("%PreviewResolutionOption");
        _showIndicatorNamesToggle = GetNode<CheckButton>("%ShowIndicatorNamesToggle");
        _reduceMotionToggle = GetNode<CheckButton>("%ReduceMotionToggle");
        _tapToAdvanceToggle = GetNode<CheckButton>("%TapToAdvanceToggle");
        _abandonRunConfirmation = GetNode<Control>("%AbandonRunConfirmation");
        _statusLabel = GetNode<Label>("%MenuStatusLabel");
        _profileProgressBar = GetNode<ProgressBar>("%ProfileProgressBar");
        _profileLevelLabel = GetNode<Label>("%ProfileLevelLabel");
        _profileXpLabel = GetNode<Label>("%ProfileXpLabel");
        _activeRunIdentity = GetNode<Control>("%ActiveRunIdentity");
        _activeRunShield = GetNode<DynastyShield>("%ActiveRunShield");
        _activeRunLabel = GetNode<Label>("%ActiveRunLabel");
        _historyEntries = GetNode<VBoxContainer>("%HistoryEntries");
        _navigationHint = GetNode<RichTextLabel>("%NavigationHint");
        _mainControls =
        [
            _continueButton,
            _abandonRunButton,
            _newRunButton,
            _historyButton,
            _optionsButton,
            _devToolsButton,
            _exitButton,
        ];
        _optionsControls =
        [
            _tutorialToggle,
            _fullscreenToggle,
            _previewResolutionOption,
            _showIndicatorNamesToggle,
            _reduceMotionToggle,
            _tapToAdvanceToggle,
            _resetSettingsButton,
            _backButton,
        ];

        _continueButton.Visible = ContinueAvailable;
        _abandonRunButton.Visible = ContinueAvailable;
        _newRunButton.Visible = !ContinueAvailable;
        _activeRunIdentity.Visible = ContinueAvailable && ContinueRunInfo is not null;
        if (ContinueRunInfo is not null)
        {
            _activeRunShield.SetDesign(ContinueRunInfo.ShieldDesign);
            _activeRunLabel.Text = $"CURRENT DYNASTY\nTURN {ContinueRunInfo.CurrentTurn}  ·  REIGN {ContinueRunInfo.Generation}";
        }
        _continueButton.CustomMinimumSize = new Vector2(0.0f, 78.0f);
        _newRunButton.CustomMinimumSize = new Vector2(0.0f, 78.0f);
        _statusLabel.Text = StatusText;
        _statusLabel.GetParent<Control>().Visible = !string.IsNullOrWhiteSpace(StatusText);
        _devToolsButton.Visible = OS.IsDebugBuild();
        _historyButton.Disabled = Profile.CompletedDynasties.Count == 0;
        UpdateProfileDisplay();
        UpdateHistoryText();
        InputMethodTracker.Initialize();
        InputMethodTracker.Changed += OnInputMethodChanged;
        UpdateNavigationHint();
        SyncSettingsControls();

        _continueButton.Pressed += () => ContinueRequested?.Invoke();
        _newRunButton.Pressed += () => NewRunRequested?.Invoke();
        _optionsButton.Pressed += ShowOptions;
        _historyButton.Pressed += ShowHistory;
        _devToolsButton.Pressed += () => DevToolsRequested?.Invoke();
        _exitButton.Pressed += () => ExitRequested?.Invoke();
        _backButton.Pressed += HideOptions;
        _historyBackButton.Pressed += HideHistory;
        _resetSettingsButton.Pressed += ResetSettings;
        _abandonRunButton.Pressed += ShowAbandonRunConfirmation;
        _keepRunButton.Pressed += HideAbandonRunConfirmation;
        _confirmAbandonButton.Pressed += ConfirmAbandonRun;
        _tutorialToggle.Toggled += GameSettings.SetEnableTutorial;
        _fullscreenToggle.Toggled += GameSettings.SetFullscreen;
        _showIndicatorNamesToggle.Toggled += GameSettings.SetShowIndicatorNames;
        _reduceMotionToggle.Toggled += GameSettings.SetReduceMotion;
        _tapToAdvanceToggle.Toggled += GameSettings.SetTapToAdvanceResults;
        _previewResolutionOption.ItemSelected += OnPreviewResolutionSelected;

        ConfigureFocusStyle();
        Control initialFocus = FocusDevToolsOnReady && _devToolsButton.Visible
            ? _devToolsButton
            : ContinueAvailable ? _continueButton : _newRunButton;
        GrabFocusDeferred(initialFocus);
    }

    public override void _ExitTree()
    {
        InputMethodTracker.Changed -= OnInputMethodChanged;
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
        NavigateBack();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMGoBackRequest)
        {
            Callable.From(NavigateBack).CallDeferred();
        }
    }

    private void NavigateBack()
    {
        if (_abandonRunConfirmation.Visible)
        {
            HideAbandonRunConfirmation();
        }
        else if (_optionsPanel.Visible)
        {
            HideOptions();
        }
        else if (_historyPanel.Visible)
        {
            HideHistory();
        }
        else
        {
            ExitRequested?.Invoke();
        }
    }

    private void SyncSettingsControls()
    {
        _tutorialToggle.SetPressedNoSignal(GameSettings.EnableTutorial);
        _fullscreenToggle.SetPressedNoSignal(GameSettings.Fullscreen);
        _previewResolutionOption.Clear();
        _previewResolutionOption.AddItem("Desktop (1280 x 720)", (int)PreviewResolution.Desktop);
        _previewResolutionOption.AddItem("Phone (675 x 1200)", (int)PreviewResolution.Phone);
        _previewResolutionOption.Select((int)GameSettings.CurrentPreviewResolution);
        _showIndicatorNamesToggle.SetPressedNoSignal(GameSettings.ShowIndicatorNames);
        _reduceMotionToggle.SetPressedNoSignal(GameSettings.ReduceMotion);
        _tapToAdvanceToggle.SetPressedNoSignal(GameSettings.TapToAdvanceResults);
    }

    private void ResetSettings()
    {
        if (!GameSettings.ResetToDefaults(out string error))
        {
            GameLog.Warning("SETTINGS", error);
        }

        SyncSettingsControls();
    }

    private static void OnPreviewResolutionSelected(long selected)
    {
        GameSettings.SetPreviewResolution((PreviewResolution)selected);
    }

    private void ConfirmAbandonRun()
    {
        _abandonRunConfirmation.Visible = false;
        SetMainFocusEnabled(true);
        AbandonRunRequested?.Invoke();
    }

    private void ShowOptions()
    {
        _mainChoices.Visible = false;
        _optionsPanel.Visible = true;
        GrabFocusDeferred(_tutorialToggle);
    }

    private void HideOptions()
    {
        _optionsPanel.Visible = false;
        _mainChoices.Visible = true;
        GrabFocusDeferred(_optionsButton);
    }

    private void ShowHistory()
    {
        _mainChoices.Visible = false;
        _historyPanel.Visible = true;
        GrabFocusDeferred(_historyBackButton);
    }

    private void HideHistory()
    {
        _historyPanel.Visible = false;
        _mainChoices.Visible = true;
        GrabFocusDeferred(_historyButton);
    }

    private void ShowAbandonRunConfirmation()
    {
        SetMainFocusEnabled(false);
        _abandonRunConfirmation.Visible = true;
        GrabFocusDeferred(_keepRunButton);
    }

    private void HideAbandonRunConfirmation()
    {
        _abandonRunConfirmation.Visible = false;
        SetMainFocusEnabled(true);
        GrabFocusDeferred(_abandonRunButton);
    }

    private void SetMainFocusEnabled(bool enabled)
    {
        FocusModeEnum focusMode = enabled ? FocusModeEnum.All : FocusModeEnum.None;
        foreach (BaseButton control in _mainControls)
        {
            control.FocusMode = focusMode;
        }
    }

    private void ConfigureFocusStyle()
    {
        StyleBoxFlat focusStyle = new()
        {
            BgColor = Colors.Transparent,
            BorderColor = new Color("f0c46d"),
            BorderWidthLeft = 3,
            BorderWidthTop = 3,
            BorderWidthRight = 3,
            BorderWidthBottom = 3,
            CornerRadiusTopLeft = 10,
            CornerRadiusTopRight = 10,
            CornerRadiusBottomRight = 10,
            CornerRadiusBottomLeft = 10,
        };

        BaseButton[] focusableControls =
        [
            .. _mainControls,
            .. _optionsControls,
            _keepRunButton,
            _confirmAbandonButton,
            _historyBackButton,
        ];
        foreach (BaseButton control in focusableControls)
        {
            control.AddThemeStyleboxOverride("focus", focusStyle);
        }
    }

    private static void GrabFocusDeferred(Control control)
    {
        Callable.From(control.GrabFocus).CallDeferred();
    }

    private void OnInputMethodChanged(InputMethodKind inputMethod)
    {
        UpdateNavigationHint();
    }

    private void UpdateNavigationHint()
    {
        string hint = InputMethodTracker.Current switch
        {
            InputMethodKind.Pointer => $"{InputGlyphs.PointerDrag()} Click to select",
            InputMethodKind.Touch => $"{InputGlyphs.TouchDrag()} Tap to select",
            InputMethodKind.Gamepad => $"{InputGlyphs.GamepadDirections()} Navigate   "
                + $"{InputGlyphs.FaceSouth()} Select   "
                + $"{InputGlyphs.FaceEast()} Back",
            _ => $"{InputGlyphs.ArrowKeys()} Navigate   "
                + $"{InputGlyphs.Enter()} Select   "
                + $"{InputGlyphs.Escape()} Back",
        };
        _navigationHint.Text = InputGlyphs.Center(hint);
    }

    private void UpdateProfileDisplay()
    {
        LevelProgress progress = Profile.LevelProgress;
        _profileProgressBar.MaxValue = progress.RequiredLevelXp;
        _profileProgressBar.Value = progress.CurrentLevelXp;
        _profileLevelLabel.Text = $"LV {progress.Level}";
        _profileXpLabel.Text = $"{Profile.LifetimeXp:N0} LIFETIME XP";
        _profileProgressBar.TooltipText =
            $"{progress.CurrentLevelXp:N0} of {progress.RequiredLevelXp:N0} XP toward Level {progress.Level + 1}";
    }

    private void UpdateHistoryText()
    {
        if (Profile.CompletedDynasties.Count == 0)
        {
            Label emptyLabel = new()
            {
                Text = "No completed dynasties yet.",
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            emptyLabel.AddThemeColorOverride("font_color", new Color("d1bea0"));
            emptyLabel.AddThemeFontSizeOverride("font_size", 16);
            _historyEntries.AddChild(emptyLabel);
            return;
        }

        foreach ((CompletedDynasty dynasty, int reverseIndex) in Profile.CompletedDynasties
                     .Reverse()
                     .Select((dynasty, index) => (dynasty, index)))
        {
            int dynastyNumber = Profile.CompletedDynasties.Count - reverseIndex;
            _historyEntries.AddChild(CreateHistoryEntry(dynasty, dynastyNumber));
        }
    }

    private static Control CreateHistoryEntry(CompletedDynasty dynasty, int dynastyNumber)
    {
        PanelContainer panel = new();
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color("17110e"),
            BorderColor = new Color("5c4328"),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 10,
            CornerRadiusTopRight = 10,
            CornerRadiusBottomRight = 10,
            CornerRadiusBottomLeft = 10,
        });

        MarginContainer margin = new();
        margin.AddThemeConstantOverride("margin_left", 12);
        margin.AddThemeConstantOverride("margin_top", 10);
        margin.AddThemeConstantOverride("margin_right", 12);
        margin.AddThemeConstantOverride("margin_bottom", 10);
        panel.AddChild(margin);

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 12);
        margin.AddChild(row);
        DynastyShield shield = new()
        {
            Name = "DynastyShield",
            CustomMinimumSize = new Vector2(64.0f, 64.0f),
        };
        shield.SetDesign(dynasty.ShieldDesign);
        row.AddChild(shield);

        string lifespans = string.Join(" → ", dynasty.RulerLifespans);
        string ending = dynasty.EndKind == DynastyEndKind.Abandoned
            ? "ABANDONED"
            : "DYNASTY ENDED";
        Label text = new()
        {
            Text = $"DYNASTY {dynastyNumber} · {ending} · {dynasty.CompletedAtUtc:yyyy-MM-dd}\n"
                + $"{lifespans}\n"
                + $"{dynasty.TotalDecrees} decrees ×{DynastyProgression.XpPerDecree} XP "
                + $"×{dynasty.RulerCount} = {dynasty.AwardedXp:N0} XP",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        text.AddThemeColorOverride("font_color", new Color("d1bea0"));
        text.AddThemeFontSizeOverride("font_size", 14);
        row.AddChild(text);
        return panel;
    }
}
