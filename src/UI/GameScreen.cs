using Godot;
using MedievalCardGame.Application;
using MedievalCardGame.Data;
using MedievalCardGame.Data.Effects;
using MedievalCardGame.Domain;
using MedievalCardGame.Systems;

namespace MedievalCardGame.UI;

public partial class GameScreen : Control
{
    public event Action<GameSession>? BetweenTurnsReached;
    public event Action? RunEnded;
    public event Action? RunStalled;
    public event Action? NewRunRequested;
    public event Action? MenuRequested;

    public GameSession? Session { get; set; }
    public PlayerProfile Profile { get; set; } = PlayerProfile.Empty;

    private const float NarrowLayoutWidth = 631.0f;
    private const float WideLayoutWidth = 856.0f;
    private const float NarrowCardWidth = 364.0f;
    private const float WideCardWidth = 460.0f;
    private const float CardHeight = 460.0f;
    private const float NarrowChoiceHintWidth = 175.0f;
    private const float WideChoiceHintWidth = 205.0f;
    private const float ChoiceHintHeight = 78.0f;
    private const float NarrowHorizontalBleed = 22.0f;
    private const float ChoiceHintGap = 14.0f;
    private const int ModerateChangeThreshold = 10;
    private const int MajorChangeThreshold = 20;
    private const float ResultDisplayDuration = 1.65f;
    private const float XpAwardAnimationDuration = 1.8f;

    private readonly Dictionary<FactionId, FactionIndicator> _factionViews = new();
    private readonly Dictionary<KingdomResourceId, ResourceIndicator> _resourceViews = new();
    private readonly Dictionary<string, DeckIconBadge> _deckViews = new(StringComparer.Ordinal);
    private readonly Texture2D?[] _loyaltyGlyphs = new Texture2D?[HudAssets.LoyaltyStateCount];
    private readonly List<ChoiceHintView> _choiceHints = new();

    private HBoxContainer _factionBar = null!;
    private HBoxContainer _deckRow = null!;
    private VBoxContainer _deckSection = null!;
    private HBoxContainer _deckBar = null!;
    private Control _deckPreviewLayer = null!;
    private HBoxContainer _resourceBar = null!;
    private Label _deckHeading = null!;
    private Control _choiceHintLayer = null!;
    private EventCard _eventCard = null!;
    private Label _runLabel = null!;
    private ProgressBar _levelProgressBar = null!;
    private Label _xpLabel = null!;
    private Label _levelLabel = null!;
    private TextureButton _menuButton = null!;
    private PanelContainer _resultPanel = null!;
    private RichTextLabel _resultLabel = null!;
    private Button _restartButton = null!;
    private GameSession _session = null!;
    private IReadOnlyList<Vector2> _choiceDirections = Array.Empty<Vector2>();
    private bool _resolvingChoice;
    private bool _awaitingResultAdvance;
    private float _resultElapsed;
    private string _runEndWarning = string.Empty;
    private DynastyRunSummary? _completedRun;
    private bool _completedRunNewlyAwarded;
    private bool _completedRunAwardPersisted;
    private long _awardStartLifetimeXp;
    private bool _animatingXpAward;
    private float _xpAwardElapsed;

