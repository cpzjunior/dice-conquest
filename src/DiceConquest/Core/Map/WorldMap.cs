using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace DiceConquest.Core.Map;

/// <summary>A region of the map. It never changes during a match: owners and dice live in the match.</summary>
/// <param name="Id">Index in <see cref="WorldMap.Territories"/>.</param>
/// <param name="Terrain">Ground, which decides the natural defense.</param>
/// <param name="WallLevel">0 for open land, 1 to 3 for a fortified city.</param>
/// <param name="Cells">Hexagons it covers.</param>
/// <param name="Anchor">Where its dice are drawn: the cell farthest from the borders.</param>
/// <param name="Neighbors">Ids of the territories that share a border with it.</param>
public sealed record Territory(
    int Id,
    Terrain Terrain,
    int WallLevel,
    IReadOnlyList<HexCell> Cells,
    Vector2 Anchor,
    IReadOnlyList<int> Neighbors)
{
    /// <summary>True for a fortified city.</summary>
    public bool IsCity => WallLevel > 0;
}

/// <summary>The board: territories and which one covers each cell.</summary>
public sealed class WorldMap
{
    /// <summary>Marks a cell of sea.</summary>
    public const int Sea = -1;

    private readonly int[] _cells;

    /// <summary>Creates a map.</summary>
    /// <param name="territories">Territories, ordered by id.</param>
    public WorldMap(IReadOnlyList<Territory> territories)
    {
        Territories = territories;
        _cells = Enumerable.Repeat(Sea, HexGrid.Columns * HexGrid.Rows).ToArray();
        foreach (var territory in territories)
        {
            foreach (var cell in territory.Cells)
            {
                _cells[cell.Row * HexGrid.Columns + cell.Column] = territory.Id;
            }
        }
    }

    /// <summary>Every territory; the index is the id.</summary>
    public IReadOnlyList<Territory> Territories { get; }

    /// <summary>Id of the territory on a cell, or <see cref="Sea"/>.</summary>
    /// <param name="cell">The cell; outside the grid is sea.</param>
    public int TerritoryAt(HexCell cell) =>
        HexGrid.Contains(cell) ? _cells[cell.Row * HexGrid.Columns + cell.Column] : Sea;

    /// <summary>Id of the territory under a point, or <see cref="Sea"/>.</summary>
    /// <param name="point">Position in map pixels.</param>
    public int TerritoryAt(Vector2 point) => HexGrid.CellAt(point) is { } cell ? TerritoryAt(cell) : Sea;

    /// <summary>True if two territories share a border.</summary>
    /// <param name="a">One territory.</param>
    /// <param name="b">The other.</param>
    public bool AreAdjacent(int a, int b) => Territories[a].Neighbors.Contains(b);

    /// <summary>True if every territory can be reached from every other: without it nobody could win.</summary>
    public bool IsConnected()
    {
        if (Territories.Count == 0)
        {
            return false;
        }

        var seen = new HashSet<int> { 0 };
        var queue = new Queue<int>(seen);
        while (queue.TryDequeue(out var id))
        {
            foreach (var next in Territories[id].Neighbors.Where(seen.Add))
            {
                queue.Enqueue(next);
            }
        }

        return seen.Count == Territories.Count;
    }
}
