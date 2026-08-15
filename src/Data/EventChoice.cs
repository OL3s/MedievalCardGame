using Godot;
using MedievalCardGame.Data.Conditions;
using MedievalCardGame.Data.Effects;

namespace MedievalCardGame.Data;

[GlobalClass]
public partial class EventChoice : Resource
{
    [Export(PropertyHint.MultilineText)] public string PreviewText { get; set; } = string.Empty;
    [Export(PropertyHint.MultilineText)] public string ResultText { get; set; } = string.Empty;
    [Export] public Godot.Collections.Array<ConditionAbstract> Conditions { get; set; } = new();
    [Export] public Godot.Collections.Array<EffectAbstract> Effects { get; set; } = new();
    [Export] public string NextEventId { get; set; } = string.Empty;

    public EventAbstract? NextEvent { get; private set; }

    internal void BindNextEvent(EventAbstract? nextEvent)
    {
        NextEvent = nextEvent;
    }
}