    public override void _Ready()
    {
        _factionBar = GetNode<HBoxContainer>("%FactionHBox");
        _deckRow = GetNode<HBoxContainer>("%DeckRow");
        _deckSection = GetNode<VBoxContainer>("%DeckSection");
        _deckBar = GetNode<HBoxContainer>("%ActiveDeckHBox");
        _deckPreviewLayer = GetNode<Control>("%DeckPreviewLayer");
        _resourceBar = GetNode<HBoxContainer>("%ResourceHBox");
        _deckHeading = GetNode<Label>("%DeckHeading");
        _choiceHintLayer = GetNode<Control>("%ChoiceHintLayer");
        _eventCard = GetNode<EventCard>("%EventCard");
        _runLabel = GetNode<Label>("%RunLabel");
        _levelProgressBar = GetNode<ProgressBar>("%LevelProgressBar");
        _xpLabel = GetNode<Label>("%XpLabel");
        _levelLabel = GetNode<Label>("%LevelLabel");
        _menuButton = GetNode<TextureButton>("%MenuButton");
        _resultPanel = GetNode<PanelContainer>("%ResultPanel");
        _resultLabel = GetNode<RichTextLabel>("%ResultLabel");
        _restartButton = GetNode<Button>("%RestartButton");

        _factionBar.CustomMinimumSize = new Vector2(
            0.0f,
            GameSettings.ShowIndicatorNames
                ? FactionIndicator.NamedHeight
                : FactionIndicator.CompactHeight);
        _deckRow.CustomMinimumSize = new Vector2(
            0.0f,
            GameSettings.ShowIndicatorNames
                ? ResourceIndicator.FocusedNamedHeight
                : 64.0f);
        _deckSection.CustomMinimumSize = new Vector2(
            0.0f,
            GameSettings.ShowIndicatorNames
                ? ResourceIndicator.NamedHeight
                : DeckIconBadge.BadgeHeight);
        _deckHeading.Visible = GameSettings.ShowIndicatorNames;
        LoadLoyaltyGlyphs();
        BuildFactionBar();
        BuildResourceBar();

        _eventCard.ChoiceCommitted += OnChoiceCommitted;
        _eventCard.ChoicePreviewChanged += OnChoicePreviewChanged;
        _eventCard.ResultAdvanceRequested += OnResultAdvanceRequested;
        _choiceHintLayer.Resized += ApplyResponsiveLayout;
        _menuButton.Pressed += () => MenuRequested?.Invoke();
        _restartButton.Pressed += () => NewRunRequested?.Invoke();

        ApplyResponsiveLayout();
        SetProcess(false);
        StartSession();
    }

