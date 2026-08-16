using Godot;
using MedievalCardGame.Data;
using MedievalCardGame.Data.Effects;
using MedievalCardGame.Diagnostics;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Systems;

public sealed class GameSession
{
    private readonly EventResolver _resolver = new();
    private readonly EventSelector _selector;
    private readonly RandomNumberGenerator _random;
    private readonly Dictionary<string, int> _lastAppearanceTurns = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _appearanceCounts = new(StringComparer.Ordinal);
    private readonly List<int> _completedReignLifespans = new();

    public KingdomState State { get; }
    public EventAbstract? CurrentEvent { get; private set; }
    public IReadOnlyList<EventChoice> ActiveChoices { get; private set; } = Array.Empty<EventChoice>();
    public int Generation { get; private set; } = 1;
    public string RunId { get; }
    public DynastyShieldDesign ShieldDesign { get; }
    public ulong RandomSeed { get; }
    public ulong RandomState => _random.State;
    public bool IsGameOver { get; private set; }
    public GameOverCause GameOverCause { get; private set; }
    public string GameOverReason { get; private set; } = string.Empty;
    public bool IsBetweenTurns => CurrentEvent is null && ActiveChoices.Count == 0;
    public int ResolvedDecreeCount => State.CurrentTurn - 1;
    public int CurrentReignResolvedDecrees => ResolvedDecreeCount - CompletedReignDecrees;
    public long ProjectedDynastyXp =>
        DynastyProgression.CalculateDynastyXp(ResolvedDecreeCount, Generation);

    private int CompletedReignDecrees => _completedReignLifespans.Sum();

    public GameSession(KingdomState state, ulong? randomSeed = null)
        : this(
            state,
            randomSeed,
            randomState: null,
            generation: 1,
            runId: Guid.NewGuid().ToString("D"),
            shieldDesign: null,
            completedReignLifespans: null,
            lastAppearanceTurns: null,
            appearanceCounts: null)
    {
    }

    private GameSession(
        KingdomState state,
        ulong? randomSeed,
        ulong? randomState,
        int generation,
        string runId,
        DynastyShieldDesign? shieldDesign,
        IReadOnlyList<int>? completedReignLifespans,
        IReadOnlyDictionary<string, int>? lastAppearanceTurns,
        IReadOnlyDictionary<string, int>? appearanceCounts)
    {
        State = state;
        Generation = generation;
        RunId = runId;
        ShieldDesign = shieldDesign ?? DynastyHeraldry.Generate(runId);
        if (!DynastyHeraldry.IsValidDesign(ShieldDesign))
        {
            throw new ArgumentException("A session requires valid dynasty heraldry.", nameof(shieldDesign));
        }

        if (completedReignLifespans is not null)
        {
            _completedReignLifespans.AddRange(completedReignLifespans);
        }

        _random = new RandomNumberGenerator();
        if (randomSeed.HasValue)
        {
            _random.Seed = randomSeed.Value;
        }
        else
        {
            _random.Randomize();
        }

        RandomSeed = _random.Seed;
        if (randomState.HasValue)
        {
            _random.State = randomState.Value;
        }

        if (lastAppearanceTurns is not null)
        {
            foreach ((string eventId, int turn) in lastAppearanceTurns)
            {
                _lastAppearanceTurns[eventId] = turn;
            }
        }

        if (appearanceCounts is not null)
        {
            foreach ((string eventId, int count) in appearanceCounts)
            {
                _appearanceCounts[eventId] = count;
            }
        }

        _selector = new EventSelector(_random, _resolver);
        GameLog.Info(
            "SESSION",
            $"{(randomState.HasValue ? "Restored" : "Started")} seed={RandomSeed} "
            + $"rngState={RandomState} reign={Generation} "
            + $"shield={ShieldDesign.Shape}/{ShieldDesign.Pattern}/{ShieldDesign.FieldColor}/"
            + $"{ShieldDesign.Charge}/{ShieldDesign.ChargeColor}");
        LogStateSnapshot();
    }

    public static GameSession Restore(
        KingdomState state,
        int generation,
        ulong randomSeed,
        ulong randomState,
        string runId,
        DynastyShieldDesign shieldDesign,
        IReadOnlyList<int> completedReignLifespans,
        IReadOnlyDictionary<string, int> lastAppearanceTurns,
        IReadOnlyDictionary<string, int> appearanceCounts)
    {
        if (generation < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(generation));
        }

        if (!Guid.TryParse(runId, out _))
        {
            throw new ArgumentException("A restored session requires a valid run ID.", nameof(runId));
        }

        if (completedReignLifespans.Count != generation - 1
            || completedReignLifespans.Any(lifespan => lifespan <= 0)
            || completedReignLifespans.Sum() > state.CurrentTurn - 1)
        {
            throw new ArgumentException(
                "The completed reign history is inconsistent with the restored session.",
                nameof(completedReignLifespans));
        }

