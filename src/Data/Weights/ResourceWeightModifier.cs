using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Weights;

[GlobalClass]
public partial class ResourceWeightModifier : WeightModifierAbstract
{
    [Export] public KingdomResourceId ResourceId { get; set; }
    [Export] public ComparisonOperator Comparison { get; set; }
    [Export] public int Value { get; set; }
    [Export] public float WeightChange { get; set; }

    public override float GetAdjustment(KingdomState state, RandomNumberGenerator random)
    {
        return ValueComparison.Evaluate(state.GetResource(ResourceId), Comparison, Value)
            ? WeightChange
            : 0.0f;
    }
}
