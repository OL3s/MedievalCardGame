using Godot;
using MedievalCardGame.Data;
using MedievalCardGame.Diagnostics;

namespace MedievalCardGame.Domain;

public sealed class KingdomState
{
    private readonly Dictionary<KingdomResourceId, int> _resources = new();
    private readonly Dictionary<FactionId, Vector2I> _factions = new();
    private readonly List<DeckResource> _activeDecks = new();
    private readonly Queue<EventAbstract> _followUpEvents = new();

    public IReadOnlyDictionary<KingdomResourceId, int> Resources => _resources;
    public IReadOnlyDictionary<FactionId, Vector2I> Factions => _factions;
    public IReadOnlyList<DeckResource> ActiveDecks => _activeDecks;
    public int CurrentTurn { get; private set; } = 1;

    public KingdomState()
    {
        foreach (KingdomResourceId resourceId in Enum.GetValues<KingdomResourceId>())
        {
            _resources[resourceId] = 50;
        }

        foreach (FactionId factionId in Enum.GetValues<FactionId>())
        {
            _factions[factionId] = new Vector2I(50, 0);
        }
    }

    public int GetResource(KingdomResourceId resourceId) => _resources[resourceId];

    public void SetResource(KingdomResourceId resourceId, int value)
    {
        int previous = _resources[resourceId];
        _resources[resourceId] = value;
        GameLog.Info(
            "RESOURCE",
            $"{resourceId}: {previous} -> {value} ({FormatDelta(value - previous)})");
    }

    public void ChangeResource(KingdomResourceId resourceId, int amount)
    {
        SetResource(resourceId, GetResource(resourceId) + amount);
    }

    public Vector2I GetFaction(FactionId factionId) => _factions[factionId];

    public int GetFactionValue(FactionId factionId, FactionProperty property)
    {
        Vector2I faction = GetFaction(factionId);
        return property == FactionProperty.Power ? faction.X : faction.Y;
    }

    public long GetFactionMetric(FactionId factionId, FactionMetric metric)
    {
        Vector2I faction = GetFaction(factionId);
        return metric switch
        {
            FactionMetric.Power => faction.X,
            FactionMetric.Loyalty => faction.Y,
            FactionMetric.Influence => (long)faction.X * faction.Y,
            _ => 0,
        };
    }

    public void SetFactionValue(FactionId factionId, FactionProperty property, int value)
    {
        Vector2I faction = GetFaction(factionId);
        int previous = property == FactionProperty.Power ? faction.X : faction.Y;
        _factions[factionId] = property == FactionProperty.Power
            ? new Vector2I(value, faction.Y)
            : new Vector2I(faction.X, value);
        GameLog.Info(
            "FACTION",
            $"{factionId}.{property}: {previous} -> {value} ({FormatDelta(value - previous)})");
    }

    public void ChangeFactionValue(FactionId factionId, FactionProperty property, int amount)
    {
        SetFactionValue(factionId, property, GetFactionValue(factionId, property) + amount);
    }

    public bool IsDeckActive(string deckId)
    {
        return _activeDecks.Any(deck => string.Equals(deck.Id, deckId, StringComparison.Ordinal));
    }

    public bool AddDeck(DeckResource deck)
    {
        if (string.IsNullOrWhiteSpace(deck.Id) || IsDeckActive(deck.Id))
        {
            GameLog.Detail(
                "DECK",
                $"Add ignored: id={GameLog.OneLine(deck.Id)} alreadyActive={IsDeckActive(deck.Id)}");
            return false;
        }

        _activeDecks.Add(deck);
        GameLog.Info("DECK", $"Added {deck.Id}; active=[{FormatActiveDecks()}]");
        return true;
    }

    public bool RemoveDeck(string deckId)
    {
        int index = _activeDecks.FindIndex(
            deck => string.Equals(deck.Id, deckId, StringComparison.Ordinal));

        if (index < 0)
        {
            GameLog.Detail("DECK", $"Remove ignored: {GameLog.OneLine(deckId)} is not active");
            return false;
        }

        _activeDecks.RemoveAt(index);
        GameLog.Info("DECK", $"Removed {deckId}; active=[{FormatActiveDecks()}]");
        return true;
    }

    public void ReplaceDeck(string replacedDeckId, DeckResource replacement)
    {
        GameLog.Info("DECK", $"Replacing {replacedDeckId} -> {replacement.Id}");
        RemoveDeck(replacedDeckId);
        AddDeck(replacement);
    }

    public void QueueFollowUp(EventAbstract eventResource)
    {
        _followUpEvents.Enqueue(eventResource);
        GameLog.Info(
            "QUEUE",
            $"Enqueued event={eventResource.Id}; pending={_followUpEvents.Count}");
    }

    public bool TryDequeueFollowUp(out EventAbstract? eventResource)
    {
        bool dequeued = _followUpEvents.TryDequeue(out eventResource);
        if (dequeued && eventResource is not null)
        {
            GameLog.Info(
                "QUEUE",
                $"Dequeued event={eventResource.Id}; pending={_followUpEvents.Count}");
        }

        return dequeued;
    }

    public void AdvanceTurn()
    {
        CurrentTurn++;
        GameLog.Info("TURN", $"Advanced to {CurrentTurn}");
    }

    public IReadOnlyList<EventAbstract> GetFollowUpSnapshot() => _followUpEvents.ToArray();

    public static KingdomState Restore(
        IReadOnlyDictionary<KingdomResourceId, int> resources,
        IReadOnlyDictionary<FactionId, Vector2I> factions,
        IEnumerable<DeckResource> activeDecks,
        IEnumerable<EventAbstract> followUpEvents,
        int currentTurn)
    {
        if (currentTurn < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(currentTurn));
        }

        KingdomState state = new();
        foreach (KingdomResourceId resourceId in Enum.GetValues<KingdomResourceId>())
        {
            state._resources[resourceId] = resources[resourceId];
        }

        foreach (FactionId factionId in Enum.GetValues<FactionId>())
        {
            state._factions[factionId] = factions[factionId];
        }

        state._activeDecks.Clear();
        state._activeDecks.AddRange(activeDecks);
        state._followUpEvents.Clear();
        foreach (EventAbstract eventResource in followUpEvents)
        {
            state._followUpEvents.Enqueue(eventResource);
        }

        state.CurrentTurn = currentTurn;
        GameLog.Info(
            "RESTORE",
            $"Kingdom turn={currentTurn} decks=[{state.FormatActiveDecks()}] "
            + $"queued={state._followUpEvents.Count}");
        return state;
    }

    private string FormatActiveDecks() => string.Join(",", _activeDecks.Select(deck => deck.Id));

    private static string FormatDelta(int delta) => delta > 0 ? $"+{delta}" : delta.ToString();
}
