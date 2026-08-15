using MedievalCardGame.Data;
using MedievalCardGame.Data.Conditions;
using MedievalCardGame.Data.Effects;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Content;

public sealed class ContentCatalog
{
    private readonly Dictionary<string, DeckResource> _decks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EventAbstract> _events = new(StringComparer.Ordinal);
    private readonly string[] _initialDeckIds;

    public IReadOnlyDictionary<string, DeckResource> Decks => _decks;
    public IReadOnlyDictionary<string, EventAbstract> Events => _events;

    public ContentCatalog(
        IEnumerable<DeckResource> decks,
        IEnumerable<EventAbstract> additionalEvents,
        IEnumerable<string> initialDeckIds)
    {
        foreach (DeckResource deck in decks)
        {
            RegisterDeck(deck);
        }

        foreach (EventAbstract eventResource in additionalEvents)
        {
            RegisterEvent(eventResource);
        }

        _initialDeckIds = initialDeckIds.ToArray();
        foreach (string deckId in _initialDeckIds)
        {
            if (!_decks.ContainsKey(deckId))
            {
                throw new InvalidOperationException($"Initial deck is not registered: {deckId}");
            }
        }

        ValidateAvailabilityConditionMetrics();
        ValidateTerminalChoices();
    }

    public KingdomState CreateInitialState()
    {
        KingdomState state = new();
        foreach (string deckId in _initialDeckIds)
        {
            state.AddDeck(_decks[deckId]);
        }

        return state;
    }

    public bool TryGetDeck(string id, out DeckResource? deck) => _decks.TryGetValue(id, out deck);

    public bool TryGetEvent(string id, out EventAbstract? eventResource) =>
        _events.TryGetValue(id, out eventResource);

    private void RegisterDeck(DeckResource deck)
    {
        if (string.IsNullOrWhiteSpace(deck.Id))
        {
            throw new InvalidOperationException("Every deck requires a stable ID.");
        }

        if (!_decks.TryAdd(deck.Id, deck))
        {
            throw new InvalidOperationException($"Duplicate deck ID: {deck.Id}");
        }

        foreach (EventAbstract eventResource in deck.Events)
        {
            if (eventResource is not null)
            {
                RegisterEvent(eventResource);
            }
        }
    }

    private void RegisterEvent(EventAbstract eventResource)
    {
        if (string.IsNullOrWhiteSpace(eventResource.Id))
        {
            throw new InvalidOperationException("Every event requires a stable ID.");
        }

        if (eventResource.Choices.Count == 0)
        {
            throw new InvalidOperationException($"Event {eventResource.Id} has no authored choices.");
        }

        if (eventResource.Choices.Count > EventAbstract.MaximumChoiceCount)
        {
            throw new InvalidOperationException(
                $"Event {eventResource.Id} has {eventResource.Choices.Count} choices; "
                + $"the supported maximum is {EventAbstract.MaximumChoiceCount}.");
        }

        if (_events.TryGetValue(eventResource.Id, out EventAbstract? existing))
        {
            if (!ReferenceEquals(existing, eventResource))
            {
                throw new InvalidOperationException($"Duplicate event ID: {eventResource.Id}");
            }

            return;
        }

        _events[eventResource.Id] = eventResource;
        foreach (EventChoice choice in eventResource.Choices)
        {
            if (choice is null)
            {
                throw new InvalidOperationException($"Event {eventResource.Id} contains a null choice.");
            }

            if (choice.NextEvent is not null)
            {
                RegisterEvent(choice.NextEvent);
            }
        }
    }