        return new GameSession(
            state,
            randomSeed,
            randomState,
            generation,
            runId,
            shieldDesign,
            completedReignLifespans,
            lastAppearanceTurns,
            appearanceCounts);
    }

    public IReadOnlyDictionary<string, int> GetLastAppearanceTurnsSnapshot() =>
        new Dictionary<string, int>(_lastAppearanceTurns, StringComparer.Ordinal);

    public IReadOnlyDictionary<string, int> GetAppearanceCountsSnapshot() =>
        new Dictionary<string, int>(_appearanceCounts, StringComparer.Ordinal);

    public IReadOnlyList<int> GetCompletedReignLifespansSnapshot() =>
        _completedReignLifespans.ToArray();

    public bool DrawNextEvent()
    {
        if (IsGameOver)
        {
            GameLog.Detail("DRAW", "Skipped because the session is over");
            return false;
        }

        GameLog.Info("DRAW", $"Beginning turn={State.CurrentTurn} reign={Generation}");
        while (State.TryDequeueFollowUp(out EventAbstract? followUp))
        {
            if (followUp is not null && CanAppear(followUp, ignoreCooldown: true))
            {
                GameLog.Info("DRAW", $"Using follow-up event={followUp.Id}");
                if (Present(followUp))
                {
                    return true;
                }

                GameLog.Warning("DRAW", $"Skipped unpresentable follow-up event={followUp.Id}");
            }
            else if (followUp is not null)
            {
                GameLog.Warning("DRAW", $"Skipped invalid follow-up event={followUp.Id}");
            }
        }

        EventAbstract? selectedEvent = _selector.SelectEvent(
            State,
            eventResource => CanAppear(eventResource, ignoreCooldown: false));

        if (selectedEvent is null)
        {
            GameLog.Error("DRAW", $"No valid event exists at turn={State.CurrentTurn}");
            return false;
        }

        return Present(selectedEvent);
    }

    public ChoiceResolution? ResolveChoice(int activeChoiceIndex)
    {
        if (CurrentEvent is null
            || activeChoiceIndex < 0
            || activeChoiceIndex >= ActiveChoices.Count
            || IsGameOver)
        {
            GameLog.Warning(
                "CHOICE",
                $"Rejected index={activeChoiceIndex} currentEvent={CurrentEvent?.Id ?? "<none>"} "
                + $"validChoiceCount={ActiveChoices.Count} gameOver={IsGameOver}");
            return null;
        }

        EventAbstract resolvedEvent = CurrentEvent;
        EventChoice choice = ActiveChoices[activeChoiceIndex];
        GameLog.Info(
            "CHOICE",
            $"event={resolvedEvent.Id} index={activeChoiceIndex} "
            + $"preview=\"{GameLog.OneLine(choice.PreviewText)}\"");
        ChoiceResolution resolution = _resolver.ResolveChoice(this, choice);

        CurrentEvent = null;
        ActiveChoices = Array.Empty<EventChoice>();
        State.AdvanceTurn();
        GameLog.Info(
            "RESULT",
            $"event={resolvedEvent.Id} text=\"{GameLog.OneLine(resolution.ResultText)}\"");
        LogStateSnapshot();

        return resolution;
    }

    public void ApplySuccession(
        IEnumerable<string> rulerSpecificDeckIds,
        DeckResource? newRelationshipDeck,
        EventAbstract? introductionEvent)
    {
        if (IsGameOver)
        {
            throw new InvalidOperationException("A terminal dynasty cannot continue through succession.");
        }

        if (!State.IsDeckActive("heir"))
        {
            throw new InvalidOperationException("Succession requires an active heir.");
        }

        GameLog.Info("SUCCESSION", $"Beginning succession from reign={Generation}");
        int lifespan = State.CurrentTurn - CompletedReignDecrees;
        if (lifespan <= 0)
        {
            throw new InvalidOperationException("Succession produced an invalid ruler lifespan.");
        }

        _completedReignLifespans.Add(lifespan);
        GameLog.Info("REIGN", $"Completed reign={Generation} lifespan={lifespan}");
        State.RemoveDeck("heir");

        foreach (string deckId in rulerSpecificDeckIds)
        {
            State.RemoveDeck(deckId);
        }

        if (newRelationshipDeck is not null)
        {
            State.RemoveDeck("single");
            State.RemoveDeck("married");
            State.AddDeck(newRelationshipDeck);
        }

        Generation++;
        GameLog.Info("SUCCESSION", $"New reign={Generation}");

        if (introductionEvent is not null)
        {
            State.QueueFollowUp(introductionEvent);
        }
    }

    public void EndGame(GameOverCause cause, string reason)
    {
        if (IsGameOver)
        {
            throw new InvalidOperationException("The dynasty has already ended.");
        }

        if (State.IsDeckActive("heir"))
        {
            throw new InvalidOperationException("A dynasty cannot end while an heir is active.");
        }

        int lifespan = State.CurrentTurn - CompletedReignDecrees;
        if (lifespan <= 0)
        {
            throw new InvalidOperationException("Game over produced an invalid ruler lifespan.");
        }

        _completedReignLifespans.Add(lifespan);
        IsGameOver = true;
        GameOverCause = cause;
        GameOverReason = reason;
        GameLog.Info(
            "GAME_OVER",
            $"turn={State.CurrentTurn} reign={Generation} cause={cause} "
            + $"lifespan={lifespan} reason=\"{GameLog.OneLine(reason)}\"");
    }

    public DynastyRunSummary GetCompletedRunSummary()
    {
        if (!IsGameOver || _completedReignLifespans.Count != Generation)
        {
            throw new InvalidOperationException("A run summary is available only after dynasty game over.");
        }

        return new DynastyRunSummary(RunId, _completedReignLifespans, shieldDesign: ShieldDesign);
    }

    public DynastyRunSummary GetAbandonedRunSummary()
    {
        if (IsGameOver)
        {
            throw new InvalidOperationException("A completed dynasty cannot be abandoned.");
        }

        List<int> lifespans = new(_completedReignLifespans)
        {
            CurrentReignResolvedDecrees,
        };
        return new DynastyRunSummary(
            RunId,
            lifespans,
            DynastyEndKind.Abandoned,
            ShieldDesign);
    }

    private bool Present(EventAbstract eventResource)
    {
        foreach (EffectAbstract effect in eventResource.OnDrawEffects)
        {
            if (effect is null)
            {
                GameLog.Warning("EFFECT", $"event={eventResource.Id} contains a null on-draw effect");
                continue;
            }

            GameLog.Detail(
                "EFFECT",
                $"event={eventResource.Id} applyingOnDraw={effect.GetType().Name}");
            effect.Apply(this);
        }

        IReadOnlyList<EventChoice> activeChoices = _resolver.GetActiveChoices(eventResource, State);
        if (IsGameOver || activeChoices.Count == 0)
        {
            GameLog.Warning(
                "PRESENT",
                $"Rejected event={eventResource.Id} gameOver={IsGameOver} "
                + $"activeChoices={activeChoices.Count}");
            return false;
        }

        CurrentEvent = eventResource;
        ActiveChoices = activeChoices;

        string eventKey = GetEventKey(eventResource);
        _lastAppearanceTurns[eventKey] = State.CurrentTurn;
        _appearanceCounts[eventKey] = _appearanceCounts.GetValueOrDefault(eventKey) + 1;
        GameLog.Info(
            "PRESENT",
            $"turn={State.CurrentTurn} event={eventResource.Id} title=\"{GameLog.OneLine(eventResource.Title)}\" "
            + $"description=\"{GameLog.OneLine(eventResource.Description)}\" "
            + $"appearance={_appearanceCounts[eventKey]} choices={activeChoices.Count}");
        for (int index = 0; index < activeChoices.Count; index++)
        {
            GameLog.Detail(
                "CHOICE",
                $"event={eventResource.Id} index={index} "
                + $"preview=\"{GameLog.OneLine(activeChoices[index].PreviewText)}\"");
        }

        return true;
    }

    private bool CanAppear(EventAbstract eventResource, bool ignoreCooldown)
    {
        if (!ConditionEvaluator.AllMet(eventResource.Conditions, State))
        {
            GameLog.Detail("FILTER", $"event={eventResource.Id} reason=event-condition");
            return false;
        }

        string eventKey = GetEventKey(eventResource);
        int appearanceCount = _appearanceCounts.GetValueOrDefault(eventKey);

        if (eventResource.MaximumAppearances >= 0
            && appearanceCount >= eventResource.MaximumAppearances)
        {
            GameLog.Detail(
                "FILTER",
                $"event={eventResource.Id} reason=maximum-appearances "
                + $"count={appearanceCount} maximum={eventResource.MaximumAppearances}");
            return false;
        }

        if (!ignoreCooldown
            && eventResource.Cooldown > 0
            && _lastAppearanceTurns.TryGetValue(eventKey, out int lastTurn)
            && State.CurrentTurn - lastTurn <= eventResource.Cooldown)
        {
            GameLog.Detail(
                "FILTER",
                $"event={eventResource.Id} reason=cooldown lastTurn={lastTurn} "
                + $"currentTurn={State.CurrentTurn} cooldown={eventResource.Cooldown}");
            return false;
        }

        return true;
    }

    private static string GetEventKey(EventAbstract eventResource)
    {
        return string.IsNullOrWhiteSpace(eventResource.Id)
            ? eventResource.GetInstanceId().ToString()
            : eventResource.Id;
    }

    private void LogStateSnapshot()
    {
        string resources = string.Join(
            ",",
            Enum.GetValues<KingdomResourceId>()
                .Select(resourceId => $"{resourceId}={State.GetResource(resourceId)}"));
        string factions = string.Join(
            ",",
            Enum.GetValues<FactionId>().Select(factionId =>
            {
                Vector2I value = State.GetFaction(factionId);
                return $"{factionId}=P{value.X}/L{value.Y}";
            }));
        string decks = string.Join(",", State.ActiveDecks.Select(deck => deck.Id));

        GameLog.Info(
            "STATE",
            $"turn={State.CurrentTurn} reign={Generation} resources=[{resources}] "
            + $"reignDecrees={CurrentReignResolvedDecrees} projectedXp={ProjectedDynastyXp} "
            + $"factions=[{factions}] decks=[{decks}]");
    }
}
