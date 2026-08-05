using Godot;
using MedievalCardGame.Application;

namespace MedievalCardGame.UI;

public partial class MainMenu : Control
{
    public event Action? ContinueRequested;
    public event Action? NewRunRequested;

    public bool ContinueAvailable { get; set; }
    public string StatusText { get; set; } = string.Empty;

    private VBoxContainer _mainChoices = null!;
    private PanelContainer _optionsPanel = null!;
    private Button _continueButton = null!;
    private Button _newRunButton = null!;
    private Button _optionsButton = null!;
    private Button _backButton = null!;
    private CheckButton _fullscreenToggle = null!;
    private CheckButton _reduceMotionToggle = null!;
    private Label _statusLabel = null!;

    public override void _Ready()
    {
        _mainChoices = GetNode<VBoxContainer>("%MainChoices");
        _optionsPanel = GetNode<PanelContainer>("%OptionsPanel");
        _continueButton = GetNode<Button>("%ContinueButton");
        _newRunButton = GetNode<Button>("%NewRunButton");
        _optionsButton = GetNode<Button>("%OptionsButton");
        _backButton = GetNode<Button>("%OptionsBackButton");
        _fullscreenToggle = GetNode<CheckButton>("%FullscreenToggle");
        _reduceMotionToggle = GetNode<CheckButton>("%ReduceMotionToggle");
        _statusLabel = GetNode<Label>("%MenuStatusLabel");

        _continueButton.Visible = ContinueAvailable;
        _continueButton.CustomMinimumSize = new Vector2(0.0f, 78.0f);
        _newRunButton.CustomMinimumSize = new Vector2(0.0f, ContinueAvailable ? 54.0f : 78.0f);
        _statusLabel.Text = StatusText;
        _statusLabel.GetParent<Control>().Visible = !string.IsNullOrWhiteSpace(StatusText);
        _fullscreenToggle.ButtonPressed = GameSettings.Fullscreen;
        _reduceMotionToggle.ButtonPressed = GameSettings.ReduceMotion;

        _continueButton.Pressed += () => ContinueRequested?.Invoke();
        _newRunButton.Pressed += () => NewRunRequested?.Invoke();
        _optionsButton.Pressed += ShowOptions;
        _backButton.Pressed += HideOptions;
        _fullscreenToggle.Toggled += GameSettings.SetFullscreen;
        _reduceMotionToggle.Toggled += GameSettings.SetReduceMotion;
    }

    private void ShowOptions()
    {
        _mainChoices.Visible = false;
        _optionsPanel.Visible = true;
    }

    private void HideOptions()
    {
        _optionsPanel.Visible = false;
        _mainChoices.Visible = true;
    }
}
