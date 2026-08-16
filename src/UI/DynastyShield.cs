using Godot;
using MedievalCardGame.Domain;

namespace MedievalCardGame.UI;

public partial class DynastyShield : Control
{
    private const float ChargeInset = 0.7f;
    private static readonly Color OutlineColor = new("211713");
    private static readonly Color InnerOutlineColor = new("e4bc67");
    private static readonly IReadOnlyDictionary<HeraldicColor, Color> Palette =
        new Dictionary<HeraldicColor, Color>
        {
            [HeraldicColor.Gold] = new("e6b84e"),
            [HeraldicColor.Ivory] = new("efe1bd"),
            [HeraldicColor.Silver] = new("bfc8cc"),
            [HeraldicColor.PaleBlue] = new("9dc7d6"),
            [HeraldicColor.Crimson] = new("6f1f2a"),
            [HeraldicColor.Navy] = new("1d3155"),
            [HeraldicColor.Forest] = new("23482f"),
            [HeraldicColor.Purple] = new("452b5b"),
            [HeraldicColor.Sable] = new("171615"),
            [HeraldicColor.Teal] = new("17504d"),
            [HeraldicColor.Rust] = new("6f321f"),
            [HeraldicColor.Umber] = new("49301f"),
        };

    private DynastyShieldDesign _design;
    private Vector2 _origin;
    private float _scale;
    private bool _drawingCharge;

