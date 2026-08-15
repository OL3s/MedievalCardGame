using Godot;

namespace MedievalCardGame.Data;

[GlobalClass]
public partial class ContentManifest : Resource
{
    [Export] public Godot.Collections.Array<DeckResource> Decks { get; set; } = new();
    [Export] public Godot.Collections.Array<EventAbstract> Events { get; set; } = new();
    [Export] public string[] InitialDeckIds { get; set; } = Array.Empty<string>();
}
