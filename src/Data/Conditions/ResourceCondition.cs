using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Conditions;

[GlobalClass]
public partial class ResourceCondition : ConditionAbstract
{
    [Export] public KingdomResourceId ResourceId { get; set; }
    [Export] public ComparisonOperator Comparison { get; set; }
    [Export] public ResourceBand BandValue { get; set; }

    public override bool IsMet(KingdomState state)
    {
        ResourceBand current = ResourceBands.GetBand(state.GetResource(ResourceId));
        return ValueComparison.Evaluate((long)current, Comparison, (long)BandValue);
    }
}
