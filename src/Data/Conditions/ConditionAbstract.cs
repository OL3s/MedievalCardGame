using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Conditions;

[GlobalClass]
public abstract partial class ConditionAbstract : Resource
{
    public abstract bool IsMet(KingdomState state);
}
