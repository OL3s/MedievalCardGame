using Godot;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Data.Effects;

[GlobalClass]
public partial class QueueEventEffect : EffectAbstract
{
    [Export] public string EventId { get; set; } = string.Empty;

    public EventAbstract? Event { get; private set; }

    internal void BindEvent(EventAbstract eventResource)
    {
        Event = eventResource;
    }

    public override void Apply(GameSession session)
    {
        if (Event is not null)
        {
            session.State.QueueFollowUp(Event);
        }
    }
}
