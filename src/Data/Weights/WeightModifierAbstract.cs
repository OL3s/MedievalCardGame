using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Weights;

[GlobalClass]
public abstract partial class WeightModifierAbstract : Resource
{
    public abstract float GetAdjustment(KingdomState state, RandomNumberGenerator random);
}
