using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Data.Conditions;

[GlobalClass]
public partial class DeckCondition : ConditionAbstract
{
    [Export] public string DeckId { get; set; } = string.Empty;
    [Export] public bool MustBeActive { get; set; } = true;

    public override bool IsMet(KingdomState state)
    {
        return state.IsDeckActive(DeckId) == MustBeActive;
    }
}
