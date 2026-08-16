using Godot;
using MedievalCardGame.Application;
using MedievalCardGame.Domain;

namespace MedievalCardGame.UI;

public partial class RunEndScreen : Control
{
    public event Action? NewRunRequested;
    public event Action? MainMenuRequested;

    public RunFinalization? Finalization { get; set; }

    private const float XpAwardAnimationDuration = 1.8f;

    private Label _headingLabel = null!;
    private DynastyShield _dynastyShield = null!;
    private Label _reasonLabel = null!;
    private RichTextLabel _summaryLabel = null!;
    private Label _awardLabel = null!;
    private Label _lifetimeXpLabel = null!;
    private ProgressBar _levelProgressBar = null!;
    private Label _levelLabel = null!;
    private Label _warningLabel = null!;
    private Button _newRunButton = null!;
    private Button _mainMenuButton = null!;
    private RichTextLabel _navigationHint = null!;
    private long _startLifetimeXp;
    private long _targetLifetimeXp;
    private float _animationElapsed;

    public override void _Ready()
    {
        _headingLabel = GetNode<Label>("%RunEndHeading");
        _dynastyShield = GetNode<DynastyShield>("%DynastyShield");
        _reasonLabel = GetNode<Label>("%RunEndReason");
        _summaryLabel = GetNode<RichTextLabel>("%RunSummaryLabel");
        _awardLabel = GetNode<Label>("%AwardLabel");
        _lifetimeXpLabel = GetNode<Label>("%LifetimeXpLabel");
        _levelProgressBar = GetNode<ProgressBar>("%LevelProgressBar");
        _levelLabel = GetNode<Label>("%LevelLabel");
        _warningLabel = GetNode<Label>("%RunEndWarning");
        _newRunButton = GetNode<Button>("%NewRunButton");
        _mainMenuButton = GetNode<Button>("%MainMenuButton");
        _navigationHint = GetNode<RichTextLabel>("%NavigationHint");

        _newRunButton.Pressed += () => NewRunRequested?.Invoke();
        _mainMenuButton.Pressed += () => MainMenuRequested?.Invoke();
        InputMethodTracker.Initialize();
        InputMethodTracker.Changed += OnInputMethodChanged;
        UpdateNavigationHint();
        ConfigureFocusStyle();

        if (Finalization is null)
        {
            GD.PushError("RunEndScreen requires finalization data before entering the scene tree.");
            SetProcess(false);
            return;
        }

        PresentFinalization(Finalization);
        Control initialFocus = _newRunButton.Disabled ? _mainMenuButton : _newRunButton;
        Callable.From(initialFocus.GrabFocus).CallDeferred();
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
        MainMenuRequested?.Invoke();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMGoBackRequest)
        {
            Callable.From(() => MainMenuRequested?.Invoke()).CallDeferred();
        }
    }

    public override void _Process(double delta)
    {
        _animationElapsed = Mathf.Min(
            _animationElapsed + (float)delta,
            XpAwardAnimationDuration);
        float progress = _animationElapsed / XpAwardAnimationDuration;
        long animatedXp = _animationElapsed >= XpAwardAnimationDuration
            ? _targetLifetimeXp
            : decimal.ToInt64(decimal.Round(
                _startLifetimeXp
                    + ((_targetLifetimeXp - (decimal)_startLifetimeXp) * (decimal)progress),
                0,
                MidpointRounding.AwayFromZero));
        UpdateLevelProgress(animatedXp);
        if (_animationElapsed >= XpAwardAnimationDuration)
        {
            SetProcess(false);
        }
    }

    private void PresentFinalization(RunFinalization finalization)
    {
        _dynastyShield.SetDesign(finalization.Summary.ShieldDesign);
        _headingLabel.Text = finalization.Kind == DynastyEndKind.GameOver
            ? "DYNASTY ENDED"
            : "RUN ABANDONED";
        _reasonLabel.Text = finalization.Kind == DynastyEndKind.GameOver
            ? finalization.Reason
            : "The crown is set aside and this dynasty enters the chronicles.";

        string reigns = string.Join(
            "\n",
            finalization.Summary.RulerLifespans.Select((lifespan, index) =>
                $"RULER {index + 1}   {lifespan:N0} DECREES"));
        _summaryLabel.Text = $"{reigns}\n\n"
            + $"TOTAL   {finalization.Summary.TotalDecrees:N0} DECREES\n"
            + $"DECREE VALUE   {DynastyProgression.XpPerDecree} XP\n"
            + $"DYNASTY MULTIPLIER   ×{finalization.Summary.RulerCount}";

        _awardLabel.Text = !finalization.AwardPersisted
            ? $"{finalization.Summary.AwardedXp:N0} XP NOT SAVED"
            : finalization.NewlyAwarded
                ? $"+{finalization.Summary.AwardedXp:N0} XP"
                : $"{finalization.Summary.AwardedXp:N0} XP ALREADY RECORDED";
        _warningLabel.Text = finalization.Warning;
        _warningLabel.Visible = !string.IsNullOrWhiteSpace(finalization.Warning);
        _newRunButton.Disabled = !finalization.AwardPersisted;

        _startLifetimeXp = finalization.PreviousProfile.LifetimeXp;
        _targetLifetimeXp = finalization.UpdatedProfile.LifetimeXp;
        bool animate = !GameSettings.ReduceMotion && _targetLifetimeXp != _startLifetimeXp;
        UpdateLevelProgress(animate ? _startLifetimeXp : _targetLifetimeXp);
        SetProcess(animate);
    }

    private void UpdateLevelProgress(long lifetimeXp)
    {
        LevelProgress progress = DynastyProgression.GetLevelProgress(lifetimeXp);
        _levelProgressBar.MaxValue = progress.RequiredLevelXp;
        _levelProgressBar.Value = progress.CurrentLevelXp;
        _levelLabel.Text = $"LV {progress.Level}";
        _lifetimeXpLabel.Text = $"{lifetimeXp:N0} LIFETIME XP";
        _levelProgressBar.TooltipText =
            $"{progress.CurrentLevelXp:N0} of {progress.RequiredLevelXp:N0} XP toward Level {progress.Level + 1}";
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
        _newRunButton.AddThemeStyleboxOverride("focus", focusStyle);
        _mainMenuButton.AddThemeStyleboxOverride("focus", focusStyle);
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
                + $"{InputGlyphs.FaceEast()} Menu",
            _ => $"{InputGlyphs.ArrowKeys()} Navigate   "
                + $"{InputGlyphs.Enter()} Select   "
                + $"{InputGlyphs.Escape()} Menu",
        };
        _navigationHint.Text = InputGlyphs.Center(hint);
    }
}
