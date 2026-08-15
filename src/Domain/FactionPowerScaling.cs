namespace MedievalCardGame.Domain;

public static class FactionPowerScaling
{
    public static int GetPercentage(FactionPowerBand band)
    {
        return band switch
        {
            FactionPowerBand.Frail => 50,
            FactionPowerBand.Weak => 75,
            FactionPowerBand.Established => 100,
            FactionPowerBand.Strong => 150,
            FactionPowerBand.Dominant => 200,
            _ => throw new ArgumentOutOfRangeException(nameof(band), band, "Unsupported Power band."),
        };
    }

    public static int ResolveDelta(ValueChange change, FactionPowerBand band)
    {
        int baseDelta = ValueChanges.GetDelta(change);
        int magnitude = Math.Abs(baseDelta);
        int scaledMagnitude = (magnitude * GetPercentage(band) + 50) / 100;
        return Math.Sign(baseDelta) * scaledMagnitude;
    }
}
