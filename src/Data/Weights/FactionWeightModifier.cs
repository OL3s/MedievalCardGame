using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Weights;

[GlobalClass]
public partial class FactionWeightModifier : WeightModifierAbstract
{
    [Export] public FactionId FactionId { get; set; }
    [Export] public FactionMetric Metric { get; set; }
    [Export] public ComparisonOperator Comparison { get; set; }
    [Export] public long Value { get; set; }
    [Export] public float WeightChange { get; set; }

    public override float GetAdjustment(KingdomState state, RandomNumberGenerator random)
    {
        long current = state.GetFactionMetric(FactionId, Metric);
        return ValueComparison.Evaluate(current, Comparison, Value) ? WeightChange : 0.0f;
    }
}
