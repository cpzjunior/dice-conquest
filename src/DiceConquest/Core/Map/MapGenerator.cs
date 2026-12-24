using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace DiceConquest.Core.Map;

/// <summary>What a generated map should look like.</summary>
/// <param name="Seed">Same recipe and seed, same map.</param>
/// <param name="Territories">How many territories.</param>
/// <param name="Forests">Territories covered by forest.</param>
/// <param name="Hills">Territories with hills.</param>
/// <param name="Mountains">Territories with mountains.</param>
/// <param name="Cities">Fortified cities, always on plains so walls and terrain never add up.</param>
/// <param name="MaxWallLevel">Strongest wall; the cities cycle from this level down to 1.</param>
public sealed record MapRecipe(
    int Seed,
    int Territories,
    int Forests = 0,
    int Hills = 0,
    int Mountains = 0,
    int Cities = 0,
    int MaxWallLevel = 1);

/// <summary>
/// Grows a continent territory by territory: each new one starts on a free cell next to the
/// land that already exists. That is why the map is always connected, with no repair step.
/// </summary>
public static class MapGenerator
{
    private const int LandCells = 470;
    private const int MinCells = 12;
    private const int MaxCells = 30;

    /// <summary>Builds the map of a recipe.</summary>
    /// <param name="recipe">What to build.</param>
    public static WorldMap Generate(MapRecipe recipe)
    {
        if (recipe.Territories < 2 || recipe.Forests + recipe.Hills + recipe.Mountains + recipe.Cities > recipe.Territories || recipe.Cities >= recipe.Territories)
        {
            throw new ArgumentException("The recipe asks for more special territories than there are.", nameof(recipe));
        }

        // Growth can paint itself into a corner; trying again with the next number keeps the
        // result a pure function of the recipe.
        for (var attempt = 0; attempt < 500; attempt++)
        {
            var random = new Random(unchecked(recipe.Seed * 7919 + attempt));
            if (TryGrow(recipe.Territories, random) is { } regions && Build(recipe, regions, random) is { } map)
            {
                return map;
            }
        }

        throw new InvalidOperationException($"No map found for {recipe}.");
    }

    private static List<List<HexCell>>? TryGrow(int count, Random random)
    {
        var size = Math.Clamp(LandCells / count, MinCells, MaxCells);
        var land = new HashSet<HexCell>();
        var regions = new List<List<HexCell>>();
        var middle = new HexCell(HexGrid.Columns / 2, HexGrid.Rows / 2);

        for (var i = 0; i < count; i++)
        {
            var region = i == 0 ? GrowRegion(middle, size, land, random) : GrowNextToLand(size, land, random);
            if (region is null)
            {
                return null;
            }

            regions.Add(region);
            land.UnionWith(region);
        }

        return regions;
    }

    private static List<HexCell>? GrowNextToLand(int size, HashSet<HexCell> land, Random random)
    {
        var middle = new Vector2(HexGrid.Width, HexGrid.Height) / 2f;

        // Coast cells sorted by a noisy distance to the middle: round continents, not worms.
        // The vertical distance weighs more because the screen is wide.
        var coast = land.SelectMany(HexGrid.Neighbors)
            .Where(cell => !land.Contains(cell))
            .Distinct()
            .OrderBy(cell => cell.Row).ThenBy(cell => cell.Column)
            .Select(cell => (Cell: cell, Score: ((HexGrid.Center(cell) - middle) * new Vector2(1f, 2f)).Length() + random.NextSingle() * 260f))
            .OrderBy(item => item.Score);
        foreach (var (cell, _) in coast)
        {
            if (GrowRegion(cell, size, land, random) is { } region)
            {
                return region;
            }
        }

        return null;
    }

    private static List<HexCell>? GrowRegion(HexCell start, int size, HashSet<HexCell> land, Random random)
    {
        var region = new List<HexCell> { start };
        var taken = new HashSet<HexCell> { start };
        while (region.Count < size)
        {
            HexCell? best = null;
            var bestScore = float.MinValue;
            foreach (var cell in region.SelectMany(HexGrid.Neighbors))
            {
                if (taken.Contains(cell) || land.Contains(cell))
                {
                    continue;
                }

                // Cells that touch the region on many sides are preferred: compact shapes have
                // room for the dice and are easier to click.
                var touching = HexGrid.Neighbors(cell).Count(taken.Contains);
                var score = touching + random.NextSingle() * 2.2f - Vector2.Distance(HexGrid.Center(cell), HexGrid.Center(start)) / 60f;
                if (score > bestScore)
                {
                    best = cell;
                    bestScore = score;
                }
            }

            if (best is not { } chosen)
            {
                return null;
            }

            region.Add(chosen);
            taken.Add(chosen);
        }

        return region;
    }

