using System;
using Microsoft.Xna.Framework;

namespace DiceConquest.Rendering;

/// <summary>Draws dice from circles and rectangles.</summary>
public static class DiceArt
{
    // Pips of each face on a 3x3 grid: bit 0 is the top-left, bit 8 the bottom-right.
    private static readonly int[] Pips =
    {
        0b000_010_000,
        0b100_000_001,
        0b100_010_001,
        0b101_000_101,
        0b101_010_101,
        0b101_101_101,
    };

    /// <summary>Draws a die seen from the front.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Center of the die.</param>
    /// <param name="size">Side.</param>
    /// <param name="face">Face from 1 to 6.</param>
    /// <param name="body">Color of the die.</param>
    /// <param name="pips">Color of the pips.</param>
    /// <param name="rotation">Rotation in radians.</param>
    public static void Draw(Renderer renderer, Vector2 center, float size, int face, Color body, Color pips, float rotation = 0f)
    {
        var right = new Vector2(MathF.Cos(rotation), MathF.Sin(rotation));
        var down = new Vector2(-right.Y, right.X);
        FillRounded(renderer, center, size, rotation, body);

        var mask = Pips[Math.Clamp(face, 1, Pips.Length) - 1];
        for (var i = 0; i < 9; i++)
        {
            if ((mask >> i & 1) != 0)
            {
                var offset = right * (i % 3 - 1) + down * (i / 3 - 1);
                renderer.FillCircle(center + offset * size * 0.26f, size * 0.09f, pips);
            }
        }
    }

    /// <summary>A square with round corners: two crossed bars and four circles.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Center.</param>
    /// <param name="size">Side.</param>
    /// <param name="rotation">Rotation in radians.</param>
    /// <param name="color">Fill color; it must be opaque, because the parts overlap.</param>
    public static void FillRounded(Renderer renderer, Vector2 center, float size, float rotation, Color color)
    {
        var corner = size * 0.2f;
        renderer.FillRotatedRect(center, new Vector2(size, size - corner * 2f), rotation, color);
        renderer.FillRotatedRect(center, new Vector2(size - corner * 2f, size), rotation, color);
        var right = new Vector2(MathF.Cos(rotation), MathF.Sin(rotation));
        var down = new Vector2(-right.Y, right.X);
        var reach = size / 2f - corner;
        for (var i = 0; i < 4; i++)
        {
            var x = i % 2 == 0 ? -reach : reach;
            var y = i < 2 ? -reach : reach;
            renderer.FillCircle(center + right * x + down * y, corner, color);
        }
    }

    /// <summary>
    /// The garrison of a territory: a number next to a pile with that many small dice, so the
    /// strength can be read or just seen.
    /// </summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Center of the whole drawing.</param>
    /// <param name="count">Dice in the territory.</param>
    /// <param name="scale">Size multiplier, for the "a die just landed" pop.</param>
    public static void DrawGarrison(Renderer renderer, Vector2 center, int count, float scale = 1f)
    {
        const float step = 13f;
        var columns = Math.Min(3, count);
        var rows = (count + 2) / 3;
        var numberWidth = 17f;
        var left = center.X - (numberWidth + columns * step) * scale / 2f;

        DrawOutlined(renderer, count.ToString(System.Globalization.CultureInfo.InvariantCulture), new Vector2(left + 7f * scale, center.Y), 0.86f * scale);
        for (var i = 0; i < count; i++)
        {
            var row = i / 3;
            var position = new Vector2(
                left + (numberWidth + (i % 3 + 0.5f) * step) * scale,
                center.Y + ((rows - 1) / 2f - row) * step * scale);
            FillRounded(renderer, position, 13f * scale, 0f, new Color(24, 26, 34));
            FillRounded(renderer, position, 10.5f * scale, 0f, new Color(250, 248, 240));
            renderer.FillCircle(position, 1.9f * scale, new Color(24, 26, 34));
        }
    }

    /// <summary>White text with a dark edge, readable on any player color.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Text.</param>
    /// <param name="center">Center.</param>
    /// <param name="scale">Size multiplier.</param>
    public static void DrawOutlined(Renderer renderer, string text, Vector2 center, float scale)
    {
        for (var i = 0; i < 8; i++)
        {
            var angle = i * MathF.PI / 4f;
            renderer.DrawTextCentered(renderer.UiFont, text, center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 2f, new Color(24, 26, 34), scale);
        }

        renderer.DrawTextCentered(renderer.UiFont, text, center, Color.White, scale);
    }
}
