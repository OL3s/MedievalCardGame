using Godot;
using MedievalCardGame.Data.Weights;

namespace MedievalCardGame.Data;

[GlobalClass]
public partial class DeckResource : Resource
{
    [Export] public string Id { get; set; } = string.Empty;
    [Export] public string DisplayName { get; set; } = string.Empty;
    [Export] public Texture2D? Icon { get; set; }
    [Export(PropertyHint.Range, "0,100,0.1,or_greater")]
    public float BaseWeight { get; set; } = 1.0f;
    [Export] public Godot.Collections.Array<WeightModifierAbstract> WeightModifiers { get; set; } = new();
    [Export] public Godot.Collections.Array<EventAbstract> Events { get; set; } = new();
    [Export] public string[] SuppressedDeckIds { get; set; } = Array.Empty<string>();
}
