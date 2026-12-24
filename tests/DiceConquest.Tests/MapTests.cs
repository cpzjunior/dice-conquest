using System;
using System.Collections.Generic;
using System.Linq;
using DiceConquest.Core.Map;
using DiceConquest.Core.Stages;
using DiceConquest.Settings;
using Xunit;

namespace DiceConquest.Tests;

public class HexGridTests
{
    [Fact]
    public void Neighbors_are_mutual_and_equally_distant()
    {
        foreach (var cell in new[] { new HexCell(5, 4), new HexCell(5, 5) })
        {
            for (var side = 0; side < 6; side++)
            {
                var other = HexGrid.Neighbor(cell, side);

                Assert.Equal(cell, HexGrid.Neighbor(other, (side + 3) % 6));
                Assert.Equal(HexGrid.CellWidth, (HexGrid.Center(other) - HexGrid.Center(cell)).Length(), 2);
            }
        }
    }

    [Fact]
    public void Two_neighbors_share_the_corners_of_their_side()
    {
        var cell = new HexCell(7, 6);
        for (var side = 0; side < 6; side++)
        {
            var other = HexGrid.Neighbor(cell, side);

            Assert.True((HexGrid.Corner(cell, side) - HexGrid.Corner(other, side + 4)).Length() < 0.01f);
            Assert.True((HexGrid.Corner(cell, side + 1) - HexGrid.Corner(other, side + 3)).Length() < 0.01f);
        }
    }

    [Fact]
    public void The_center_of_every_cell_is_inside_it()
    {
        for (var row = 0; row < HexGrid.Rows; row++)
        {
            for (var column = 0; column < HexGrid.Columns; column++)
            {
                var cell = new HexCell(column, row);
                Assert.Equal(cell, HexGrid.CellAt(HexGrid.Center(cell)));
            }
        }
    }

    [Fact]
    public void Points_outside_the_grid_have_no_cell()
    {
        Assert.Null(HexGrid.CellAt(new System.Numerics.Vector2(-50f, -50f)));
        Assert.Null(HexGrid.CellAt(new System.Numerics.Vector2(HexGrid.Width + 50f, 100f)));
    }
}

public class MapGeneratorTests
{
    /// <summary>Every campaign map and a good sample of quick play maps.</summary>
    private static IEnumerable<MapRecipe> Recipes() => StageCatalog.All.Select(stage => stage.Setup.Map)
        .Concat(Enum.GetValues<MapSize>().SelectMany(size => Enumerable.Range(1, 60)
            .Select(number => new QuickPlaySettings { Size = size, MapNumber = number }.ToSetup().Map)));

    [Fact]
    public void The_same_recipe_gives_the_same_map()
    {
        var recipe = StageCatalog.Get(StageId.IronRing).Setup.Map;
        var first = MapGenerator.Generate(recipe);
        var second = MapGenerator.Generate(recipe);

        Assert.Equal(first.Territories.Select(t => (t.Terrain, t.WallLevel, t.Anchor)), second.Territories.Select(t => (t.Terrain, t.WallLevel, t.Anchor)));
        Assert.Equal(first.Territories.SelectMany(t => t.Cells), second.Territories.SelectMany(t => t.Cells));
    }

    [Fact]
    public void Maps_have_what_the_recipe_asks_for()
    {
        foreach (var recipe in Recipes())
        {
            var map = MapGenerator.Generate(recipe);

            Assert.Equal(recipe.Territories, map.Territories.Count);
            Assert.Equal(recipe.Forests, map.Territories.Count(t => t.Terrain == Terrain.Forest));
            Assert.Equal(recipe.Hills, map.Territories.Count(t => t.Terrain == Terrain.Hills));
            Assert.Equal(recipe.Mountains, map.Territories.Count(t => t.Terrain == Terrain.Mountain));
            Assert.Equal(recipe.Cities, map.Territories.Count(t => t.IsCity));
            Assert.All(map.Territories.Where(t => t.IsCity), t => Assert.Equal(Terrain.Plains, t.Terrain));
            Assert.All(map.Territories, t => Assert.InRange(t.WallLevel, 0, recipe.MaxWallLevel));
        }
    }

    [Fact]
    public void Maps_are_connected_and_no_cell_belongs_to_two_territories()
    {
        foreach (var recipe in Recipes())
        {
            var map = MapGenerator.Generate(recipe);
            var cells = map.Territories.SelectMany(t => t.Cells).ToArray();

            Assert.True(map.IsConnected());
            Assert.Equal(cells.Length, cells.Distinct().Count());
            Assert.All(cells, cell => Assert.True(HexGrid.Contains(cell)));
            Assert.All(map.Territories, t => Assert.All(t.Neighbors, id => Assert.Contains(t.Id, map.Territories[id].Neighbors)));
        }
    }

    [Fact]
    public void Every_city_can_be_attacked_from_open_land_that_is_all_connected()
    {
        // A full city only falls to more dice than another city can hold, so without open land
        // next to it the map could never be conquered.
        foreach (var recipe in Recipes())
        {
            var map = MapGenerator.Generate(recipe);
            var open = map.Territories.Where(t => !t.IsCity).Select(t => t.Id).ToHashSet();
            var seen = new HashSet<int> { open.First() };
            var queue = new Queue<int>(seen);
            while (queue.TryDequeue(out var id))
            {
                foreach (var next in map.Territories[id].Neighbors.Where(next => open.Contains(next) && seen.Add(next)))
                {
                    queue.Enqueue(next);
                }
            }

            Assert.Equal(open.Count, seen.Count);
            Assert.All(map.Territories.Where(t => t.IsCity), t => Assert.Contains(t.Neighbors, open.Contains));
        }
    }

    [Fact]
    public void The_dice_of_two_territories_never_overlap()
    {
        foreach (var recipe in Recipes())
        {
            var anchors = MapGenerator.Generate(recipe).Territories.Select(t => t.Anchor).ToArray();
            for (var i = 0; i < anchors.Length; i++)
            {
                for (var j = i + 1; j < anchors.Length; j++)
                {
                    var gap = anchors[i] - anchors[j];
                    Assert.True(MathF.Abs(gap.X) >= 60f || MathF.Abs(gap.Y) >= 40f, $"{recipe}: {i} and {j} are too close.");
                }
            }
        }
    }

    [Fact]
    public void Impossible_recipes_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => MapGenerator.Generate(new MapRecipe(1, 5, Forests: 6)));
    }
}
