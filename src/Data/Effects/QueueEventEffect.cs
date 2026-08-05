using Godot;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Data.Effects;

[GlobalClass]
public partial class QueueEventEffect : EffectAbstract
{
    [Export] public EventAbstract? Event { get; set; }

    public override void Apply(GameSession session)
    {
        if (Event is not null)
        {
            session.State.QueueFollowUp(Event);
        }
    }
}
