using MedievalCardGame.Data;
using MedievalCardGame.Data.Effects;
using MedievalCardGame.Diagnostics;
using MedievalCardGame.Domain;

namespace MedievalCardGame.Systems;

public sealed class EventResolver
{
    public IReadOnlyList<EventChoice> GetActiveChoices(EventAbstract eventResource, KingdomState state)
    {
        List<EventChoice> activeChoices = new();

        foreach (EventChoice choice in eventResource.Choices)
        {
            if (choice is not null && ConditionEvaluator.AllMet(choice.Conditions, state))
            {
                activeChoices.Add(choice);
            }
        }

        GameLog.Detail(
            "CHOICES",
            $"event={eventResource.Id} valid={activeChoices.Count}/{eventResource.Choices.Count} "
            + $"choices=[{string.Join(" | ", activeChoices.Select(choice => GameLog.OneLine(choice.PreviewText)))}]");

        return activeChoices;
    }

    public ChoiceResolution ResolveChoice(GameSession session, EventChoice choice)
    {
        foreach (EffectAbstract effect in choice.Effects)
        {
            if (effect is null)
            {
                GameLog.Warning("EFFECT", "Skipped a null choice effect");
                continue;
            }

            GameLog.Detail("EFFECT", $"Applying {effect.GetType().Name}");
            effect.Apply(session);
        }

        if (choice.NextEvent is not null)
        {
            GameLog.Info("FOLLOW_UP", $"Choice queues event={choice.NextEvent.Id}");
            session.State.QueueFollowUp(choice.NextEvent);
        }

        return new ChoiceResolution(choice.ResultText);
    }
}

public sealed record ChoiceResolution(string ResultText);
