using Godot;
using MedievalCardGame.Domain;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Data.Effects;

[GlobalClass]
public partial class ResourceEffect : EffectAbstract
{
    [Export] public KingdomResourceId ResourceId { get; set; }
    [Export] public ValueChange Change { get; set; }

    public override void Apply(GameSession session)
    {
        session.State.ChangeResource(ResourceId, ValueChanges.GetDelta(Change));
    }
}
