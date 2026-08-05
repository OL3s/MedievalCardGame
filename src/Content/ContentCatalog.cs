using MedievalCardGame.Data;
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
}
