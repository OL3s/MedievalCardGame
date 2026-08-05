using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Weights;

[GlobalClass]
public partial class DeckWeightModifier : WeightModifierAbstract
{
    [Export] public string DeckId { get; set; } = string.Empty;
    [Export] public bool MustBeActive { get; set; } = true;
    [Export] public float WeightChange { get; set; }

    public override float GetAdjustment(KingdomState state, RandomNumberGenerator random)
    {
        return state.IsDeckActive(DeckId) == MustBeActive ? WeightChange : 0.0f;
    }
}