    private void ValidateTerminalChoices()
    {
        foreach (EventAbstract eventResource in _events.Values)
        {
            if (eventResource.OnDrawEffects.Any(effect =>
                    effect is SuccessionEffect or GameOverEffect))
            {
                throw new InvalidOperationException(
                    $"Event {eventResource.Id} places a succession or game-over effect on draw.");
            }

            List<EventChoice> successionChoices = eventResource.Choices
                .Where(choice => choice.Effects.Any(effect => effect is SuccessionEffect))
                .ToList();
            List<EventChoice> gameOverChoices = eventResource.Choices
                .Where(choice => choice.Effects.Any(effect => effect is GameOverEffect))
                .ToList();

            foreach (EventChoice choice in eventResource.Choices)
            {
                bool hasSuccession = choice.Effects.Any(effect => effect is SuccessionEffect);
                bool hasGameOver = choice.Effects.Any(effect => effect is GameOverEffect);
                if (hasSuccession && hasGameOver)
                {
                    throw new InvalidOperationException(
                        $"Event {eventResource.Id} has a choice containing both succession and game over.");
                }

                if (hasSuccession && !RequiresHeir(choice, mustBeActive: true))
                {
                    throw new InvalidOperationException(
                        $"Event {eventResource.Id} has a succession choice that does not require an active heir.");
                }

                if (hasSuccession
                    && choice.Effects.Count(effect => effect is SuccessionEffect) != 1)
                {
                    throw new InvalidOperationException(
                        $"Event {eventResource.Id} has a choice with multiple succession effects.");
                }

                if (!hasGameOver)
                {
                    continue;
                }

                if (!RequiresHeir(choice, mustBeActive: false))
                {
                    throw new InvalidOperationException(
                        $"Event {eventResource.Id} has a game-over choice that does not require an inactive heir.");
                }

                if (choice.Effects.Count(effect => effect is GameOverEffect) != 1)
                {
                    throw new InvalidOperationException(
                        $"Event {eventResource.Id} has a choice with multiple game-over effects.");
                }

                foreach (GameOverEffect effect in choice.Effects.OfType<GameOverEffect>())
                {
                    if (effect.Cause != GameOverCause.NoHeir)
                    {
                        throw new InvalidOperationException(
                            $"Event {eventResource.Id} has a game-over effect without the NoHeir cause.");
                    }
                }
            }

            if (successionChoices.Count != gameOverChoices.Count
                || successionChoices.Count > 1)
            {
                throw new InvalidOperationException(
                    $"Event {eventResource.Id} must pair one heir succession choice with one no-heir game-over choice.");
            }
        }
    }

    private void ValidateAvailabilityConditionMetrics()
    {
        foreach (EventAbstract eventResource in _events.Values)
        {
            ValidateAvailabilityConditions(eventResource.Id, "event", eventResource.Conditions);
            foreach ((EventChoice choice, int index) in eventResource.Choices.Select(
                         (choice, index) => (choice, index)))
            {
                ValidateAvailabilityConditions(
                    eventResource.Id,
                    $"choice {index + 1}",
                    choice.Conditions);
            }
        }
    }

    private static void ValidateAvailabilityConditions(
        string eventId,
        string owner,
        IEnumerable<ConditionAbstract> conditions)
    {
        foreach (FactionCondition condition in conditions.OfType<FactionCondition>())
        {
            if (condition.Metric is FactionMetric.Power or FactionMetric.Loyalty)
            {
                throw new InvalidOperationException(
                    $"Event {eventId} {owner} uses raw {condition.Metric} availability; "
                    + "use the matching band metric.");
            }

            if (condition.Metric == FactionMetric.PowerBand
                && !Enum.IsDefined(condition.PowerBandValue))
            {
                throw new InvalidOperationException(
                    $"Event {eventId} {owner} uses an invalid PowerBand tag.");
            }

            if (condition.Metric == FactionMetric.LoyaltyBand
                && !Enum.IsDefined(condition.LoyaltyBandValue))
            {
                throw new InvalidOperationException(
                    $"Event {eventId} {owner} uses an invalid LoyaltyBand tag.");
            }
        }
    }

    private static bool RequiresHeir(EventChoice choice, bool mustBeActive)
    {
        return choice.Conditions.Count == 1
            && choice.Conditions[0] is DeckCondition condition
            && string.Equals(condition.DeckId, "heir", StringComparison.Ordinal)
            && condition.MustBeActive == mustBeActive;
    }
}
