using MedievalCardGame.Domain;
using MedievalCardGame.Persistence;
using MedievalCardGame.Systems;

namespace MedievalCardGame.Application;

public sealed record RunFinalization(
    DynastyEndKind Kind,
    string Reason,
    DynastyRunSummary Summary,
    PlayerProfile PreviousProfile,
    PlayerProfile UpdatedProfile,
    bool NewlyAwarded,
    bool AwardPersisted,
    bool SaveInvalidated,
    string Warning)
{
    public bool Succeeded => AwardPersisted && SaveInvalidated;
}

public static class RunFinalizer
{
    public static RunFinalization Finalize(
        GameSession session,
        DynastyEndKind kind,
        PlayerProfile currentProfile,
        ProfileManager profileManager,
        SaveManager saveManager)
    {
        DynastyRunSummary summary = kind == DynastyEndKind.GameOver
            ? session.GetCompletedRunSummary()
            : session.GetAbandonedRunSummary();
        string reason = kind == DynastyEndKind.GameOver
            ? session.GameOverReason
            : "The current dynasty was abandoned.";

        if (!profileManager.Award(
                summary,
                out PlayerProfile updatedProfile,
                out bool newlyAwarded,
                out string profileError))
        {
            return new RunFinalization(
                kind,
                reason,
                summary,
                currentProfile,
                currentProfile,
                NewlyAwarded: false,
                AwardPersisted: false,
                SaveInvalidated: false,
                $"Progress could not be saved. The prior autosave was retained so this award can be retried. {profileError}");
        }

        if (!saveManager.InvalidateTerminalSave(out string saveError))
        {
            return new RunFinalization(
                kind,
                reason,
                summary,
                currentProfile,
                updatedProfile,
                newlyAwarded,
                AwardPersisted: true,
                SaveInvalidated: false,
                $"The old autosave could not be invalidated. Begin a new run before quitting. {saveError}");
        }

        return new RunFinalization(
            kind,
            reason,
            summary,
            currentProfile,
            updatedProfile,
            newlyAwarded,
            AwardPersisted: true,
            SaveInvalidated: true,
            string.Empty);
    }
}
