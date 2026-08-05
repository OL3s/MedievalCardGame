using Godot;
using MedievalCardGame.Domain;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Data.Effects;

[GlobalClass]
public partial class FactionEffect : EffectAbstract
{
    [Export] public FactionId FactionId { get; set; }
    [Export] public FactionProperty Property { get; set; }
    [Export] public ValueOperation Operation { get; set; }
    [Export] public int Value { get; set; }

    public override void Apply(GameSession session)
    {
        if (Operation == ValueOperation.Set)
        {
            session.State.SetFactionValue(FactionId, Property, Value);
            return;
        }

        session.State.ChangeFactionValue(FactionId, Property, Value);
    }
}
