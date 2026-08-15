namespace MedievalCardGame.Domain;

public static class ResourceBands
{
    public const int ScarceMinimum = 20;
    public const int SteadyMinimum = 40;
    public const int AbundantMinimum = 60;
    public const int OverflowingMinimum = 80;

    public static ResourceBand GetBand(int value)
    {
        return value switch
        {
            < ScarceMinimum => ResourceBand.Depleted,
            < SteadyMinimum => ResourceBand.Scarce,
            < AbundantMinimum => ResourceBand.Steady,
            < OverflowingMinimum => ResourceBand.Abundant,
            _ => ResourceBand.Overflowing,
        };
    }

    public static int GetMinimum(ResourceBand band)
    {
        return band switch
        {
            ResourceBand.Depleted => 0,
            ResourceBand.Scarce => ScarceMinimum,
            ResourceBand.Steady => SteadyMinimum,
            ResourceBand.Abundant => AbundantMinimum,
            ResourceBand.Overflowing => OverflowingMinimum,
            _ => throw new ArgumentOutOfRangeException(nameof(band), band, "Unsupported resource band."),
        };
    }
}
