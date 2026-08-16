using Godot;
using MedievalCardGame.Data.Conditions;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Weights;

[GlobalClass]
public partial class ConditionalWeightModifier : WeightModifierAbstract
{
    [Export] public Godot.Collections.Array<ConditionAbstract> Conditions { get; set; } = new();
    [Export] public float WeightChange { get; set; }

    public override float GetAdjustment(KingdomState state, RandomNumberGenerator random)
    {
        foreach (ConditionAbstract condition in Conditions)
        {
            if (condition is null || !condition.IsMet(state))
            {
                return 0.0f;
            }
        }

        return WeightChange;
    }
}
