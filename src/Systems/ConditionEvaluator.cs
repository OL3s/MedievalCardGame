using MedievalCardGame.Data.Conditions;
using MedievalCardGame.Diagnostics;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Systems;

public static class ConditionEvaluator
{
    public static bool AllMet(IEnumerable<ConditionAbstract> conditions, KingdomState state)
    {
        foreach (ConditionAbstract condition in conditions)
        {
            if (condition is null)
            {
                GameLog.Warning("CONDITION", "Encountered a null condition");
                return false;
            }

            bool isMet = condition.IsMet(state);
            GameLog.Detail("CONDITION", $"{Describe(condition, state)} => {isMet}");
            if (!isMet)
            {
                return false;
            }
        }

        return true;
    }

    private static string Describe(ConditionAbstract condition, KingdomState state)
    {
        return condition switch
        {
            ResourceCondition resource =>
                $"resource={resource.ResourceId}.Band "
                + $"actual={ResourceBands.GetBand(state.GetResource(resource.ResourceId))} "
                + $"comparison={resource.Comparison} target={resource.BandValue}",
            FactionCondition faction =>
                $"faction={faction.FactionId}.{faction.Metric} "
                + $"actual={faction.GetCurrentValueDescription(state)} "
                + $"comparison={faction.Comparison} target={faction.ComparisonValueDescription}",
            DeckCondition deck =>
                $"deck={deck.DeckId} active={state.IsDeckActive(deck.DeckId)} "
                + $"requiredActive={deck.MustBeActive}",
            _ => $"type={condition.GetType().Name}",
        };
    }
}
