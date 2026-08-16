using MedievalCardGame.Data;
using MedievalCardGame.Data.Conditions;
using MedievalCardGame.Data.Effects;
using MedievalCardGame.Data.Weights;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Content;

public sealed class ContentCatalog
{
    public const int MaximumChoiceConditions = 2;

    private readonly Dictionary<string, DeckResource> _decks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EventAbstract> _events = new(StringComparer.Ordinal);
    private readonly string[] _initialDeckIds;

    public IReadOnlyDictionary<string, DeckResource> Decks => _decks;
    public IReadOnlyDictionary<string, EventAbstract> Events => _events;
    public IReadOnlyList<string> InitialDeckIds => _initialDeckIds;

    public ContentCatalog(
        IEnumerable<DeckResource> decks,
        IEnumerable<EventAbstract> events,
        IEnumerable<string> initialDeckIds)
    {
        foreach (DeckResource? deck in decks)
        {
            if (deck is null)
            {
                throw new InvalidOperationException("The content manifest contains a null deck.");
            }

            RegisterDeck(deck);
        }

        foreach (EventAbstract? eventResource in events)
        {
            if (eventResource is null)
            {
                throw new InvalidOperationException("The content manifest contains a null event.");
            }

            RegisterEvent(eventResource);
        }

        ValidateDeckEventMembership();

        _initialDeckIds = initialDeckIds.ToArray();
        foreach (string deckId in _initialDeckIds)
        {
            if (!_decks.ContainsKey(deckId))
            {
                throw new InvalidOperationException($"Initial deck is not registered: {deckId}");
            }
        }

        ResolveReferences();
        ValidateAvailabilityConditionMetrics();
        ValidateWeightModifiers();
        ValidateEffects();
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

    }

    private void ValidateDeckEventMembership()
    {
        foreach (DeckResource deck in _decks.Values)
        {
            foreach (EventAbstract eventResource in deck.Events)
            {
                if (eventResource is null)
                {
                    throw new InvalidOperationException($"Deck {deck.Id} contains a null event.");
                }

                if (!_events.TryGetValue(eventResource.Id, out EventAbstract? registered)
                    || !ReferenceEquals(registered, eventResource))
                {
                    throw new InvalidOperationException(
                        $"Deck {deck.Id} references event {eventResource.Id} outside the canonical manifest registry.");
                }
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

        }
    }

    private void ResolveReferences()
    {
        foreach (DeckResource deck in _decks.Values)
        {
            foreach (string suppressedDeckId in deck.SuppressedDeckIds)
            {
                RequireDeck(suppressedDeckId, $"Deck {deck.Id} suppression");
            }
        }

        foreach (EventAbstract eventResource in _events.Values)
        {
            ResolveConditions(eventResource.Id, "event", eventResource.Conditions);
            foreach ((EventChoice choice, int index) in eventResource.Choices.Select(
                         (choice, index) => (choice, index)))
            {
                string owner = $"choice {index + 1}";
                ResolveConditions(eventResource.Id, owner, choice.Conditions);
                ResolveEffects(eventResource.Id, owner, choice.Effects);
                choice.BindNextEvent(string.IsNullOrWhiteSpace(choice.NextEventId)
                    ? null
                    : RequireEvent(choice.NextEventId, $"Event {eventResource.Id} {owner} NextEvent"));
            }
        }
    }

    private void ResolveConditions(
        string eventId,
        string owner,
        IEnumerable<ConditionAbstract> conditions)
    {
        foreach (DeckCondition condition in conditions.OfType<DeckCondition>())
        {
            RequireDeck(condition.DeckId, $"Event {eventId} {owner} condition");
        }
    }

    private void ResolveEffects(
        string eventId,
        string owner,
        IEnumerable<EffectAbstract> effects)
    {
        foreach (EffectAbstract effect in effects)
        {
            switch (effect)
            {
                case DeckEffect deckEffect:
                    ResolveDeckEffect(eventId, owner, deckEffect);
                    break;
                case QueueEventEffect queueEffect:
                    queueEffect.BindEvent(RequireEvent(
                        queueEffect.EventId,
                        $"Event {eventId} {owner} queue effect"));
                    break;
                case SuccessionEffect successionEffect:
                    foreach (string deckId in successionEffect.RulerSpecificDeckIds)
                    {
                        RequireDeck(deckId, $"Event {eventId} {owner} succession cleanup");
                    }

                    DeckResource? relationshipDeck = string.IsNullOrWhiteSpace(
                        successionEffect.NewRelationshipDeckId)
                        ? null
                        : RequireDeck(
                            successionEffect.NewRelationshipDeckId,
                            $"Event {eventId} {owner} succession relationship");
                    EventAbstract? introductionEvent = string.IsNullOrWhiteSpace(
                        successionEffect.IntroductionEventId)
                        ? null
                        : RequireEvent(
                            successionEffect.IntroductionEventId,
                            $"Event {eventId} {owner} succession introduction");
                    successionEffect.BindReferences(relationshipDeck, introductionEvent);
                    break;
            }
        }
    }

    private void ResolveDeckEffect(string eventId, string owner, DeckEffect effect)
    {
        if (effect.Operation == DeckOperation.Remove)
        {
            RequireDeck(
                effect.ReplacedOrRemovedDeckId,
                $"Event {eventId} {owner} removed deck");
            effect.BindDeck(null);
            return;
        }

        if (effect.Operation == DeckOperation.Replace)
        {
            RequireDeck(
                effect.ReplacedOrRemovedDeckId,
                $"Event {eventId} {owner} replaced deck");
        }

        effect.BindDeck(RequireDeck(effect.DeckId, $"Event {eventId} {owner} target deck"));
    }

    private DeckResource RequireDeck(string id, string context)
    {
        if (string.IsNullOrWhiteSpace(id) || !_decks.TryGetValue(id, out DeckResource? deck))
        {
            throw new InvalidOperationException($"{context} references an unknown deck: {id}");
        }

        return deck;
    }

    private EventAbstract RequireEvent(string id, string context)
    {
        if (string.IsNullOrWhiteSpace(id) || !_events.TryGetValue(id, out EventAbstract? eventResource))
        {
            throw new InvalidOperationException($"{context} references an unknown event: {id}");
        }

        return eventResource;
    }

    private void ValidateTerminalChoices()
    {
        foreach (EventAbstract eventResource in _events.Values)
        {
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
                if (choice.Conditions.Count > MaximumChoiceConditions)
                {
                    throw new InvalidOperationException(
                        $"Event {eventResource.Id} choice {index + 1} exceeds the "
                        + $"{MaximumChoiceConditions}-condition presentation limit.");
                }

                ValidateAvailabilityConditions(
                    eventResource.Id,
                    $"choice {index + 1}",
                    choice.Conditions);
            }
        }
    }

