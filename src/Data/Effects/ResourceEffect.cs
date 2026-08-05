using Godot;
using MedievalCardGame.Domain;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Data.Effects;

[GlobalClass]
public partial class ResourceEffect : EffectAbstract
{
    [Export] public KingdomResourceId ResourceId { get; set; }
    [Export] public ValueOperation Operation { get; set; }
    [Export] public int Value { get; set; }

    public override void Apply(GameSession session)
    {
        if (Operation == ValueOperation.Set)
        {
            session.State.SetResource(ResourceId, Value);
            return;
        }

        session.State.ChangeResource(ResourceId, Value);
    }
}
