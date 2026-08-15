using Godot;
using MedievalCardGame.Domain;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Data.Effects;

[GlobalClass]
public partial class FactionEffect : EffectAbstract
{
    [Export] public FactionId FactionId { get; set; }
    [Export] public FactionProperty Property { get; set; }
    [Export] public ValueChange Change { get; set; }

    public override void Apply(GameSession session)
    {
        session.State.ChangeFactionValue(FactionId, Property, ValueChanges.GetDelta(Change));
    }
}
