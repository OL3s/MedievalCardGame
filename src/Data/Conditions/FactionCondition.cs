using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Conditions;

[GlobalClass]
public partial class FactionCondition : ConditionAbstract
{
    [Export] public FactionId FactionId { get; set; }
    [Export] public FactionProperty Property { get; set; }
    [Export] public ComparisonOperator Comparison { get; set; }
    [Export] public int Value { get; set; }

    public override bool IsMet(KingdomState state)
    {
        int current = state.GetFactionValue(FactionId, Property);
        return ValueComparison.Evaluate(current, Comparison, Value);
    }
}
