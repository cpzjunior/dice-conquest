using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using DiceConquest.Core.Map;
using DiceConquest.Core.Match;

namespace DiceConquest.Rendering;

/// <summary>
/// Draws the board: hexagons in the color of their owner, terrain drawings, borders, walls
/// and garrisons.
/// </summary>
/// <remarks>
/// The triangles are computed again only when an owner changes (<see cref="Refresh"/>), not in
/// every frame. The scattered trees and rocks come from the position of each cell, never from
/// a random number: a random choice while drawing would make them jump.
/// </remarks>
public sealed class MapArt
{
    private static readonly Color Stone = new(176, 178, 186);
    private static readonly Color StoneDark = new(92, 94, 106);

    private readonly WorldMap _map;
    private readonly List<VertexPositionColor> _ground = new();
    private readonly List<VertexPositionColor> _overlay = new();
    private readonly List<(Vector2 From, Vector2 To, int Territory, int Other)> _borders = new();

    /// <summary>Prepares the borders, which never change.</summary>
    /// <param name="map">The board.</param>
    public MapArt(WorldMap map)
    {
        _map = map;
        foreach (var territory in map.Territories)
        {
            foreach (var cell in territory.Cells)
            {
                for (var side = 0; side < 6; side++)
                {
                    var other = map.TerritoryAt(HexGrid.Neighbor(cell, side));
                    if (other != territory.Id)
                    {
                        _borders.Add((MapLayout.ToScreen(HexGrid.Corner(cell, side)), MapLayout.ToScreen(HexGrid.Corner(cell, side + 1)), territory.Id, other));
                    }
                }
            }
        }
    }

    /// <summary>Rebuilds the colored ground. Call it at the start and when a territory changes hands.</summary>
    /// <param name="match">Current owners.</param>
    public void Refresh(ConquestMatch match)
    {
        _ground.Clear();
        foreach (var territory in _map.Territories)
        {
            var owner = match.OwnerOf(territory.Id);
            foreach (var cell in territory.Cells)
            {
                // Two close tones, alternating like tiles, give the ground some texture.
                var tone = ((cell.Column + cell.Row) & 1) == 0 ? 0f : 0.045f;
                AddHexagon(_ground, cell, Color.Lerp(PlayerColors.Of(owner), Color.White, tone));
            }
        }

        foreach (var territory in _map.Territories)
        {
            AddTerrain(territory, match.OwnerOf(territory.Id));
        }
    }

    /// <summary>Draws the ground and the borders.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="highlighted">Territory under the mouse, or -1.</param>
    /// <param name="selected">Territory chosen to attack, or -1.</param>
    /// <param name="marked">Territories with a colored outline (valid choices).</param>
    /// <param name="pulse">0 to 1, animates the outlines.</param>
    public void DrawGround(Renderer renderer, int highlighted, int selected, IReadOnlyCollection<int> marked, float pulse)
    {
        renderer.FillTriangles(_ground);

        _overlay.Clear();
        AddGlow(highlighted, 0.16f);
        AddGlow(selected, 0.3f);
        renderer.FillTriangles(_overlay);

        foreach (var (from, to, _, other) in _borders)
        {
            renderer.DrawLine(from, to, other == WorldMap.Sea ? 5f : 3f, new Color(18, 22, 32));
        }

        foreach (var (from, to, territory, _) in _borders)
        {
            if (territory == selected)
            {
                renderer.DrawLine(from, to, 5f, Color.White);
            }
            else if (marked.Contains(territory))
            {
                renderer.DrawLine(from, to, 3f, Color.Lerp(renderer.Theme.Accent, Color.White, pulse * 0.6f));
            }
        }
    }

    /// <summary>Draws the walls and the dice of every territory.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="match">Current dice.</param>
    /// <param name="popping">Territory whose dice just changed, or -1.</param>
    /// <param name="pop">0 (normal size) to 1 (biggest).</param>
    public void DrawGarrisons(Renderer renderer, ConquestMatch match, int popping, float pop)
    {
        foreach (var territory in _map.Territories)
        {
            var center = MapLayout.ToScreen(territory.Anchor);
            if (territory.IsCity)
            {
                DrawWalls(renderer, center, territory.WallLevel);
            }

            DiceArt.DrawGarrison(renderer, center, match.DiceIn(territory.Id), territory.Id == popping ? 1f + pop * 0.35f : 1f);
        }
    }

