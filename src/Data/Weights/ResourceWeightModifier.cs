using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Weights;

[GlobalClass]
public partial class ResourceWeightModifier : WeightModifierAbstract
{
    [Export] public KingdomResourceId ResourceId { get; set; }
    [Export] public ComparisonOperator Comparison { get; set; }
    [Export] public ResourceBand BandValue { get; set; }
    [Export] public float WeightChange { get; set; }

    public override float GetAdjustment(KingdomState state, RandomNumberGenerator random)
    {
        ResourceBand current = ResourceBands.GetBand(state.GetResource(ResourceId));
        return ValueComparison.Evaluate((long)current, Comparison, (long)BandValue)
            ? WeightChange
            : 0.0f;
    }
}
