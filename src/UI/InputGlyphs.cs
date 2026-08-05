namespace MedievalCardGame.UI;

public static class InputGlyphs
{
    private const string Root = "res://assets/icons/input";

    public static string LeftStick(int size = 28) => Icon("left-stick", size);
    public static string Directions(int size = 28) => Icon("directions", size);
    public static string NumberKeys(int size = 28) => Icon("number-keys", size);
    public static string PointerDrag(int size = 28) => Icon("pointer-drag", size);
    public static string TouchDrag(int size = 28) => Icon("touch-drag", size);
    public static string FaceSouth(int size = 28) => Icon("face-south", size);
    public static string FaceEast(int size = 28) => Icon("face-east", size);
    public static string Enter(int size = 28) => Icon("enter", size);

    public static string Center(string content) => $"[center]{content}[/center]";

    private static string Icon(string name, int size)
    {
        return $"[img={size}x{size}]{Root}/{name}.svg[/img]";
    }
}
