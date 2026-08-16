using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace MedievalCardGame.Domain;

public enum ShieldShape
{
    Heater,
    Kite,
    Iberian,
    French,
    Swiss,
    Banner,
    Round,
    Broad,
}

public enum ShieldPattern
{
    Plain,
    Chief,
    Pale,
    Fess,
    Bend,
    Chevron,
    Quartered,
    Saltire,
}

public enum HeraldicCharge
{
    Crown,
    Tower,
    Sword,
    Axe,
    Spear,
    Helmet,
    Chalice,
    Cross,
    Sun,
    Moon,
    Star,
    Comet,
    Oak,
    Stag,
    Boar,
    Raven,
    Fish,
    Serpent,
    Wheat,
    Rose,
    FleurDeLis,
    Key,
    Anchor,
    Ship,
}

public enum HeraldicColor
{
    Gold,
    Ivory,
    Silver,
    PaleBlue,
    Crimson,
    Navy,
    Forest,
    Purple,
    Sable,
    Teal,
    Rust,
    Umber,
}

public readonly record struct DynastyShieldDesign(
    ShieldShape Shape,
    ShieldPattern Pattern,
    HeraldicColor FieldColor,
    HeraldicCharge Charge,
    HeraldicColor ChargeColor);

public static class DynastyHeraldry
{
    public const int Version = 1;
    public const int CombinationCount = 98_304;
    public const int Version1ShapeCount = 8;
    public const int Version1PatternCount = 8;
    public const int Version1ColorCount = 12;
    public const int Version1ChargeCount = 24;

    private const int LightColorCount = 4;
    private const int DarkColorCount = 8;

    public static DynastyShieldDesign Generate(string runId) => GenerateVersion1(runId);

    public static DynastyShieldDesign GenerateVersion1(string runId)
    {
        if (!Guid.TryParse(runId, out Guid parsedRunId))
        {
            throw new ArgumentException("Dynasty heraldry requires a valid run ID.", nameof(runId));
        }

        byte[] digest = SHA256.HashData(Encoding.UTF8.GetBytes(
            $"dynasty-shield:v1:{parsedRunId:D}"));
        ShieldShape shape = (ShieldShape)Select(digest, 0, Version1ShapeCount);
        ShieldPattern pattern = (ShieldPattern)Select(digest, 4, Version1PatternCount);
        HeraldicColor fieldColor = (HeraldicColor)Select(
            digest,
            8,
            Version1ColorCount);
        HeraldicCharge charge = (HeraldicCharge)Select(
            digest,
            12,
            Version1ChargeCount);
        int chargeColorIndex = fieldColor < (HeraldicColor)LightColorCount
            ? LightColorCount + Select(digest, 16, DarkColorCount)
            : Select(digest, 16, LightColorCount);

        return new DynastyShieldDesign(
            shape,
            pattern,
            fieldColor,
            charge,
            (HeraldicColor)chargeColorIndex);
    }

    public static bool HasReadableContrast(DynastyShieldDesign design)
    {
        bool fieldIsLight = design.FieldColor < (HeraldicColor)LightColorCount;
        bool chargeIsLight = design.ChargeColor < (HeraldicColor)LightColorCount;
        return fieldIsLight != chargeIsLight;
    }

    public static bool IsValidDesign(DynastyShieldDesign design) =>
        Enum.IsDefined(design.Shape)
        && Enum.IsDefined(design.Pattern)
        && Enum.IsDefined(design.FieldColor)
        && Enum.IsDefined(design.Charge)
        && Enum.IsDefined(design.ChargeColor)
        && HasReadableContrast(design);

    private static int Select(byte[] digest, int offset, int count)
    {
        uint value = BinaryPrimitives.ReadUInt32LittleEndian(digest.AsSpan(offset, 4));
        return (int)(value % count);
    }
}
