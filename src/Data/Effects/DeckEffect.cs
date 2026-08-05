using Godot;
using MedievalCardGame.Domain;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Data.Effects;

[GlobalClass]
public partial class DeckEffect : EffectAbstract
{
    [Export] public DeckOperation Operation { get; set; }
    [Export] public string ReplacedOrRemovedDeckId { get; set; } = string.Empty;
    [Export] public DeckResource? Deck { get; set; }

    public override void Apply(GameSession session)
    {
        switch (Operation)
        {
            case DeckOperation.Add when Deck is not null:
                session.State.AddDeck(Deck);
                break;
            case DeckOperation.Remove:
                session.State.RemoveDeck(
                    string.IsNullOrWhiteSpace(ReplacedOrRemovedDeckId)
                        ? Deck?.Id ?? string.Empty
                        : ReplacedOrRemovedDeckId);
                break;
            case DeckOperation.Replace when Deck is not null:
                session.State.ReplaceDeck(ReplacedOrRemovedDeckId, Deck);
                break;
        }
    }
}
