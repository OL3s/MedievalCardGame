using Godot;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Data.Effects;

[GlobalClass]
public abstract partial class EffectAbstract : Resource
{
    public abstract void Apply(GameSession session);
}
