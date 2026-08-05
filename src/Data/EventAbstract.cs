using Godot;
using MedievalCardGame.Data.Conditions;
using MedievalCardGame.Data.Effects;
using MedievalCardGame.Data.Weights;

namespace MedievalCardGame.Data;

[GlobalClass]
public abstract partial class EventAbstract : Resource
{
    public const int MaximumChoiceCount = 9;

    [Export] public string Id { get; set; } = string.Empty;
    [Export] public string Title { get; set; } = string.Empty;
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = string.Empty;
    [Export] public Texture2D? Image { get; set; }
    [Export(PropertyHint.Range, "0,100,0.1,or_greater")]
    public float BaseWeight { get; set; } = 1.0f;
    [Export] public Godot.Collections.Array<ConditionAbstract> Conditions { get; set; } = new();
    [Export] public Godot.Collections.Array<WeightModifierAbstract> WeightModifiers { get; set; } = new();
    [Export] public Godot.Collections.Array<EffectAbstract> OnDrawEffects { get; set; } = new();
    [Export] public Godot.Collections.Array<EventChoice> Choices { get; set; } = new();
    [Export(PropertyHint.Range, "0,1000,1,or_greater")]
    public int Cooldown { get; set; }
    [Export(PropertyHint.Range, "-1,1000,1,or_greater")]
    public int MaximumAppearances { get; set; } = -1;
}