    /// <summary>A stone wall around the dice, with one flag per level.</summary>
    private static void DrawWalls(Renderer renderer, Vector2 center, int level)
    {
        const float width = 72f;
        const float height = 40f;
        var left = center.X - width / 2f;
        var top = center.Y - height / 2f;

        renderer.FillRect(left - 3f, top - 3f, width + 6f, height + 6f, StoneDark);
        renderer.FillRect(left, top, width, height, Stone);
        renderer.FillRect(left + 5f, top + 5f, width - 10f, height - 10f, new Color(70, 72, 84));
        for (var i = 0; i < 5; i++)
        {
            renderer.FillRect(left - 3f + i * 16.5f, top - 10f, 12f, 9f, StoneDark);
            renderer.FillRect(left - 1f + i * 16.5f, top - 8f, 8f, 9f, Stone);
        }

        for (var i = 0; i < level; i++)
        {
            var pole = new Vector2(center.X + (i - (level - 1) / 2f) * 20f, top - 24f);
            renderer.FillRect(pole.X - 1f, pole.Y, 2.5f, 16f, new Color(24, 26, 34));
            renderer.FillRect(pole.X + 1f, pole.Y, 11f, 8f, Color.White);
        }
    }

    private void AddGlow(int territory, float strength)
    {
        if (territory < 0)
        {
            return;
        }

        foreach (var cell in _map.Territories[territory].Cells)
        {
            AddHexagon(_overlay, cell, Color.White * strength);
        }
    }

    private void AddTerrain(Territory territory, int owner)
    {
        var anchor = MapLayout.ToScreen(territory.Anchor);
        var dark = PlayerColors.Dark(owner);
        foreach (var cell in territory.Cells)
        {
            var center = MapLayout.ToScreen(HexGrid.Center(cell));
            var offset = center - anchor;

            // The middle belongs to the dice.
            if (MathF.Abs(offset.X) < 42f && MathF.Abs(offset.Y) < 24f)
            {
                continue;
            }

            switch (territory.Terrain)
            {
                case Terrain.Forest:
                    AddTriangle(center + new Vector2(-6f, 9f), 13f, 19f, dark);
                    AddTriangle(center + new Vector2(6f, 11f), 11f, 15f, dark);
                    break;
                case Terrain.Hills:
                    AddMound(center + new Vector2(0f, 7f), 13f, 11f, dark);
                    AddMound(center + new Vector2(0f, 7f), 9f, 7f, PlayerColors.Of(owner));
                    break;
                case Terrain.Mountain:
                    AddTriangle(center + new Vector2(0f, 12f), 30f, 27f, dark);
                    AddTriangle(center + new Vector2(0f, -6f), 10f, 9f, new Color(238, 242, 248));
                    break;
            }
        }
    }

    private static void AddHexagon(List<VertexPositionColor> target, HexCell cell, Color color)
    {
        var center = MapLayout.ToScreen(HexGrid.Center(cell));
        for (var i = 0; i < 6; i++)
        {
            Add(target, center, MapLayout.ToScreen(HexGrid.Corner(cell, i)), MapLayout.ToScreen(HexGrid.Corner(cell, i + 1)), color);
        }
    }

    /// <summary>An upright triangle standing on <paramref name="foot"/>.</summary>
    private void AddTriangle(Vector2 foot, float width, float height, Color color) =>
        Add(_ground, foot + new Vector2(-width / 2f, 0f), foot + new Vector2(width / 2f, 0f), foot + new Vector2(0f, -height), color);

    /// <summary>The upper half of an ellipse.</summary>
    private void AddMound(Vector2 foot, float width, float height, Color color)
    {
        const int pieces = 8;
        for (var i = 0; i < pieces; i++)
        {
            Add(_ground, foot, Point(i), Point(i + 1), color);
        }

        Vector2 Point(int i)
        {
            var angle = MathF.PI * (1f + i / (float)pieces);
            return foot + new Vector2(MathF.Cos(angle) * width, MathF.Sin(angle) * height);
        }
    }

    private static void Add(List<VertexPositionColor> target, Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        target.Add(new VertexPositionColor(new Vector3(a, 0f), color));
        target.Add(new VertexPositionColor(new Vector3(b, 0f), color));
        target.Add(new VertexPositionColor(new Vector3(c, 0f), color));
    }
}
