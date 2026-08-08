namespace MedievalCardGame.Domain;

public static class FactionBands
{
    public const int WeakPowerMinimum = 20;
    public const int EstablishedPowerMinimum = 40;
    public const int StrongPowerMinimum = 60;
    public const int DominantPowerMinimum = 80;

    public const int OpposedLoyaltyMinimum = -60;
    public const int UncertainLoyaltyMinimum = -20;
    public const int SupportiveLoyaltyMinimum = 20;
    public const int DevotedLoyaltyMinimum = 60;

    public static FactionPowerBand GetPowerBand(int power)
    {
        return power switch
        {
            < WeakPowerMinimum => FactionPowerBand.Frail,
            < EstablishedPowerMinimum => FactionPowerBand.Weak,
            < StrongPowerMinimum => FactionPowerBand.Established,
            < DominantPowerMinimum => FactionPowerBand.Strong,
            _ => FactionPowerBand.Dominant,
        };
    }

    public static FactionLoyaltyBand GetLoyaltyBand(int loyalty)
    {
        return loyalty switch
        {
            < OpposedLoyaltyMinimum => FactionLoyaltyBand.Hostile,
            < UncertainLoyaltyMinimum => FactionLoyaltyBand.Opposed,
            < SupportiveLoyaltyMinimum => FactionLoyaltyBand.Uncertain,
            < DevotedLoyaltyMinimum => FactionLoyaltyBand.Supportive,
            _ => FactionLoyaltyBand.Devoted,
        };
    }
}
