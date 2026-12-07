using UnityEngine;

public enum WizardKind { Standard, Ice, Lightning, Fire, Void }
public enum GoblinKind { Raider, Runner, Brute, Boss }

public static class GamePalette
{
    public static readonly Color Meadow = Hex("355D45");
    public static readonly Color MeadowLight = Hex("527B53");
    public static readonly Color Stone = Hex("88795F");
    public static readonly Color StoneLight = Hex("B49B70");
    public static readonly Color Ink = Hex("22243E");
    public static readonly Color Cream = Hex("F4E7C8");
    public static readonly Color Gold = Hex("F3BD55");
    public static readonly Color Violet = Hex("8058C7");
    public static readonly Color Blue = Hex("55A9E6");
    public static readonly Color Ice = Hex("8DEBEE");
    public static readonly Color Lightning = Hex("F2D64E");
    public static readonly Color Fire = Hex("F36B3F");
    public static readonly Color Void = Hex("A878EA");
    public static readonly Color Goblin = Hex("83B84B");
    public static readonly Color GoblinDark = Hex("46643D");

    private static Color Hex(string value)
    {
        ColorUtility.TryParseHtmlString("#" + value, out Color color);
        return color;
    }
}
