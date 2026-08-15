using Godot;
using MedievalCardGame.Domain;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Data.Effects;

[GlobalClass]
public partial class GameOverEffect : EffectAbstract
{
    [Export] public GameOverCause Cause { get; set; }
    [Export(PropertyHint.MultilineText)] public string Reason { get; set; } = "The dynasty has ended.";

    public override void Apply(GameSession session)
    {
        session.EndGame(Cause, Reason);
    }
}
