namespace MedievalCardGame.Domain;

public static class ValueChanges
{
    public static int GetDelta(ValueChange change)
    {
        return change switch
        {
            ValueChange.MinorLoss => -5,
            ValueChange.ModerateLoss => -10,
            ValueChange.MajorLoss => -20,
            ValueChange.MinorGain => 5,
            ValueChange.ModerateGain => 10,
            ValueChange.MajorGain => 20,
            _ => throw new ArgumentOutOfRangeException(nameof(change), change, "Unsupported value change."),
        };
    }
}
