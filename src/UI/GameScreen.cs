using Godot;
using MedievalCardGame.Content;
using MedievalCardGame.Data;
using MedievalCardGame.Domain;
using MedievalCardGame.Systems;

namespace MedievalCardGame.UI;

public partial class GameScreen : Control
{
    private readonly Dictionary<FactionId, FactionView> _factionViews = new();
    private readonly Dictionary<KingdomResourceId, ResourceView> _resourceViews = new();
    private readonly List<ChoiceHintView> _choiceHints = new();

    private HBoxContainer _factionBar = null!;
    private HBoxContainer _deckBar = null!;
    private HBoxContainer _resourceBar = null!;
    private Control _choiceHintLayer = null!;
    private EventCard _eventCard = null!;
    private Label _runLabel = null!;
    private PanelContainer _resultPanel = null!;
    private Label _resultLabel = null!;
    private Button _restartButton = null!;
    private GameSession _session = null!;
    private IReadOnlyList<Vector2> _choiceDirections = Array.Empty<Vector2>();
    private bool _resolvingChoice;

    public override void _Ready()
    {
        _factionBar = GetNode<HBoxContainer>("%FactionHBox");
        _deckBar = GetNode<HBoxContainer>("%ActiveDeckHBox");
        _resourceBar = GetNode<HBoxContainer>("%ResourceHBox");
        _choiceHintLayer = GetNode<Control>("%ChoiceHintLayer");
        _eventCard = GetNode<EventCard>("%EventCard");
        _runLabel = GetNode<Label>("%RunLabel");
        _resultPanel = GetNode<PanelContainer>("%ResultPanel");
        _resultLabel = GetNode<Label>("%ResultLabel");
        _restartButton = GetNode<Button>("%RestartButton");

        BuildFactionBar();
        BuildResourceBar();

        _eventCard.ChoiceCommitted += OnChoiceCommitted;
        _eventCard.ChoicePreviewChanged += OnChoicePreviewChanged;
        _choiceHintLayer.Resized += LayoutChoiceHints;
        _restartButton.Pressed += StartNewGame;

        StartNewGame();
    }

    private void StartNewGame()
    {
        _session = new GameSession(DemoContent.CreateInitialState());
        _resolvingChoice = false;
        _resultPanel.Visible = false;
        _restartButton.Visible = false;

        if (_session.DrawNextEvent())
        {
            PresentCurrentEvent();
        }
        else
        {
            ShowStalledState();
        }

        RefreshStateDisplay();
    }

    private async void OnChoiceCommitted(int activeChoiceIndex)
    {
        if (_resolvingChoice)
        {
            return;
        }

        _resolvingChoice = true;
        _eventCard.SetInteractionEnabled(false);
        ChoiceResolution? resolution = _session.ResolveChoice(activeChoiceIndex);

        if (resolution is null)
        {
            _resolvingChoice = false;
            _eventCard.SetInteractionEnabled(true);
            return;
        }

        ClearChoiceHints();
        RefreshStateDisplay();
        _resultLabel.Text = string.IsNullOrWhiteSpace(resolution.ResultText)
            ? "The decree is carried out."
            : resolution.ResultText;
        _resultPanel.Visible = true;

        await ToSignal(GetTree().CreateTimer(1.65), SceneTreeTimer.SignalName.Timeout);
        if (!IsInstanceValid(this))
        {
            return;
        }

        if (_session.IsGameOver)
        {
            ShowGameOver();
            return;
        }

        _resultPanel.Visible = false;
        _resolvingChoice = false;

        if (_session.DrawNextEvent())
        {
            PresentCurrentEvent();
        }
        else
        {
            ShowStalledState();
        }
    }

    private void PresentCurrentEvent()
    {
        EventAbstract eventResource = _session.CurrentEvent!;
        _eventCard.PresentEvent(eventResource, _session.ActiveChoices);
        BuildChoiceHints(_session.ActiveChoices);
        RefreshStateDisplay();
    }

    private void ShowGameOver()
    {
        _resolvingChoice = false;
        _eventCard.ShowMessage("Dynasty Ended", _session.GameOverReason);
        _resultLabel.Text = $"The line endured for {_session.State.CurrentTurn - 1} decrees.";
        _resultPanel.Visible = true;
        _restartButton.Visible = true;
        ClearChoiceHints();
    }

    private void ShowStalledState()
    {
        _resolvingChoice = false;
        _eventCard.ShowMessage(
            "The Court Falls Silent",
            "No valid event remains in the active decks. This is a content validation failure.");
        _resultLabel.Text = "No event can be drawn from the current state.";
        _resultPanel.Visible = true;
        _restartButton.Visible = true;
        ClearChoiceHints();
    }

