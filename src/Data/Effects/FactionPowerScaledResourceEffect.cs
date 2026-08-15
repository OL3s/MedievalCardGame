using Godot;
using MedievalCardGame.Domain;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Data.Effects;

[GlobalClass]
public partial class FactionPowerScaledResourceEffect : EffectAbstract
{
    [Export] public KingdomResourceId ResourceId { get; set; }
    [Export] public FactionId ScalingFactionId { get; set; }
    [Export] public ValueChange BaseChange { get; set; }

    public override void Apply(GameSession session)
    {
        int power = session.State.GetFactionValue(ScalingFactionId, FactionProperty.Power);
        int delta = FactionPowerScaling.ResolveDelta(BaseChange, FactionBands.GetPowerBand(power));
        session.State.ChangeResource(ResourceId, delta);
    }
}