    public DynastyShieldDesign Design => _design;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Pass;
        UpdateTooltip();
    }

    public override void _Draw()
    {
        float side = Mathf.Min(Size.X, Size.Y);
        _scale = side / 110.0f;
        _origin = new Vector2((Size.X - side) / 2.0f + 5.0f * _scale, 5.0f * _scale);

        Vector2[] shield = GetShieldPolygon(_design.Shape);
        Color fieldColor = Palette[_design.FieldColor];
        Color patternColor = GetPatternColor(fieldColor);
        DrawColoredPolygon(ToCanvas(shield), fieldColor);
        foreach (Vector2[] patternPart in GetPatternParts(_design.Pattern))
        {
            Vector2[] clipped = ClipPolygon(patternPart, shield);
            if (clipped.Length >= 3)
            {
                DrawColoredPolygon(ToCanvas(clipped), patternColor);
            }
        }

        DrawCharge(_design.Charge, Palette[_design.ChargeColor]);
        Vector2[] outline = ClosePolygon(ToCanvas(shield));
        DrawPolyline(outline, OutlineColor, 6.0f * _scale, antialiased: true);
        DrawPolyline(outline, InnerOutlineColor, 1.5f * _scale, antialiased: true);
    }

    public void Configure(string runId)
    {
        SetDesign(DynastyHeraldry.Generate(runId));
    }

    public void SetDesign(DynastyShieldDesign design)
    {
        if (!DynastyHeraldry.IsValidDesign(design))
        {
            throw new ArgumentException("Dynasty shield colors require a readable contrast pair.", nameof(design));
        }

        _design = design;
        UpdateTooltip();
        QueueRedraw();
    }

    public static double CalculateMinimumContrast(DynastyShieldDesign design)
    {
        Color field = Palette[design.FieldColor];
        Color charge = Palette[design.ChargeColor];
        return Math.Min(ContrastRatio(field, charge), ContrastRatio(GetPatternColor(field), charge));
    }

    private void UpdateTooltip()
    {
        TooltipText = $"Dynasty shield: {_design.FieldColor} {_design.Shape}, {_design.ChargeColor} {_design.Charge}";
    }

    private void DrawCharge(HeraldicCharge charge, Color color)
    {
        _drawingCharge = true;
        switch (charge)
        {
            case HeraldicCharge.Crown: DrawCrown(color); break;
            case HeraldicCharge.Tower: DrawTower(color); break;
            case HeraldicCharge.Sword: DrawSword(color); break;
            case HeraldicCharge.Axe: DrawAxe(color); break;
            case HeraldicCharge.Spear: DrawSpear(color); break;
            case HeraldicCharge.Helmet: DrawHelmet(color); break;
            case HeraldicCharge.Chalice: DrawChalice(color); break;
            case HeraldicCharge.Cross: DrawCross(color); break;
            case HeraldicCharge.Sun: DrawSun(color); break;
            case HeraldicCharge.Moon: DrawMoon(color); break;
            case HeraldicCharge.Star: DrawStar(color); break;
            case HeraldicCharge.Comet: DrawComet(color); break;
            case HeraldicCharge.Oak: DrawOak(color); break;
            case HeraldicCharge.Stag: DrawStag(color); break;
            case HeraldicCharge.Boar: DrawBoar(color); break;
            case HeraldicCharge.Raven: DrawRaven(color); break;
            case HeraldicCharge.Fish: DrawFish(color); break;
            case HeraldicCharge.Serpent: DrawSerpent(color); break;
            case HeraldicCharge.Wheat: DrawWheat(color); break;
            case HeraldicCharge.Rose: DrawRose(color); break;
            case HeraldicCharge.FleurDeLis: DrawFleurDeLis(color); break;
            case HeraldicCharge.Key: DrawKey(color); break;
            case HeraldicCharge.Anchor: DrawAnchor(color); break;
            case HeraldicCharge.Ship: DrawShip(color); break;
        }
        _drawingCharge = false;
    }

    private void DrawCrown(Color color)
    {
        FillOutlined([V(30, 62), V(27, 38), V(40, 49), V(50, 29), V(60, 49), V(73, 38), V(70, 62)], color);
        Stroke([V(31, 67), V(69, 67)], color, 6);
    }

    private void DrawTower(Color color)
    {
        FillOutlined([V(33, 68), V(33, 38), V(29, 38), V(29, 29), V(40, 29), V(40, 36), V(46, 36), V(46, 29), V(57, 29), V(57, 36), V(63, 36), V(63, 29), V(74, 29), V(74, 38), V(70, 38), V(70, 68)], color);
        FillOutlined([V(46, 68), V(46, 54), V(57, 54), V(57, 68)], OutlineColor, outline: false);
    }

    private void DrawSword(Color color)
    {
        FillOutlined([V(48, 24), V(55, 24), V(55, 59), V(51.5f, 68), V(48, 59)], color);
        Stroke([V(38, 55), V(65, 55)], color, 6);
        Circle(V(51.5f, 72), 4, color);
    }

    private void DrawAxe(Color color)
    {
        Stroke([V(42, 72), V(57, 30)], color, 7);
        FillOutlined([V(53, 30), V(68, 34), V(72, 47), V(57, 43), V(48, 36)], color);
    }

    private void DrawSpear(Color color)
    {
        Stroke([V(50, 72), V(50, 35)], color, 6);
        FillOutlined([V(50, 22), V(60, 38), V(50, 34), V(40, 38)], color);
        Stroke([V(38, 60), V(62, 60)], color, 4);
    }

    private void DrawHelmet(Color color)
    {
        FillOutlined([V(31, 57), V(35, 37), V(50, 27), V(66, 37), V(70, 57), V(60, 57), V(57, 70), V(43, 70), V(40, 57)], color);
        Stroke([V(39, 48), V(65, 48)], OutlineColor, 5);
        Stroke([V(50, 30), V(50, 47)], OutlineColor, 4);
    }

    private void DrawChalice(Color color)
    {
        FillOutlined([V(34, 31), V(67, 31), V(63, 49), V(55, 57), V(55, 67), V(64, 70), V(64, 75), V(37, 75), V(37, 70), V(46, 67), V(46, 57), V(38, 49)], color);
    }

    private void DrawCross(Color color)
    {
        FillOutlined([V(44, 26), V(57, 26), V(57, 43), V(72, 43), V(72, 55), V(57, 55), V(57, 73), V(44, 73), V(44, 55), V(29, 55), V(29, 43), V(44, 43)], color);
    }

    private void DrawSun(Color color)
    {
        for (int index = 0; index < 12; index++)
        {
            float angle = Mathf.Tau * index / 12.0f;
            Stroke([V(50, 50) + Polar(19, angle), V(50, 50) + Polar(28, angle)], color, 5);
        }
        Circle(V(50, 50), 15, color);
    }

    private void DrawMoon(Color color)
    {
        Circle(V(50, 49), 22, color);
        Circle(V(59, 43), 19, OutlineColor);
    }

    private void DrawStar(Color color)
    {
        FillOutlined(StarPoints(V(50, 50), 25, 11, 5), color);
    }

    private void DrawComet(Color color)
    {
        Stroke([V(25, 70), V(46, 53)], color, 7);
        Stroke([V(24, 57), V(44, 49)], color, 5);
        Circle(V(58, 42), 14, color);
    }

    private void DrawOak(Color color)
    {
        Stroke([V(50, 73), V(50, 49)], color, 7);
        Circle(V(39, 47), 12, color);
        Circle(V(51, 36), 14, color);
        Circle(V(64, 47), 12, color);
        Circle(V(50, 51), 14, color);
    }

    private void DrawStag(Color color)
    {
        FillOutlined([V(43, 70), V(40, 49), V(46, 39), V(54, 39), V(61, 49), V(58, 70), V(50, 76)], color);
        Stroke([V(45, 42), V(35, 30), V(31, 21)], color, 5);
        Stroke([V(38, 34), V(28, 33)], color, 4);
        Stroke([V(55, 42), V(65, 30), V(69, 21)], color, 5);
        Stroke([V(62, 34), V(72, 33)], color, 4);
    }

    private void DrawBoar(Color color)
    {
        FillOutlined([V(29, 54), V(34, 36), V(48, 28), V(65, 34), V(73, 48), V(67, 63), V(54, 70), V(38, 66)], color);
        FillOutlined([V(34, 38), V(28, 24), V(44, 31)], color);
        Circle(V(58, 43), 3, OutlineColor);
        Stroke([V(64, 59), V(74, 64)], Palette[HeraldicColor.Ivory], 4);
    }

    private void DrawRaven(Color color)
    {
        FillOutlined([V(25, 56), V(40, 43), V(44, 29), V(55, 42), V(72, 38), V(64, 54), V(72, 67), V(53, 62), V(42, 72), V(39, 59)], color);
        Circle(V(51, 41), 2.5f, OutlineColor);
    }

    private void DrawFish(Color color)
    {
        FillOutlined([V(30, 50), V(40, 35), V(59, 36), V(73, 50), V(59, 64), V(40, 65)], color);
        FillOutlined([V(30, 50), V(23, 39), V(23, 61)], color);
        Circle(V(60, 47), 2.5f, OutlineColor);
    }

    private void DrawSerpent(Color color)
    {
        Stroke([V(32, 68), V(45, 60), V(58, 64), V(67, 54), V(61, 43), V(47, 41), V(38, 31), V(48, 24)], color, 9);
        FillOutlined([V(45, 20), V(63, 25), V(50, 35)], color);
    }

    private void DrawWheat(Color color)
    {
        Stroke([V(50, 74), V(50, 30)], color, 5);
        for (int index = 0; index < 5; index++)
        {
            float y = 35 + index * 7;
            FillOutlined([V(49, y + 5), V(35, y - 2), V(42, y + 10)], color);
            FillOutlined([V(51, y + 5), V(65, y - 2), V(58, y + 10)], color);
        }
    }

    private void DrawRose(Color color)
    {
        for (int index = 0; index < 6; index++)
        {
            float angle = Mathf.Tau * index / 6.0f;
            Circle(V(50, 50) + Polar(14, angle), 10, color);
        }
        Circle(V(50, 50), 9, color);
        Circle(V(50, 50), 4, OutlineColor);
    }

    private void DrawFleurDeLis(Color color)
    {
        FillOutlined([V(50, 22), V(59, 38), V(55, 50), V(65, 42), V(72, 47), V(62, 62), V(56, 59), V(58, 72), V(42, 72), V(44, 59), V(38, 62), V(28, 47), V(35, 42), V(45, 50), V(41, 38)], color);
    }

    private void DrawKey(Color color)
    {
        Circle(V(40, 38), 13, color);
        Circle(V(40, 38), 5, OutlineColor);
        Stroke([V(49, 47), V(69, 67)], color, 8);
        Stroke([V(60, 59), V(68, 51)], color, 6);
        Stroke([V(66, 65), V(74, 57)], color, 6);
    }

    private void DrawAnchor(Color color)
    {
        Circle(V(50, 29), 7, color);
        Circle(V(50, 29), 3, OutlineColor);
        Stroke([V(50, 36), V(50, 68)], color, 7);
        Stroke([V(37, 43), V(63, 43)], color, 6);
        Stroke([V(27, 58), V(36, 70), V(50, 74), V(64, 70), V(73, 58)], color, 7);
    }

    private void DrawShip(Color color)
    {
        FillOutlined([V(25, 59), V(74, 59), V(65, 72), V(37, 72)], color);
        Stroke([V(50, 59), V(50, 25)], color, 5);
        FillOutlined([V(53, 29), V(70, 44), V(53, 51)], color);
        Stroke([V(29, 78), V(42, 75), V(55, 78), V(69, 75)], color, 4);
    }

    private void FillOutlined(Vector2[] points, Color color, bool outline = true)
    {
        Vector2[] canvas = ToCanvas(points);
        if (outline)
        {
            DrawColoredPolygon(canvas, OutlineColor);
            Vector2 center = canvas.Aggregate(Vector2.Zero, (sum, point) => sum + point) / canvas.Length;
            Vector2[] inset = canvas.Select(point => center + ((point - center) * 0.84f)).ToArray();
            DrawColoredPolygon(inset, color);
        }
        else
        {
            DrawColoredPolygon(canvas, color);
        }
    }

    private void Stroke(Vector2[] points, Color color, float width)
    {
        Vector2[] canvas = ToCanvas(points);
        float inset = _drawingCharge ? ChargeInset : 1.0f;
        DrawPolyline(canvas, OutlineColor, (width + 4.0f) * _scale * inset, antialiased: true);
        DrawPolyline(canvas, color, width * _scale * inset, antialiased: true);
    }

    private void Circle(Vector2 center, float radius, Color color)
    {
        float inset = _drawingCharge ? ChargeInset : 1.0f;
        DrawCircle(ToCanvas(center), (radius + 2.0f) * _scale * inset, OutlineColor);
        DrawCircle(ToCanvas(center), radius * _scale * inset, color);
    }

    private Vector2 V(float x, float y) => new(x, y);

    private static Vector2 Polar(float radius, float angle) =>
        new(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);

    private Vector2 ToCanvas(Vector2 point)
    {
        Vector2 adjusted = _drawingCharge
            ? new Vector2(50.0f, 50.0f) + ((point - new Vector2(50.0f, 50.0f)) * ChargeInset)
            : point;
        return _origin + adjusted * _scale;
    }

    private Vector2[] ToCanvas(IEnumerable<Vector2> points) => points.Select(ToCanvas).ToArray();

    private static Vector2[] ClosePolygon(Vector2[] points) =>
        points.Append(points[0]).ToArray();

    private static Color GetPatternColor(Color fieldColor)
    {
        float luminance = (fieldColor.R * 0.299f) + (fieldColor.G * 0.587f) + (fieldColor.B * 0.114f);
        Color target = luminance > 0.55f ? Godot.Colors.Black : Godot.Colors.White;
        return fieldColor.Lerp(target, 0.18f);
    }

    private static double ContrastRatio(Color left, Color right)
    {
        double leftLuminance = RelativeLuminance(left);
        double rightLuminance = RelativeLuminance(right);
        return (Math.Max(leftLuminance, rightLuminance) + 0.05)
            / (Math.Min(leftLuminance, rightLuminance) + 0.05);
    }

    private static double RelativeLuminance(Color color) =>
        (0.2126 * LinearChannel(color.R))
        + (0.7152 * LinearChannel(color.G))
        + (0.0722 * LinearChannel(color.B));

    private static double LinearChannel(float channel) => channel <= 0.04045f
        ? channel / 12.92
        : Math.Pow((channel + 0.055) / 1.055, 2.4);

    private static Vector2[] StarPoints(Vector2 center, float outer, float inner, int points)
    {
        Vector2[] result = new Vector2[points * 2];
        for (int index = 0; index < result.Length; index++)
        {
            float radius = index % 2 == 0 ? outer : inner;
            float angle = -Mathf.Pi / 2.0f + Mathf.Pi * index / points;
            result[index] = center + Polar(radius, angle);
        }

        return result;
    }

    private static Vector2[] GetShieldPolygon(ShieldShape shape) => shape switch
    {
        ShieldShape.Heater => [new(12, 10), new(88, 10), new(84, 61), new(68, 82), new(50, 96), new(32, 82), new(16, 61)],
        ShieldShape.Kite => [new(17, 9), new(83, 9), new(81, 48), new(69, 73), new(50, 99), new(31, 73), new(19, 48)],
        ShieldShape.Iberian => [new(11, 11), new(89, 11), new(89, 60), new(76, 82), new(50, 94), new(24, 82), new(11, 60)],
        ShieldShape.French => [new(10, 12), new(90, 12), new(86, 68), new(70, 86), new(50, 96), new(30, 86), new(14, 68)],
        ShieldShape.Swiss => [new(14, 8), new(86, 8), new(88, 42), new(79, 73), new(50, 97), new(21, 73), new(12, 42)],
        ShieldShape.Banner => [new(12, 10), new(88, 10), new(88, 74), new(69, 74), new(50, 94), new(31, 74), new(12, 74)],
        ShieldShape.Round => [new(22, 8), new(78, 8), new(92, 27), new(89, 63), new(72, 87), new(50, 97), new(28, 87), new(11, 63), new(8, 27)],
        _ => [new(8, 14), new(92, 14), new(88, 58), new(78, 79), new(50, 94), new(22, 79), new(12, 58)],
    };

    private static IEnumerable<Vector2[]> GetPatternParts(ShieldPattern pattern) => pattern switch
    {
        ShieldPattern.Plain => Array.Empty<Vector2[]>(),
        ShieldPattern.Chief => [Rect(0, 10, 100, 33)],
        ShieldPattern.Pale => [Rect(38, 0, 62, 100)],
        ShieldPattern.Fess => [Rect(0, 39, 100, 62)],
        ShieldPattern.Bend => [[new(-10, 5), new(5, -10), new(110, 77), new(95, 94)]],
        ShieldPattern.Chevron =>
        [
            [new(5, 69), new(43, 34), new(51, 43), new(14, 78)],
            [new(49, 43), new(57, 34), new(95, 69), new(86, 78)],
        ],
        ShieldPattern.Quartered => [Rect(0, 0, 50, 50), Rect(50, 50, 100, 100)],
        ShieldPattern.Saltire =>
        [
            [new(-10, 5), new(5, -10), new(110, 77), new(95, 94)],
            [new(95, -10), new(110, 5), new(5, 94), new(-10, 77)],
        ],
        _ => Array.Empty<Vector2[]>(),
    };

    private static Vector2[] Rect(float left, float top, float right, float bottom) =>
        [new(left, top), new(right, top), new(right, bottom), new(left, bottom)];

    private static Vector2[] ClipPolygon(Vector2[] subject, Vector2[] clip)
    {
        List<Vector2> output = subject.ToList();
        float orientation = SignedArea(clip) >= 0.0f ? 1.0f : -1.0f;
        for (int edgeIndex = 0; edgeIndex < clip.Length && output.Count > 0; edgeIndex++)
        {
            Vector2 edgeStart = clip[edgeIndex];
            Vector2 edgeEnd = clip[(edgeIndex + 1) % clip.Length];
            List<Vector2> input = output;
            output = new List<Vector2>();
            Vector2 previous = input[^1];
            bool previousInside = IsInside(previous, edgeStart, edgeEnd, orientation);
            foreach (Vector2 current in input)
            {
                bool currentInside = IsInside(current, edgeStart, edgeEnd, orientation);
                if (currentInside != previousInside)
                {
                    output.Add(LineIntersection(previous, current, edgeStart, edgeEnd));
                }

                if (currentInside)
                {
                    output.Add(current);
                }

                previous = current;
                previousInside = currentInside;
            }
        }

        return output.ToArray();
    }

    private static bool IsInside(Vector2 point, Vector2 edgeStart, Vector2 edgeEnd, float orientation) =>
        orientation * Cross(edgeEnd - edgeStart, point - edgeStart) >= -0.001f;

    private static Vector2 LineIntersection(
        Vector2 lineStart,
        Vector2 lineEnd,
        Vector2 edgeStart,
        Vector2 edgeEnd)
    {
        Vector2 line = lineEnd - lineStart;
        Vector2 edge = edgeEnd - edgeStart;
        float denominator = Cross(line, edge);
        if (Mathf.IsZeroApprox(denominator))
        {
            return lineEnd;
        }

        float amount = Cross(edgeStart - lineStart, edge) / denominator;
        return lineStart + line * amount;
    }

    private static float SignedArea(Vector2[] polygon)
    {
        float area = 0.0f;
        for (int index = 0; index < polygon.Length; index++)
        {
            Vector2 current = polygon[index];
            Vector2 next = polygon[(index + 1) % polygon.Length];
            area += (current.X * next.Y) - (next.X * current.Y);
        }

        return area / 2.0f;
    }

    private static float Cross(Vector2 left, Vector2 right) =>
        (left.X * right.Y) - (left.Y * right.X);
}