    private static WorldMap? Build(MapRecipe recipe, List<List<HexCell>> regions, Random random)
    {
        var owner = new Dictionary<HexCell, int>();
        for (var id = 0; id < regions.Count; id++)
        {
            foreach (var cell in regions[id])
            {
                owner[cell] = id;
            }
        }

        var neighbors = regions.Select((cells, id) => cells.SelectMany(HexGrid.Neighbors)
            .Where(owner.ContainsKey)
            .Select(cell => owner[cell])
            .Where(other => other != id)
            .Distinct()
            .Order()
            .ToArray()).ToArray();

        // A city holds at most four dice and only falls to more than it holds, so a full city
        // can only be taken from open land. Keeping the open land in one piece, and next to
        // every city, guarantees that the whole map can always be conquered.
        var sites = Enumerable.Range(0, regions.Count).Where(id => KeepsLandOpen(neighbors, new HashSet<int> { id })).ToArray();
        random.Shuffle(sites);
        var cities = new HashSet<int>();
        var walls = new int[regions.Count];
        foreach (var site in sites)
        {
            if (cities.Count == recipe.Cities)
            {
                break;
            }

            cities.Add(site);
            if (KeepsLandOpen(neighbors, cities))
            {
                walls[site] = recipe.MaxWallLevel - (cities.Count - 1) % recipe.MaxWallLevel;
            }
            else
            {
                cities.Remove(site);
            }
        }

        if (cities.Count < recipe.Cities)
        {
            return null;
        }

        var land = Enumerable.Range(0, regions.Count).Where(id => walls[id] == 0).ToArray();
        random.Shuffle(land);
        var kinds = new Terrain[regions.Count];
        for (var i = 0; i < recipe.Forests + recipe.Hills + recipe.Mountains; i++)
        {
            kinds[land[i]] = i < recipe.Forests ? Terrain.Forest
                : i < recipe.Forests + recipe.Hills ? Terrain.Hills
                : Terrain.Mountain;
        }

        var territories = regions.Select((cells, id) => new Territory(
            id,
            kinds[id],
            walls[id],
            cells,
            FindAnchor(cells),
            neighbors[id])).ToArray();
        return new WorldMap(territories);
    }

    /// <summary>
    /// True if the territories that are not cities stay connected to each other and every city
    /// touches at least one of them.
    /// </summary>
    private static bool KeepsLandOpen(int[][] neighbors, HashSet<int> cities)
    {
        var start = Enumerable.Range(0, neighbors.Length).First(id => !cities.Contains(id));
        var seen = new HashSet<int> { start };
        var pending = new Stack<int>(seen);
        while (pending.TryPop(out var id))
        {
            foreach (var next in neighbors[id].Where(next => !cities.Contains(next) && seen.Add(next)))
            {
                pending.Push(next);
            }
        }

        return seen.Count + cities.Count == neighbors.Length
            && cities.All(city => neighbors[city].Any(id => !cities.Contains(id)));
    }

    /// <summary>The most "inner" cell: farthest from anything outside, then closest to the middle.</summary>
    private static Vector2 FindAnchor(List<HexCell> cells)
    {
        var inside = cells.ToHashSet();
        var middle = cells.Aggregate(Vector2.Zero, (sum, cell) => sum + HexGrid.Center(cell)) / cells.Count;
        var outside = cells
            .SelectMany(cell => Enumerable.Range(0, 6).Select(side => HexGrid.Neighbor(cell, side)))
            .Where(cell => !inside.Contains(cell))
            .Select(HexGrid.Center)
            .ToArray();
        return cells.Select(HexGrid.Center)
            .OrderByDescending(point => outside.Min(other => Vector2.Distance(point, other)) - Vector2.Distance(point, middle) * 0.2f)
            .First();
    }
}
