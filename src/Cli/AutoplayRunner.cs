using Godot;
using MedievalCardGame.Content;
using MedievalCardGame.Data;
using MedievalCardGame.Diagnostics;
using MedievalCardGame.Domain;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Cli;

public static class AutoplayRunner
{
    private const ulong ChoiceSeedOffset = 0x9E3779B97F4A7C15UL;

    public static AutoplayResult Run(
        ContentCatalog catalog,
        int requestedEvents,
        ulong? requestedSeed)
    {
        GameLog.Info(
            "AUTOPLAY",
            $"Starting requested={requestedEvents} requestedSeed="
            + (requestedSeed?.ToString() ?? "random"));

        GameSession session = new(catalog.CreateInitialState(), requestedSeed);
        RandomNumberGenerator choiceRandom = new()
        {
            Seed = session.RandomSeed ^ ChoiceSeedOffset,
        };
        int resolvedEvents = 0;

        while (resolvedEvents < requestedEvents)
        {
            if (session.CurrentEvent is null && !session.DrawNextEvent())
            {
                if (session.IsGameOver)
                {
                    return Finish(session, requestedEvents, resolvedEvents, AutoplayOutcome.GameOver);
                }

                return Finish(session, requestedEvents, resolvedEvents, AutoplayOutcome.NoValidEvent);
            }

            EventAbstract eventResource = session.CurrentEvent!;
            if (session.ActiveChoices.Count == 0)
            {
                GameLog.Error(
                    "AUTOPLAY",
                    $"event={eventResource.Id} was presented without a valid choice");
                return Finish(session, requestedEvents, resolvedEvents, AutoplayOutcome.NoValidEvent);
            }

            int choiceIndex = choiceRandom.RandiRange(0, session.ActiveChoices.Count - 1);
            EventChoice choice = session.ActiveChoices[choiceIndex];
            GameLog.Info(
                "AUTOPLAY",
                $"step={resolvedEvents + 1}/{requestedEvents} event={eventResource.Id} "
                + $"randomChoice={choiceIndex} preview=\"{GameLog.OneLine(choice.PreviewText)}\"");

            if (session.ResolveChoice(choiceIndex) is null)
            {
                GameLog.Error(
                    "AUTOPLAY",
                    $"Failed to resolve event={eventResource.Id} choice={choiceIndex}");
                return Finish(session, requestedEvents, resolvedEvents, AutoplayOutcome.NoValidEvent);
            }

            resolvedEvents++;
            if (session.IsGameOver)
            {
                return Finish(session, requestedEvents, resolvedEvents, AutoplayOutcome.GameOver);
            }
        }

        return Finish(session, requestedEvents, resolvedEvents, AutoplayOutcome.LimitReached);
    }

    private static AutoplayResult Finish(
        GameSession session,
        int requestedEvents,
        int resolvedEvents,
        AutoplayOutcome outcome)
    {
        DynastyRunSummary? summary = session.IsGameOver
            ? session.GetCompletedRunSummary()
            : null;
        AutoplayResult result = new(
            requestedEvents,
            resolvedEvents,
            session.State.CurrentTurn,
            session.Generation,
            session.RandomSeed,
            outcome,
            session.GameOverReason,
            summary?.RulerCount ?? session.Generation,
            summary?.AwardedXp ?? session.ProjectedDynastyXp);

        GameLog.Info(
            "AUTOPLAY_SUMMARY",
            $"outcome={result.Outcome} requested={result.RequestedEvents} "
            + $"resolved={result.ResolvedEvents} turn={result.FinalTurn} "
            + $"reign={result.FinalReign} seed={result.Seed} "
            + $"rulers={result.RulerCount} dynastyXp={result.DynastyXp} "
            + $"reason=\"{GameLog.OneLine(result.Reason)}\"");
        return result;
    }
}

public enum AutoplayOutcome
{
    LimitReached,
    GameOver,
    NoValidEvent,
}

public sealed record AutoplayResult(
    int RequestedEvents,
    int ResolvedEvents,
    int FinalTurn,
    int FinalReign,
    ulong Seed,
    AutoplayOutcome Outcome,
    string Reason,
    int RulerCount,
    long DynastyXp)
{
    public int ExitCode => Outcome == AutoplayOutcome.NoValidEvent ? 2 : 0;
}
