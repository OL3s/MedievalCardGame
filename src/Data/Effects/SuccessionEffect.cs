using Godot;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Data.Effects;

[GlobalClass]
public partial class SuccessionEffect : EffectAbstract
{
    [Export] public string[] RulerSpecificDeckIds { get; set; } = Array.Empty<string>();
    [Export] public DeckResource? NewRelationshipDeck { get; set; }
    [Export] public EventAbstract? IntroductionEvent { get; set; }

    public override void Apply(GameSession session)
    {
        session.ApplySuccession(RulerSpecificDeckIds, NewRelationshipDeck, IntroductionEvent);
    }
}
