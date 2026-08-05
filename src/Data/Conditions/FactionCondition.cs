using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Conditions;

[GlobalClass]
public partial class FactionCondition : ConditionAbstract
{
    [Export] public FactionId FactionId { get; set; }
    [Export] public FactionMetric Metric { get; set; }
    [Export] public ComparisonOperator Comparison { get; set; }
    [Export] public long Value { get; set; }

    public override bool IsMet(KingdomState state)
    {
        long current = state.GetFactionMetric(FactionId, Metric);
        return ValueComparison.Evaluate(current, Comparison, Value);
    }
}