    private void BuildFactionBar()
    {
        foreach (FactionId factionId in Enum.GetValues<FactionId>())
        {
            Color factionColor = GetFactionColor(factionId);
            PanelContainer panel = new()
            {
                CustomMinimumSize = new Vector2(118.0f, 88.0f),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            panel.AddThemeStyleboxOverride(
                "panel",
                PanelStyle(new Color(0.075f, 0.06f, 0.052f, 0.92f), factionColor.Darkened(0.45f), 8));

            VBoxContainer column = new()
            {
                Alignment = BoxContainer.AlignmentMode.Center,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            column.AddThemeConstantOverride("separation", 3);
            panel.AddChild(column);

            Label name = LabelFor(factionId.ToString().ToUpperInvariant(), 13, factionColor);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            column.AddChild(name);

            ProgressBar power = new()
            {
                MinValue = 0.0,
                MaxValue = 100.0,
                ShowPercentage = false,
                CustomMinimumSize = new Vector2(0.0f, 9.0f),
                MouseFilter = MouseFilterEnum.Ignore,
            };
            power.AddThemeStyleboxOverride(
                "background",
                PanelStyle(new Color(0.02f, 0.018f, 0.016f, 1.0f), Colors.Transparent, 4));
            power.AddThemeStyleboxOverride("fill", PanelStyle(factionColor, Colors.Transparent, 4));
            column.AddChild(power);

            Label loyalty = LabelFor("L 0", 14, new Color("d8c8a0"));
            loyalty.HorizontalAlignment = HorizontalAlignment.Center;
            column.AddChild(loyalty);

            _factionBar.AddChild(panel);
            _factionViews[factionId] = new FactionView(power, loyalty);
        }
    }

    private void BuildResourceBar()
    {
        foreach (KingdomResourceId resourceId in Enum.GetValues<KingdomResourceId>())
        {
            Color resourceColor = GetResourceColor(resourceId);
            VBoxContainer column = new()
            {
                CustomMinimumSize = new Vector2(170.0f, 72.0f),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            column.AddThemeConstantOverride("separation", 2);

            Label name = LabelFor(resourceId.ToString().ToUpperInvariant(), 13, resourceColor);
            name.HorizontalAlignment = HorizontalAlignment.Center;
            column.AddChild(name);

            Label value = LabelFor("50", 22, new Color("f1e3bd"));
            value.HorizontalAlignment = HorizontalAlignment.Center;
            column.AddChild(value);

            ProgressBar bar = new()
            {
                MinValue = 0.0,
                MaxValue = 100.0,
                ShowPercentage = false,
                CustomMinimumSize = new Vector2(0.0f, 8.0f),
                MouseFilter = MouseFilterEnum.Ignore,
            };
            bar.AddThemeStyleboxOverride(
                "background",
                PanelStyle(new Color(0.02f, 0.018f, 0.016f, 1.0f), Colors.Transparent, 4));
            bar.AddThemeStyleboxOverride("fill", PanelStyle(resourceColor, Colors.Transparent, 4));
            column.AddChild(bar);

            _resourceBar.AddChild(column);
            _resourceViews[resourceId] = new ResourceView(value, bar);
        }
    }

    private void RefreshStateDisplay()
    {
        _runLabel.Text = $"TURN {_session.State.CurrentTurn}  /  REIGN {_session.Generation}";

        foreach ((FactionId factionId, FactionView view) in _factionViews)
        {
            int power = _session.State.GetFactionValue(factionId, FactionProperty.Power);
            int loyalty = _session.State.GetFactionValue(factionId, FactionProperty.Loyalty);
            view.Power.Value = Mathf.Clamp(power, 0, 100);
            view.Loyalty.Text = $"LOYALTY {FormatSigned(loyalty)}";
            view.Loyalty.AddThemeColorOverride("font_color", GetLoyaltyColor(loyalty));
        }

        foreach ((KingdomResourceId resourceId, ResourceView view) in _resourceViews)
        {
            int value = _session.State.GetResource(resourceId);
            view.Value.Text = value.ToString();
            view.Bar.Value = Mathf.Clamp(value, 0, 100);
        }

        RebuildDeckBar();
    }

    private void RebuildDeckBar()
    {
        ClearChildren(_deckBar);

        foreach (DeckResource deck in _session.State.ActiveDecks)
        {
            PanelContainer chip = new()
            {
                MouseFilter = MouseFilterEnum.Ignore,
            };
            chip.AddThemeStyleboxOverride(
                "panel",
                PanelStyle(new Color(0.16f, 0.115f, 0.075f, 1.0f), new Color("9c7443"), 12));

            Label label = LabelFor(deck.DisplayName.ToUpperInvariant(), 13, new Color("ecdba8"));
            label.Text = $"  {label.Text}  ";
            chip.AddChild(label);
            _deckBar.AddChild(chip);
        }
    }

    private void BuildChoiceHints(IReadOnlyList<EventChoice> choices)
    {
        ClearChoiceHints();
        _choiceDirections = ChoiceLayoutResolver.CalculateDirections(choices.Count);

        for (int index = 0; index < choices.Count; index++)
        {
            PanelContainer panel = new()
            {
                CustomMinimumSize = new Vector2(205.0f, 78.0f),
                Size = new Vector2(205.0f, 78.0f),
                MouseFilter = MouseFilterEnum.Ignore,
            };
            panel.AddThemeStyleboxOverride(
                "panel",
                PanelStyle(new Color(0.055f, 0.044f, 0.039f, 0.94f), new Color("80633d"), 10));

            Label label = LabelFor(
                $"{ChoiceLayoutResolver.GetDirectionName(_choiceDirections[index])}\n{choices[index].PreviewText}",
                14,
                new Color("d8c8a0"));
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.MouseFilter = MouseFilterEnum.Ignore;
            panel.AddChild(label);
            _choiceHintLayer.AddChild(panel);
            _choiceHints.Add(new ChoiceHintView(panel, label));
        }

        CallDeferred(MethodName.LayoutChoiceHints);
    }

    private void LayoutChoiceHints()
    {
        if (_choiceHints.Count == 0 || _choiceDirections.Count != _choiceHints.Count)
        {
            return;
        }

        Vector2 center = _choiceHintLayer.Size / 2.0f;
        Vector2 radii = new(
            Mathf.Min(380.0f, _choiceHintLayer.Size.X * 0.43f),
            Mathf.Min(290.0f, _choiceHintLayer.Size.Y * 0.44f));

        for (int index = 0; index < _choiceHints.Count; index++)
        {
            PanelContainer panel = _choiceHints[index].Panel;
            Vector2 targetCenter = center + new Vector2(
                _choiceDirections[index].X * radii.X,
                _choiceDirections[index].Y * radii.Y);
            Vector2 position = targetCenter - panel.Size / 2.0f;
            position.X = Mathf.Clamp(position.X, 0.0f, _choiceHintLayer.Size.X - panel.Size.X);
            position.Y = Mathf.Clamp(position.Y, 0.0f, _choiceHintLayer.Size.Y - panel.Size.Y);
            panel.Position = position;
        }
    }

    private void OnChoicePreviewChanged(int previewIndex)
    {
        for (int index = 0; index < _choiceHints.Count; index++)
        {
            bool selected = index == previewIndex;
            _choiceHints[index].Panel.SelfModulate = selected
                ? new Color(1.15f, 1.08f, 0.82f, 1.0f)
                : Colors.White;
            _choiceHints[index].Label.AddThemeColorOverride(
                "font_color",
                selected ? new Color("fff1ba") : new Color("d8c8a0"));
        }
    }

    private void ClearChoiceHints()
    {
        _choiceHints.Clear();
        _choiceDirections = Array.Empty<Vector2>();
        ClearChildren(_choiceHintLayer);
    }

    private static void ClearChildren(Node parent)
    {
        foreach (Node child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    private static Label LabelFor(string text, int fontSize, Color color)
    {
        Label label = new()
        {
            Text = text,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private static StyleBoxFlat PanelStyle(Color background, Color border, int radius)
    {
        return new StyleBoxFlat
        {
            BgColor = background,
            BorderColor = border,
            BorderWidthLeft = border.A > 0.0f ? 1 : 0,
            BorderWidthTop = border.A > 0.0f ? 1 : 0,
            BorderWidthRight = border.A > 0.0f ? 1 : 0,
            BorderWidthBottom = border.A > 0.0f ? 1 : 0,
            CornerRadiusTopLeft = radius,
            CornerRadiusTopRight = radius,
            CornerRadiusBottomRight = radius,
            CornerRadiusBottomLeft = radius,
            ContentMarginLeft = 10.0f,
            ContentMarginTop = 8.0f,
            ContentMarginRight = 10.0f,
            ContentMarginBottom = 8.0f,
        };
    }

    private static string FormatSigned(int value) => value > 0 ? $"+{value}" : value.ToString();

    private static Color GetLoyaltyColor(int loyalty)
    {
        float normalized = Mathf.Clamp((loyalty + 100.0f) / 200.0f, 0.0f, 1.0f);
        return new Color("b84d3f").Lerp(new Color("86ad68"), normalized);
    }

    private static Color GetFactionColor(FactionId factionId)
    {
        return factionId switch
        {
            FactionId.Military => new Color("b65a4a"),
            FactionId.Nobility => new Color("9d78b5"),
            FactionId.Church => new Color("d1b56d"),
            FactionId.Peasantry => new Color("7fa260"),
            FactionId.Merchants => new Color("5e9ca0"),
            FactionId.Family => new Color("bd7180"),
            _ => Colors.White,
        };
    }

    private static Color GetResourceColor(KingdomResourceId resourceId)
    {
        return resourceId switch
        {
            KingdomResourceId.Food => new Color("8ea65b"),
            KingdomResourceId.Treasury => new Color("d5aa4e"),
            KingdomResourceId.Stability => new Color("668eb0"),
            KingdomResourceId.Prestige => new Color("a77db5"),
            _ => Colors.White,
        };
    }

    private sealed record FactionView(ProgressBar Power, Label Loyalty);
    private sealed record ResourceView(Label Value, ProgressBar Bar);
    private sealed record ChoiceHintView(PanelContainer Panel, Label Label);
}
