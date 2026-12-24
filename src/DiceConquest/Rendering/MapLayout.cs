using Microsoft.Xna.Framework;
using DiceConquest.Core.Map;
using NVector2 = System.Numerics.Vector2;

namespace DiceConquest.Rendering;

/// <summary>
/// The only place that knows where the map sits on the screen: the Core works in map pixels
/// with (0,0) at the corner of the grid, and the screen has bars above and below it.
/// </summary>
public static class MapLayout
{
    /// <summary>Height of the bar with the players.</summary>
    public const int TopBar = 58;

    /// <summary>Top of the bar with the battle and the turn button.</summary>
    public const int BottomBar = 596;

    private static readonly Vector2 Origin = new(
        (GameInfo.VirtualWidth - HexGrid.Width) / 2f,
        TopBar + (BottomBar - TopBar - HexGrid.Height) / 2f);

    /// <summary>Converts map pixels to the virtual screen.</summary>
    /// <param name="point">Position on the map.</param>
    public static Vector2 ToScreen(NVector2 point) => new(Origin.X + point.X, Origin.Y + point.Y);

    /// <summary>Converts a position on the virtual screen to map pixels.</summary>
    /// <param name="point">Position on the screen.</param>
    public static NVector2 ToMap(Vector2 point) => new(point.X - Origin.X, point.Y - Origin.Y);

    /// <summary>Territory under a screen position, or <see cref="WorldMap.Sea"/> (the bars count as sea).</summary>
    /// <param name="map">The board.</param>
    /// <param name="point">Position on the screen.</param>
    public static int TerritoryAt(WorldMap map, Vector2 point) =>
        point.Y is < TopBar or >= BottomBar ? WorldMap.Sea : map.TerritoryAt(ToMap(point));
}
