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
    [Export] public FactionPowerBand PowerBandValue { get; set; }
    [Export] public FactionLoyaltyBand LoyaltyBandValue { get; set; }

    public long ComparisonValue => Metric switch
    {
        FactionMetric.PowerBand => (long)PowerBandValue,
        FactionMetric.LoyaltyBand => (long)LoyaltyBandValue,
        _ => Value,
    };

    public string ComparisonValueDescription => Metric switch
    {
        FactionMetric.PowerBand => PowerBandValue.ToString(),
        FactionMetric.LoyaltyBand => LoyaltyBandValue.ToString(),
        _ => Value.ToString(),
    };

    public string GetCurrentValueDescription(KingdomState state)
    {
        long current = state.GetFactionMetric(FactionId, Metric);
        return Metric switch
        {
            FactionMetric.PowerBand => ((FactionPowerBand)current).ToString(),
            FactionMetric.LoyaltyBand => ((FactionLoyaltyBand)current).ToString(),
            _ => current.ToString(),
        };
    }

    public override bool IsMet(KingdomState state)
    {
        long current = state.GetFactionMetric(FactionId, Metric);
        return ValueComparison.Evaluate(current, Comparison, ComparisonValue);
    }
}
