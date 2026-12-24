using System;
using System.Collections.Generic;
using System.Numerics;

namespace DiceConquest.Core.Map;

/// <summary>A cell of the hexagonal grid, by column and row.</summary>
/// <param name="Column">Column, from the left.</param>
/// <param name="Row">Row, from the top. Odd rows are shifted half a cell to the right.</param>
public readonly record struct HexCell(int Column, int Row);

/// <summary>
/// Geometry of a grid of pointy-top hexagons. Six equal neighbors (instead of the four sides
/// and four corners of a square) make territories look natural and adjacency unambiguous.
/// </summary>
public static class HexGrid
{
    /// <summary>Columns of every map.</summary>
    public const int Columns = 36;

    /// <summary>Rows of every map.</summary>
    public const int Rows = 18;

    /// <summary>Distance from the center of a hexagon to a corner, in map pixels.</summary>
    public const float Radius = 19f;

    /// <summary>Distance between the centers of two cells of the same row.</summary>
    public static readonly float CellWidth = MathF.Sqrt(3f) * Radius;

    /// <summary>Distance between two rows: hexagons interlock, so it is less than their height.</summary>
    public const float RowHeight = Radius * 1.5f;

    /// <summary>Width of the whole grid, in map pixels.</summary>
    public static readonly float Width = CellWidth * (Columns + 0.5f);

    /// <summary>Height of the whole grid, in map pixels.</summary>
    public const float Height = RowHeight * (Rows - 1) + Radius * 2f;

    // Neighbor k shares the side between corners k and k+1 (see Corner), which is what lets the
    // renderer draw a border exactly where two territories meet.
    private static readonly (int Column, int Row)[] EvenRow = { (1, 0), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1) };
    private static readonly (int Column, int Row)[] OddRow = { (1, 0), (1, 1), (0, 1), (-1, 0), (0, -1), (1, -1) };

    /// <summary>True if the cell is on the grid.</summary>
    /// <param name="cell">Cell to check.</param>
    public static bool Contains(HexCell cell) => cell.Column is >= 0 and < Columns && cell.Row is >= 0 and < Rows;

    /// <summary>Neighbor across one of the six sides; it can be off the grid.</summary>
    /// <param name="cell">Starting cell.</param>
    /// <param name="side">Side from 0 to 5, clockwise from the right.</param>
    public static HexCell Neighbor(HexCell cell, int side)
    {
        var offset = (cell.Row & 1) == 0 ? EvenRow[side] : OddRow[side];
        return new HexCell(cell.Column + offset.Column, cell.Row + offset.Row);
    }

    /// <summary>The neighbors of a cell that are on the grid.</summary>
    /// <param name="cell">Starting cell.</param>
    public static IEnumerable<HexCell> Neighbors(HexCell cell)
    {
        for (var side = 0; side < 6; side++)
        {
            var next = Neighbor(cell, side);
            if (Contains(next))
            {
                yield return next;
            }
        }
    }

    /// <summary>Center of a cell, in map pixels.</summary>
    /// <param name="cell">The cell.</param>
    public static Vector2 Center(HexCell cell) => new(
        CellWidth * (cell.Column + 0.5f + ((cell.Row & 1) == 0 ? 0f : 0.5f)),
        Radius + cell.Row * RowHeight);

    /// <summary>Corner of a cell; side k goes from corner k to corner k+1.</summary>
    /// <param name="cell">The cell.</param>
    /// <param name="index">Corner number; values outside 0 to 5 wrap around.</param>
    public static Vector2 Corner(HexCell cell, int index)
    {
        var angle = MathF.PI / 3f * index - MathF.PI / 6f;
        return Center(cell) + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * Radius;
    }

    /// <summary>The cell under a point, or null outside the grid.</summary>
    /// <param name="point">Position in map pixels.</param>
    /// <remarks>
    /// Every point belongs to the hexagon with the nearest center, so it is enough to compare
    /// the few cells around a rough guess.
    /// </remarks>
    public static HexCell? CellAt(Vector2 point)
    {
        var row = (int)MathF.Round((point.Y - Radius) / RowHeight);
        var column = (int)MathF.Round(point.X / CellWidth - 0.5f);
        HexCell? best = null;
        var bestDistance = Radius * Radius;
        for (var y = row - 1; y <= row + 1; y++)
        {
            for (var x = column - 1; x <= column + 1; x++)
            {
                var cell = new HexCell(x, y);
                var distance = Vector2.DistanceSquared(point, Center(cell));
                if (Contains(cell) && distance <= bestDistance)
                {
                    best = cell;
                    bestDistance = distance;
                }
            }
        }

        return best;
    }
}
