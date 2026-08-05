using MedievalCardGame.Data;
using MedievalCardGame.Diagnostics;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Systems;

public static class DeckManager
{
    public static IReadOnlyList<DeckResource> GetSelectableDecks(KingdomState state)
    {
        HashSet<string> suppressedDeckIds = new(StringComparer.Ordinal);

        foreach (DeckResource deck in state.ActiveDecks)
        {
            foreach (string suppressedDeckId in deck.SuppressedDeckIds)
            {
                suppressedDeckIds.Add(suppressedDeckId);
            }
        }

        DeckResource[] selectableDecks = state.ActiveDecks
            .Where(deck => !suppressedDeckIds.Contains(deck.Id))
            .ToArray();

        GameLog.Detail(
            "DECKS",
            $"active=[{string.Join(",", state.ActiveDecks.Select(deck => deck.Id))}] "
            + $"suppressed=[{string.Join(",", suppressedDeckIds)}] "
            + $"selectable=[{string.Join(",", selectableDecks.Select(deck => deck.Id))}]");

        return selectableDecks;
    }
}
