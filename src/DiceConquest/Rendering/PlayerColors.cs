using Microsoft.Xna.Framework;

namespace DiceConquest.Rendering;

/// <summary>
/// Colors of the players. They do not change with the theme: "I am blue" must stay true. The
/// four differ in brightness as well as hue, which helps color-blind players.
/// </summary>
public static class PlayerColors
{
    private static readonly Color[] Colors =
    {
        new(62, 128, 214),
        new(196, 62, 62),
        new(232, 178, 64),
        new(122, 78, 158),
    };

    /// <summary>Main color of a player.</summary>
    /// <param name="player">Player number.</param>
    public static Color Of(int player) => Colors[player % Colors.Length];

    /// <summary>Darker version, for borders and terrain drawings.</summary>
    /// <param name="player">Player number.</param>
    public static Color Dark(int player) => Color.Lerp(Of(player), Color.Black, 0.38f);

    /// <summary>Lighter version, for details that must stand out.</summary>
    /// <param name="player">Player number.</param>
    public static Color Light(int player) => Color.Lerp(Of(player), Color.White, 0.45f);
}