    private void ValidateWeightModifiers()
    {
        foreach (DeckResource deck in _decks.Values)
        {
            ValidateWeightModifiers("Deck", deck.Id, deck.WeightModifiers);
        }

        foreach (EventAbstract eventResource in _events.Values)
        {
            ValidateWeightModifiers("Event", eventResource.Id, eventResource.WeightModifiers);
        }
    }

    private void ValidateWeightModifiers(
        string ownerType,
        string ownerId,
        IEnumerable<WeightModifierAbstract> modifiers)
    {
        foreach (WeightModifierAbstract modifier in modifiers)
        {
            if (modifier is null)
            {
                throw new InvalidOperationException($"{ownerType} {ownerId} contains a null weight modifier.");
            }

            if (modifier is ResourceWeightModifier resource
                && !Enum.IsDefined(resource.BandValue))
            {
                throw new InvalidOperationException(
                    $"{ownerType} {ownerId} uses an invalid resource-band weight tag.");
            }

            if (modifier is DeckWeightModifier deckModifier)
            {
                RequireDeck(deckModifier.DeckId, $"{ownerType} {ownerId} weight modifier");
            }

            if (modifier is ConditionalWeightModifier conditional)
            {
                if (conditional.Conditions.Count == 0
                    || conditional.Conditions.Any(condition => condition is null))
                {
                    throw new InvalidOperationException(
                        $"{ownerType} {ownerId} conditional weight modifier requires non-null conditions.");
                }

                ValidateAvailabilityConditions(ownerId, $"{ownerType} weight modifier", conditional.Conditions);
                foreach (DeckCondition condition in conditional.Conditions.OfType<DeckCondition>())
                {
                    RequireDeck(condition.DeckId, $"{ownerType} {ownerId} conditional weight modifier");
                }
            }

            if (modifier is not FactionWeightModifier faction)
            {
                continue;
            }

            if (faction.Metric is FactionMetric.Power or FactionMetric.Loyalty)
            {
                throw new InvalidOperationException(
                    $"{ownerType} {ownerId} uses raw {faction.Metric} weighting; use the matching band metric.");
            }

            if (faction.Metric == FactionMetric.PowerBand
                && !Enum.IsDefined(faction.PowerBandValue))
            {
                throw new InvalidOperationException(
                    $"{ownerType} {ownerId} uses an invalid PowerBand weight tag.");
            }

            if (faction.Metric == FactionMetric.LoyaltyBand
                && !Enum.IsDefined(faction.LoyaltyBandValue))
            {
                throw new InvalidOperationException(
                    $"{ownerType} {ownerId} uses an invalid LoyaltyBand weight tag.");
            }
        }
    }

    private static void ValidateAvailabilityConditions(
        string eventId,
        string owner,
        IEnumerable<ConditionAbstract> conditions)
    {
        foreach (ResourceCondition condition in conditions.OfType<ResourceCondition>())
        {
            if (!Enum.IsDefined(condition.BandValue))
            {
                throw new InvalidOperationException(
                    $"Event {eventId} {owner} uses an invalid resource-band tag.");
            }
        }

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

    private void ValidateEffects()
    {
        foreach (EventAbstract eventResource in _events.Values)
        {
            foreach ((EventChoice choice, int index) in eventResource.Choices.Select(
                         (choice, index) => (choice, index)))
            {
                ValidateEffects(eventResource.Id, $"choice {index + 1}", choice.Effects);
            }
        }
    }

    private static void ValidateEffects(
        string eventId,
        string owner,
        IEnumerable<EffectAbstract> effects)
    {
        foreach (EffectAbstract effect in effects)
        {
            if (effect is null)
            {
                throw new InvalidOperationException($"Event {eventId} {owner} contains a null effect.");
            }

            ValueChange? change = effect switch
            {
                ResourceEffect resource => resource.Change,
                FactionEffect faction => faction.Change,
                FactionPowerScaledResourceEffect scaled => scaled.BaseChange,
                _ => null,
            };
            if (change.HasValue
                && (change == ValueChange.Unspecified || !Enum.IsDefined(change.Value)))
            {
                throw new InvalidOperationException(
                    $"Event {eventId} {owner} uses an invalid value-change tag.");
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
