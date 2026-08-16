using Godot;
using MedievalCardGame.Data;
using MedievalCardGame.Data.Weights;
using MedievalCardGame.Diagnostics;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Systems;

public sealed class EventSelector
{
    private readonly RandomNumberGenerator _random;
    private readonly EventResolver _resolver;

    public EventSelector(RandomNumberGenerator random, EventResolver resolver)
    {
        _random = random;
        _resolver = resolver;
    }

    public EventSelection? SelectEvent(
        KingdomState state,
        Func<EventAbstract, bool> canAppear)
    {
        List<WeightedDeck> deckCandidates = new();

        foreach (DeckResource deck in DeckManager.GetSelectableDecks(state))
        {
            List<EventAbstract> eventCandidates = new();

            foreach (EventAbstract eventResource in deck.Events)
            {
                if (eventResource is null)
                {
                    GameLog.Warning("DRAW", $"deck={deck.Id} contains a null event");
                    continue;
                }

                if (!canAppear(eventResource))
                {
                    continue;
                }

                int activeChoiceCount = _resolver.GetActiveChoices(eventResource, state).Count;
                if (activeChoiceCount == 0)
                {
                    GameLog.Detail("FILTER", $"event={eventResource.Id} reason=no-valid-choices");
                    continue;
                }

                eventCandidates.Add(eventResource);
                GameLog.Detail(
                    "CANDIDATE",
                    $"deck={deck.Id} event={eventResource.Id} validChoices={activeChoiceCount}");
            }

            float deckWeight = CalculateDeckWeight(deck, state);
            if (eventCandidates.Count > 0 && deckWeight > 0.0f)
            {
                deckCandidates.Add(new WeightedDeck(deck, deckWeight, eventCandidates));
                GameLog.Detail(
                    "CANDIDATE",
                    $"deck={deck.Id} weight={deckWeight:0.###} events={eventCandidates.Count}");
            }
            else
            {
                GameLog.Detail(
                    "FILTER",
                    $"deck={deck.Id} reason="
                    + (eventCandidates.Count == 0 ? "no-valid-events" : "non-positive-weight"));
            }
        }

        WeightedDeck? selectedDeck = PickWeighted(
            deckCandidates,
            candidate => candidate.Weight,
            candidate => candidate.Deck.Id,
            "deck");
        if (selectedDeck is null)
        {
            return null;
        }

        List<WeightedEvent> weightedEvents = new();
        foreach (EventAbstract eventResource in selectedDeck.Events)
        {
            float weight = CalculateEventWeight(eventResource, state);
            if (weight > 0.0f)
            {
                weightedEvents.Add(new WeightedEvent(eventResource, weight));
            }
            else
            {
                GameLog.Detail("FILTER", $"event={eventResource.Id} reason=non-positive-weight");
            }
        }

        WeightedEvent? selectedEvent = PickWeighted(
            weightedEvents,
            candidate => candidate.Weight,
            candidate => candidate.Event.Id,
            "event");
        return selectedEvent is null
            ? null
            : new EventSelection(selectedEvent.Event, selectedDeck.Deck);
    }

    internal float CalculateEventWeight(EventAbstract eventResource, KingdomState state)
    {
        return CalculateWeight("event", eventResource.Id, eventResource.BaseWeight, eventResource.WeightModifiers, state);
    }

    public float CalculateDeckWeight(DeckResource deck, KingdomState state)
    {
        return CalculateWeight("deck", deck.Id, deck.BaseWeight, deck.WeightModifiers, state);
    }

    private float CalculateWeight(
        string ownerType,
        string ownerId,
        float baseWeight,
        IEnumerable<WeightModifierAbstract> modifiers,
        KingdomState state)
    {
        float weight = baseWeight;

        foreach (WeightModifierAbstract modifier in modifiers)
        {
            if (modifier is not null)
            {
                float adjustment = modifier.GetAdjustment(state, _random);
                weight += adjustment;
                GameLog.Detail(
                    "WEIGHT",
                    $"{ownerType}={ownerId} modifier={modifier.GetType().Name} "
                    + $"adjustment={adjustment:+0.###;-0.###;0} running={weight:0.###}");
            }
        }

        return Mathf.Max(0.0f, weight);
    }

    private T? PickWeighted<T>(
        IReadOnlyList<T> candidates,
        Func<T, float> getWeight,
        Func<T, string> getId,
        string poolName)
        where T : class
    {
        float totalWeight = candidates.Sum(candidate => Mathf.Max(0.0f, getWeight(candidate)));
        if (totalWeight <= 0.0f)
        {
            GameLog.Warning("SELECT", $"pool={poolName} has no positive candidate weight");
            return null;
        }

        float roll = _random.RandfRange(0.0f, totalWeight);
        float originalRoll = roll;
        foreach (T candidate in candidates)
        {
            float candidateWeight = Mathf.Max(0.0f, getWeight(candidate));
            roll -= candidateWeight;
            if (roll <= 0.0f)
            {
                GameLog.Info(
                    "SELECT",
                    $"pool={poolName} selected={getId(candidate)} weight={candidateWeight:0.###} "
                    + $"roll={originalRoll:0.###}/{totalWeight:0.###}");
                return candidate;
            }
        }

        T fallback = candidates[^1];
        GameLog.Info(
            "SELECT",
            $"pool={poolName} selected={getId(fallback)} fallback=true "
            + $"roll={originalRoll:0.###}/{totalWeight:0.###}");
        return fallback;
    }

    private sealed record WeightedEvent(EventAbstract Event, float Weight);
    private sealed record WeightedDeck(
        DeckResource Deck,
        float Weight,
        IReadOnlyList<EventAbstract> Events);
}

public sealed record EventSelection(EventAbstract Event, DeckResource SourceDeck);