    public override void _Process(double delta)
    {
        if (_animatingXpAward)
        {
            _xpAwardElapsed = Mathf.Min(
                _xpAwardElapsed + (float)delta,
                XpAwardAnimationDuration);
            float progress = _xpAwardElapsed / XpAwardAnimationDuration;
            long animatedXp = (long)Math.Round(
                Mathf.Lerp(_awardStartLifetimeXp, Profile.LifetimeXp, progress));
            UpdateLevelProgress(animatedXp, projected: false);
            if (_xpAwardElapsed >= XpAwardAnimationDuration)
            {
                _animatingXpAward = false;
                SetProcess(_awaitingResultAdvance && !GameSettings.TapToAdvanceResults);
            }
        }

        if (!_awaitingResultAdvance || GameSettings.TapToAdvanceResults)
        {
            return;
        }

        bool completedBeforeFrame = _resultElapsed >= ResultDisplayDuration;
        _resultElapsed = Mathf.Min(_resultElapsed + (float)delta, ResultDisplayDuration);
        _eventCard.SetResultProgress(_resultElapsed / ResultDisplayDuration);
        if (completedBeforeFrame)
        {
            FinishResultFeedback();
        }
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!inputEvent.IsActionPressed("ui_cancel"))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        RequestMenu();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMGoBackRequest)
        {
            Callable.From(RequestMenu).CallDeferred();
        }
    }

    private void RequestMenu()
    {
        MenuRequested?.Invoke();
    }

    private void StartSession()
    {
        if (Session is null)
        {
            GD.PushError("GameScreen requires a GameSession before entering the scene tree.");
            return;
        }

        _session = Session;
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

    private void OnChoiceCommitted(int activeChoiceIndex)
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

        if (_session.IsGameOver)
        {
            RunEnded?.Invoke();
        }
        else
        {
            BetweenTurnsReached?.Invoke(_session);
        }

        ClearChoiceHints();
        RefreshStateDisplay();
        string resultText = string.IsNullOrWhiteSpace(resolution.ResultText)
            ? "The decree is carried out."
            : resolution.ResultText;
        bool tapToAdvance = GameSettings.TapToAdvanceResults;
        _eventCard.ShowResult(resultText, tapToAdvance);
        _awaitingResultAdvance = true;
        _resultElapsed = 0.0f;
        SetProcess(!tapToAdvance);
    }

    private void OnResultAdvanceRequested()
    {
        if (_awaitingResultAdvance && GameSettings.TapToAdvanceResults)
        {
            FinishResultFeedback();
        }
    }

    private void FinishResultFeedback()
    {
        if (!_awaitingResultAdvance)
        {
            return;
        }

        _awaitingResultAdvance = false;
        SetProcess(false);
        if (_session.IsGameOver)
        {
            ShowGameOver();
            return;
        }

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
        _awaitingResultAdvance = false;
        SetProcess(false);
        _resolvingChoice = false;
        _eventCard.ShowMessage("Dynasty Ended", _session.GameOverReason);
        _resultLabel.Text = AppendRunEndWarning(FormatRunSummary());
        _resultPanel.Visible = true;
        _restartButton.Visible = true;
        if (_completedRun is not null)
        {
            if (GameSettings.ReduceMotion || Profile.LifetimeXp == _awardStartLifetimeXp)
            {
                UpdateLevelProgress(Profile.LifetimeXp, projected: false);
            }
            else
            {
                _animatingXpAward = true;
                _xpAwardElapsed = 0.0f;
                UpdateLevelProgress(_awardStartLifetimeXp, projected: false);
                SetProcess(true);
            }
        }
        Callable.From(_restartButton.GrabFocus).CallDeferred();
        ClearChoiceHints();
    }

    private void ShowStalledState()
    {
        _awaitingResultAdvance = false;
        SetProcess(false);
        RunStalled?.Invoke();
        _resolvingChoice = false;
        _eventCard.ShowMessage(
            "The Court Falls Silent",
            "No valid event remains in the active decks. This is a content validation failure.");
        _resultLabel.Text = AppendRunEndWarning(
            "No event can be drawn from the current state.");
        _resultPanel.Visible = true;
        _restartButton.Visible = true;
        Callable.From(_restartButton.GrabFocus).CallDeferred();
        ClearChoiceHints();
    }

    public void SetRunEndWarning(string warning)
    {
        _runEndWarning = warning;
    }

    public void SetCompletedRun(
        DynastyRunSummary summary,
        PlayerProfile updatedProfile,
        bool newlyAwarded,
        bool awardPersisted = true)
    {
        _completedRun = summary;
        _completedRunNewlyAwarded = newlyAwarded;
        _completedRunAwardPersisted = awardPersisted;
        _awardStartLifetimeXp = Profile.LifetimeXp;
        Profile = updatedProfile;
    }

    private string AppendRunEndWarning(string text)
    {
        return string.IsNullOrWhiteSpace(_runEndWarning)
            ? text
            : $"{text}\n{_runEndWarning}";
    }

    private void BuildFactionBar()
    {
        foreach (FactionId factionId in Enum.GetValues<FactionId>())
        {
            FactionIndicator indicator = new();
            indicator.Configure(
                factionId.ToString(),
                LoadTexture(HudAssets.GetFactionIconPath(factionId)),
                HudAssets.GetFactionColor(factionId),
                _loyaltyGlyphs);
            _factionBar.AddChild(indicator);
            _factionViews[factionId] = indicator;
        }
    }

    private void BuildResourceBar()
    {
        foreach (KingdomResourceId resourceId in Enum.GetValues<KingdomResourceId>())
        {
            ResourceIndicator indicator = new();
            indicator.Configure(
                resourceId.ToString(),
                LoadTexture(HudAssets.GetResourceSheetPath(resourceId)),
                HudAssets.GetResourceColor(resourceId));
            _resourceBar.AddChild(indicator);
            _resourceViews[resourceId] = indicator;
        }
    }

    private void RefreshStateDisplay()
    {
        _runLabel.Text = $"TURN {_session.State.CurrentTurn}  ·  REIGN {_session.Generation}";
        _xpLabel.Text = $"{_session.ProjectedDynastyXp:N0} XP";
        long displayedLifetimeXp = _session.IsGameOver && _completedRun is not null
            ? _awardStartLifetimeXp
            : SaturatingAdd(Profile.LifetimeXp, _session.ProjectedDynastyXp);
        UpdateLevelProgress(displayedLifetimeXp, projected: !_session.IsGameOver);

        foreach ((FactionId factionId, FactionIndicator indicator) in _factionViews)
        {
            int strength = _session.State.GetFactionValue(factionId, FactionProperty.Power);
            int loyalty = _session.State.GetFactionValue(factionId, FactionProperty.Loyalty);
            indicator.SetState(strength, loyalty);
        }

        foreach ((KingdomResourceId resourceId, ResourceIndicator indicator) in _resourceViews)
        {
            indicator.SetValue(_session.State.GetResource(resourceId));
        }

        RebuildDeckBar();
    }

    private void UpdateLevelProgress(long lifetimeXp, bool projected)
    {
        LevelProgress progress = DynastyProgression.GetLevelProgress(lifetimeXp);
        _levelProgressBar.MaxValue = progress.RequiredLevelXp;
        _levelProgressBar.Value = progress.CurrentLevelXp;
        _levelLabel.Text = $"LV {progress.Level}";
        _levelProgressBar.TooltipText = projected
            ? $"Projected lifetime XP: {lifetimeXp:N0} ({progress.CurrentLevelXp:N0}/{progress.RequiredLevelXp:N0})"
            : $"Lifetime XP: {lifetimeXp:N0} ({progress.CurrentLevelXp:N0}/{progress.RequiredLevelXp:N0})";
    }

    private string FormatRunSummary()
    {
        if (_completedRun is null)
        {
            return $"The line endured for {_session.ResolvedDecreeCount} decrees.\nProgress was not awarded.";
        }

        string reigns = string.Join(
            "\n",
            _completedRun.RulerLifespans.Select((lifespan, index) =>
                $"Ruler {index + 1}: {lifespan} decrees"));
        string awardLabel = !_completedRunAwardPersisted
            ? "XP not saved"
            : _completedRunNewlyAwarded ? "XP earned" : "XP already recorded";
        LevelProgress level = Profile.LevelProgress;
        return $"{reigns}\n\n"
            + $"Total: {_completedRun.TotalDecrees} decrees\n"
            + $"Multiplier: ×{_completedRun.RulerCount}\n"
            + $"{awardLabel}: {_completedRun.AwardedXp:N0}\n"
            + $"Lifetime XP: {Profile.LifetimeXp:N0} · Level {level.Level}";
    }

    private static long SaturatingAdd(long left, long right)
    {
        return left > long.MaxValue - right ? long.MaxValue : left + right;
    }

    private void RebuildDeckBar()
    {
        HashSet<string> activeDeckIds = _session.State.ActiveDecks
            .Select(deck => deck.Id)
            .ToHashSet(StringComparer.Ordinal);

        foreach (string deckId in _deckViews.Keys.ToArray())
        {
            if (activeDeckIds.Contains(deckId))
            {
                continue;
            }

            FadeOutPreviewAddition(_deckViews[deckId]);
            _deckViews.Remove(deckId);
        }

        foreach (DeckResource deck in _session.State.ActiveDecks)
        {
            if (_deckViews.TryGetValue(deck.Id, out DeckIconBadge? badge))
            {
                badge.SetPreviewState(DeckPreviewState.Default);
            }
            else
            {
                AddDeckBadge(deck);
            }
        }

        for (int index = 0; index < _session.State.ActiveDecks.Count; index++)
        {
            _deckBar.MoveChild(_deckViews[_session.State.ActiveDecks[index].Id], index);
        }
    }

    private void AddDeckBadge(DeckResource deck)
    {
        DeckIconBadge badge = DeckIconBadge.Create(deck.Icon, deck.DisplayName);
        _deckBar.AddChild(badge);
        _deckViews[deck.Id] = badge;
    }

    private void BuildChoiceHints(IReadOnlyList<EventChoice> choices)
    {
        ClearChoiceHints();
        _choiceDirections = ChoiceLayoutResolver.CalculateDirections(choices.Count);
        Vector2 hintSize = CalculateChoiceHintSize(_choiceHintLayer.Size);

        for (int index = 0; index < choices.Count; index++)
        {
            PanelContainer panel = new()
            {
                CustomMinimumSize = hintSize,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            panel.AddThemeStyleboxOverride(
                "panel",
                PanelStyle(new Color(0.055f, 0.044f, 0.039f, 0.94f), new Color("80633d"), 10));

            string inputLabel = choices.Count > ChoiceLayoutResolver.ArrowKeyChoiceLimit
                ? (index + 1).ToString()
                : ChoiceLayoutResolver.GetDirectionName(_choiceDirections[index]);
            Label label = LabelFor(
                $"{inputLabel}\n{choices[index].PreviewText}",
                14,
                new Color("d8c8a0"));
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.MouseFilter = MouseFilterEnum.Ignore;
            label.CustomMinimumSize = new Vector2(hintSize.X - 20.0f, hintSize.Y - 20.0f);
            panel.AddChild(label);
            _choiceHintLayer.AddChild(panel);
            panel.SetAnchorsPreset(LayoutPreset.TopLeft);
            panel.Size = hintSize;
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

        Vector2 hintSize = CalculateChoiceHintSize(_choiceHintLayer.Size);
        IReadOnlyList<Vector2> positions = CalculateChoiceHintPositions(
            _choiceHintLayer.Size,
            _eventCard.Size,
            _choiceDirections);

        for (int index = 0; index < _choiceHints.Count; index++)
        {
            PanelContainer panel = _choiceHints[index].Panel;
            panel.CustomMinimumSize = hintSize;
            panel.Size = hintSize;
            _choiceHints[index].Label.CustomMinimumSize = new Vector2(
                hintSize.X - 20.0f,
                hintSize.Y - 20.0f);
            panel.Position = positions[index];
        }
    }

    private void ApplyResponsiveLayout()
    {
        if (_choiceHintLayer.Size.X <= 0.0f || _choiceHintLayer.Size.Y <= 0.0f)
        {
            return;
        }

        float cardWidth = CalculateCardWidth(_choiceHintLayer.Size.X);
        _eventCard.SetResponsiveSize(new Vector2(cardWidth, CardHeight));
        UpdateFactionSpacing(_choiceHintLayer.Size.X);
        LayoutChoiceHints();
    }

    private void UpdateFactionSpacing(float availableWidth)
    {
        int factionCount = Enum.GetValues<FactionId>().Length;
        if (factionCount <= 1)
        {
            return;
        }

        int fitSeparation = Mathf.FloorToInt(
            (availableWidth - factionCount * FactionIndicator.MinimumWidth)
            / (factionCount - 1));
        int preferredSeparation = Mathf.RoundToInt(
            Mathf.Lerp(-2.0f, 2.0f, CalculateWidthFactor(availableWidth)));
        int separation = Mathf.Clamp(
            Mathf.Min(fitSeparation, preferredSeparation),
            -8,
            2);
        _factionBar.AddThemeConstantOverride("separation", separation);
    }

    internal static IReadOnlyList<Vector2> CalculateChoiceHintPositions(
        Vector2 layerSize,
        Vector2 cardSize,
        IReadOnlyList<Vector2> directions)
    {
        if (directions.Count == 0)
        {
            return Array.Empty<Vector2>();
        }

        Vector2 layerCenter = layerSize / 2.0f;
        Vector2 cardHalfSize = cardSize / 2.0f;
        Vector2 hintSize = CalculateChoiceHintSize(layerSize);
        Vector2 hintHalfSize = hintSize / 2.0f;
        float horizontalBleed = Mathf.Lerp(
            NarrowHorizontalBleed,
            0.0f,
            CalculateWidthFactor(layerSize.X));
        float horizontalRadius = Mathf.Max(1.0f, Mathf.Min(380.0f, layerSize.X * 0.43f));
        float verticalRadius = Mathf.Max(1.0f, Mathf.Min(290.0f, layerSize.Y * 0.44f));
        Vector2[] positions = new Vector2[directions.Count];

        for (int index = 0; index < directions.Count; index++)
        {
            Vector2 direction = directions[index].Normalized();
            float ellipseTerm = Mathf.Pow(direction.X / horizontalRadius, 2.0f)
                + Mathf.Pow(direction.Y / verticalRadius, 2.0f);
            float baseDistance = 1.0f / Mathf.Sqrt(ellipseTerm);
            float horizontalClearance = Mathf.Abs(direction.X) > 0.001f
                ? (cardHalfSize.X + hintHalfSize.X + ChoiceHintGap)
                    / Mathf.Abs(direction.X)
                : float.PositiveInfinity;
            float verticalClearance = Mathf.Abs(direction.Y) > 0.001f
                ? (cardHalfSize.Y + hintHalfSize.Y + ChoiceHintGap)
                    / Mathf.Abs(direction.Y)
                : float.PositiveInfinity;
            float distance = Mathf.Max(
                baseDistance,
                Mathf.Min(horizontalClearance, verticalClearance));
            Vector2 position = layerCenter + direction * distance - hintHalfSize;
            if (directions.Count == 3 && index > 0)
            {
                // Keep the diagonal input directions while making the side decrees easier to scan.
                position.Y = layerCenter.Y - hintHalfSize.Y;
            }

            position.X = Mathf.Clamp(
                position.X,
                -horizontalBleed,
                Mathf.Max(-horizontalBleed, layerSize.X - hintSize.X + horizontalBleed));
            position.Y = Mathf.Clamp(
                position.Y,
                0.0f,
                Mathf.Max(0.0f, layerSize.Y - hintSize.Y));
            positions[index] = position;
        }

        return positions;
    }

    internal static Vector2 CalculateChoiceHintSize(Vector2 layerSize)
    {
        float width = Mathf.Lerp(
            NarrowChoiceHintWidth,
            WideChoiceHintWidth,
            CalculateWidthFactor(layerSize.X));
        return new Vector2(width, ChoiceHintHeight);
    }

    internal static float CalculateCardWidth(float availableWidth)
    {
        return Mathf.Lerp(
            NarrowCardWidth,
            WideCardWidth,
            CalculateWidthFactor(availableWidth));
    }

    private static float CalculateWidthFactor(float availableWidth)
    {
        return Mathf.Clamp(
            (availableWidth - NarrowLayoutWidth) / (WideLayoutWidth - NarrowLayoutWidth),
            0.0f,
            1.0f);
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

        UpdateConsequencePreviews(previewIndex);
    }

    private void ClearChoiceHints()
    {
        ClearConsequencePreviews();
        ClearDeckPreviews();
        _choiceHints.Clear();
        _choiceDirections = Array.Empty<Vector2>();
        ClearChildren(_choiceHintLayer);
    }

    private void UpdateConsequencePreviews(int previewIndex)
    {
        ClearConsequencePreviews();
        if (previewIndex < 0 || previewIndex >= _session.ActiveChoices.Count)
        {
            ClearDeckPreviews();
            return;
        }

        EventChoice choice = _session.ActiveChoices[previewIndex];
        Dictionary<KingdomResourceId, int> projectedResources = new();
        Dictionary<(FactionId FactionId, FactionProperty Property), int> projectedFactions = new();
        Dictionary<(FactionId FactionId, FactionProperty Property), long>
            unboundedProjectedFactions = new();

        foreach (EffectAbstract effect in choice.Effects)
        {
            switch (effect)
            {
                case ResourceEffect resourceEffect:
                    int resourceValue = projectedResources.GetValueOrDefault(
                        resourceEffect.ResourceId,
                        _session.State.GetResource(resourceEffect.ResourceId));
                    projectedResources[resourceEffect.ResourceId] = resourceEffect.Operation == ValueOperation.Set
                        ? resourceEffect.Value
                        : KingdomState.BoundInteger((long)resourceValue + resourceEffect.Value);
                    break;

                case FactionEffect factionEffect:
                    (FactionId FactionId, FactionProperty Property) key =
                        (factionEffect.FactionId, factionEffect.Property);
                    int factionValue = projectedFactions.GetValueOrDefault(
                        key,
                        _session.State.GetFactionValue(key.FactionId, key.Property));
                    long unboundedFactionValue = unboundedProjectedFactions.GetValueOrDefault(
                        key,
                        _session.State.GetFactionValue(key.FactionId, key.Property));
                    long requestedValue = factionEffect.Operation == ValueOperation.Set
                        ? factionEffect.Value
                        : (long)factionValue + factionEffect.Value;
                    unboundedProjectedFactions[key] = factionEffect.Operation == ValueOperation.Set
                        ? factionEffect.Value
                        : unboundedFactionValue + factionEffect.Value;
                    projectedFactions[key] = KingdomState.BoundFactionValue(
                        key.Property,
                        requestedValue);
                    break;
            }
        }

        UpdateDeckPreviews(choice);

        foreach ((KingdomResourceId resourceId, int projectedValue) in projectedResources)
        {
            int delta = KingdomState.BoundInteger(
                (long)projectedValue - _session.State.GetResource(resourceId));
            _resourceViews[resourceId].SetConsequencePreview(
                delta,
                $"Expected: {DescribeChange(delta)}");
        }

        Dictionary<FactionId, List<(FactionProperty Property, int Delta)>> factionChanges = new();
        foreach (((FactionId factionId, FactionProperty property), int projectedValue) in projectedFactions)
        {
            if (!factionChanges.TryGetValue(
                    factionId,
                    out List<(FactionProperty, int)>? changes))
            {
                changes = new List<(FactionProperty, int)>();
                factionChanges[factionId] = changes;
            }

            int delta = KingdomState.BoundInteger(
                (long)projectedValue - _session.State.GetFactionValue(factionId, property));
            if (delta == 0)
            {
                long initialValue = _session.State.GetFactionValue(factionId, property);
                long unboundedDelta = unboundedProjectedFactions[(factionId, property)]
                    - initialValue;
                bool pointsOutward = property == FactionProperty.Loyalty
                    && ((initialValue == KingdomState.MinimumFactionLoyalty
                            && unboundedDelta < 0)
                        || (initialValue == KingdomState.MaximumFactionLoyalty
                            && unboundedDelta > 0));
                if (pointsOutward)
                {
                    delta = (int)Math.Clamp(unboundedDelta, int.MinValue, int.MaxValue);
                }
            }

            changes.Add((property, delta));
        }

        foreach ((
                     FactionId factionId,
                     List<(FactionProperty Property, int Delta)> changes
                 ) in factionChanges)
        {
            int? strengthDelta = null;
            int? loyaltyDelta = null;
            foreach ((FactionProperty property, int delta) in changes)
            {
                if (property == FactionProperty.Power)
                {
                    strengthDelta = delta;
                }
                else
                {
                    loyaltyDelta = delta;
                }
            }

            string description = string.Join(
                ", ",
                changes.Select(change => $"Expected {change.Property}: {DescribeChange(change.Delta)}"));
            _factionViews[factionId].SetConsequencePreview(
                strengthDelta,
                loyaltyDelta,
                description);
        }

        UnfocusIndicatorsWithoutConsequences();
    }

    private void ClearConsequencePreviews()
    {
        foreach (FactionIndicator indicator in _factionViews.Values)
        {
            indicator.SetConsequencePreview(null, null, string.Empty);
        }

        foreach (ResourceIndicator indicator in _resourceViews.Values)
        {
            indicator.SetConsequencePreview(null, string.Empty);
        }
    }

    private void UpdateDeckPreviews(EventChoice choice)
    {
        Dictionary<string, DeckPreviewState> previewStates = new(StringComparer.Ordinal);
        List<DeckResource> additions = new();

        foreach (EffectAbstract effect in choice.Effects)
        {
            if (effect is SuccessionEffect successionEffect)
            {
                RemovePreviewDeck("heir", previewStates, additions);
                foreach (string deckId in successionEffect.RulerSpecificDeckIds)
                {
                    RemovePreviewDeck(deckId, previewStates, additions);
                }

                if (successionEffect.NewRelationshipDeck is not null)
                {
                    RemovePreviewDeck("single", previewStates, additions);
                    RemovePreviewDeck("married", previewStates, additions);
                    AddPreviewDeck(successionEffect.NewRelationshipDeck, previewStates, additions);
                }

                continue;
            }

            if (effect is not DeckEffect deckEffect)
            {
                continue;
            }

            string targetId = string.IsNullOrWhiteSpace(deckEffect.ReplacedOrRemovedDeckId)
                ? deckEffect.Deck?.Id ?? string.Empty
                : deckEffect.ReplacedOrRemovedDeckId;
            switch (deckEffect.Operation)
            {
                case DeckOperation.Add when deckEffect.Deck is not null:
                    AddPreviewDeck(deckEffect.Deck, previewStates, additions);
                    break;

                case DeckOperation.Remove:
                    RemovePreviewDeck(targetId, previewStates, additions);
                    break;

                case DeckOperation.Replace when deckEffect.Deck is not null:
                    RemovePreviewDeck(targetId, previewStates, additions);
                    AddPreviewDeck(deckEffect.Deck, previewStates, additions);
                    break;
            }

        }

        if (previewStates.Count == 0)
        {
            ClearDeckPreviews();
            return;
        }

        foreach (DeckResource deck in _session.State.ActiveDecks)
        {
            _deckViews[deck.Id].SetPreviewState(
                previewStates.GetValueOrDefault(deck.Id, DeckPreviewState.Unfocused));
        }

        foreach (DeckResource deck in additions)
        {
            if (!_deckViews.TryGetValue(deck.Id, out DeckIconBadge? badge))
            {
                AddDeckBadge(deck);
                _deckViews[deck.Id].ShowAsAddedPreview();
            }
            else
            {
                badge.SetPreviewState(DeckPreviewState.Added);
            }
        }

        foreach (string deckId in _deckViews.Keys.ToArray())
        {
            if (!_session.State.ActiveDecks.Any(deck => deck.Id == deckId)
                && !additions.Any(deck => deck.Id == deckId))
            {
                FadeOutPreviewAddition(_deckViews[deckId]);
                _deckViews.Remove(deckId);
            }
        }
    }

    private void AddPreviewDeck(
        DeckResource deck,
        Dictionary<string, DeckPreviewState> previewStates,
        List<DeckResource> additions)
    {
        if (_session.State.ActiveDecks.Any(activeDeck => activeDeck.Id == deck.Id))
        {
            if (previewStates.GetValueOrDefault(deck.Id) == DeckPreviewState.Removed)
            {
                previewStates.Remove(deck.Id);
            }

            return;
        }

        if (additions.Any(addedDeck => addedDeck.Id == deck.Id))
        {
            return;
        }

        previewStates[deck.Id] = DeckPreviewState.Added;
        additions.Add(deck);
    }

    private void RemovePreviewDeck(
        string deckId,
        Dictionary<string, DeckPreviewState> previewStates,
        List<DeckResource> additions)
    {
        if (string.IsNullOrWhiteSpace(deckId))
        {
            return;
        }

        int additionIndex = additions.FindIndex(deck => deck.Id == deckId);
        if (additionIndex >= 0)
        {
            additions.RemoveAt(additionIndex);
            previewStates.Remove(deckId);
        }
        else if (_session.State.ActiveDecks.Any(deck => deck.Id == deckId))
        {
            previewStates[deckId] = DeckPreviewState.Removed;
        }
    }

    private void ClearDeckPreviews()
    {
        foreach (DeckResource deck in _session.State.ActiveDecks)
        {
            if (_deckViews.TryGetValue(deck.Id, out DeckIconBadge? badge))
            {
                badge.SetPreviewState(DeckPreviewState.Default);
            }
        }

        foreach (string deckId in _deckViews.Keys.ToArray())
        {
            if (!_session.State.ActiveDecks.Any(deck => deck.Id == deckId))
            {
                FadeOutPreviewAddition(_deckViews[deckId]);
                _deckViews.Remove(deckId);
            }
        }
    }

    private void FadeOutPreviewAddition(DeckIconBadge badge)
    {
        badge.Reparent(_deckPreviewLayer, true);
        badge.FadeOutAndQueueFree();
    }

    private void UnfocusIndicatorsWithoutConsequences()
    {
        foreach (FactionIndicator indicator in _factionViews.Values)
        {
            if (indicator.FocusState != ConsequenceFocusState.Focused)
            {
                indicator.SetFocusState(ConsequenceFocusState.Unfocused);
            }
        }

        foreach (ResourceIndicator indicator in _resourceViews.Values)
        {
            if (indicator.FocusState != ConsequenceFocusState.Focused)
            {
                indicator.SetFocusState(ConsequenceFocusState.Unfocused);
            }
        }
    }

    private void LoadLoyaltyGlyphs()
    {
        for (int index = 0; index < HudAssets.LoyaltyStateCount; index++)
        {
            _loyaltyGlyphs[index] = LoadTexture(HudAssets.GetLoyaltyIconPath(index));
        }
    }

    private static string DescribeChange(int delta)
    {
        return delta switch
        {
            <= -MajorChangeThreshold => "falls dramatically",
            <= -ModerateChangeThreshold => "falls sharply",
            < 0 => "falls",
            0 => "holds steady",
            >= MajorChangeThreshold => "rises dramatically",
            >= ModerateChangeThreshold => "rises sharply",
            _ => "rises",
        };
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

    private static Texture2D? LoadTexture(string path)
    {
        Texture2D? texture = GD.Load<Texture2D>(path);
        if (texture is null)
        {
            GD.PushWarning($"Could not load UI texture: {path}");
        }

        return texture;
    }

    private sealed record ChoiceHintView(PanelContainer Panel, Label Label);
}
