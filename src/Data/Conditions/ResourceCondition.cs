using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Conditions;

[GlobalClass]
public partial class ResourceCondition : ConditionAbstract
{
    [Export] public KingdomResourceId ResourceId { get; set; }
    [Export] public ComparisonOperator Comparison { get; set; }
    [Export] public int Value { get; set; }

    public override bool IsMet(KingdomState state)
    {
        return ValueComparison.Evaluate(state.GetResource(ResourceId), Comparison, Value);
    }
}
