using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Weights;

[GlobalClass]
public partial class FactionWeightModifier : WeightModifierAbstract
{
    [Export] public FactionId FactionId { get; set; }
    [Export] public FactionProperty Property { get; set; }
    [Export] public ComparisonOperator Comparison { get; set; }
    [Export] public int Value { get; set; }
    [Export] public float WeightChange { get; set; }

    public override float GetAdjustment(KingdomState state, RandomNumberGenerator random)
    {
        int current = state.GetFactionValue(FactionId, Property);
        return ValueComparison.Evaluate(current, Comparison, Value) ? WeightChange : 0.0f;
    }
}
