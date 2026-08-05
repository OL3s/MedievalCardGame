using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Weights;

[GlobalClass]
public partial class RandomWeightModifier : WeightModifierAbstract
{
    [Export] public float Minimum { get; set; } = -1.0f;
    [Export] public float Maximum { get; set; } = 1.0f;

    public override float GetAdjustment(KingdomState state, RandomNumberGenerator random)
    {
        return random.RandfRange(Mathf.Min(Minimum, Maximum), Mathf.Max(Minimum, Maximum));
    }
}
