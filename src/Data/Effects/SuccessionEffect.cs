using Godot;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Data.Effects;

[GlobalClass]
public partial class SuccessionEffect : EffectAbstract
{
    [Export] public string[] RulerSpecificDeckIds { get; set; } = Array.Empty<string>();
    [Export] public string NewRelationshipDeckId { get; set; } = string.Empty;
    [Export] public string IntroductionEventId { get; set; } = string.Empty;

    public DeckResource? NewRelationshipDeck { get; private set; }
    public EventAbstract? IntroductionEvent { get; private set; }

    internal void BindReferences(DeckResource? newRelationshipDeck, EventAbstract? introductionEvent)
    {
        NewRelationshipDeck = newRelationshipDeck;
        IntroductionEvent = introductionEvent;
    }

    public override void Apply(GameSession session)
    {
        session.ApplySuccession(RulerSpecificDeckIds, NewRelationshipDeck, IntroductionEvent);
    }
}
