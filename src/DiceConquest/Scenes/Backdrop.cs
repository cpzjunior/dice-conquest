using System;
using Microsoft.Xna.Framework;
using DiceConquest.Rendering;

namespace DiceConquest.Scenes;

/// <summary>Dim dice tumbling slowly behind the menus.</summary>
public sealed class Backdrop
{
    private const int DiceCount = 16;

    private readonly int _width;
    private readonly int _height;
    private float _time;

    /// <summary>Creates the backdrop for a screen size.</summary>
    /// <param name="width">Virtual screen width.</param>
    /// <param name="height">Virtual screen height.</param>
    public Backdrop(int width, int height)
    {
        _width = width;
        _height = height;
    }

    /// <summary>Advances the animation.</summary>
    /// <param name="deltaSeconds">Frame duration.</param>
    public void Update(float deltaSeconds) => _time += deltaSeconds;

    /// <summary>Draws the dice.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void Draw(Renderer renderer)
    {
        var theme = renderer.Theme;
        var body = Color.Lerp(theme.Background, theme.Line, 0.35f);
        for (var i = 0; i < DiceCount; i++)
        {
            // Everything comes from the index and the time, so there is no state to keep.
            var size = 44f + i * 37 % 50;
            var speed = 9f + i * 13 % 14;
            var x = (i * 211 + 90) % _width + MathF.Sin(_time * 0.2f + i) * 24f;
            var y = _height + size - (i * 137 + _time * speed) % (_height + size * 2f);
            DiceArt.Draw(renderer, new Vector2(x, y), size, 1 + i % 6, body, theme.Background, _time * (i % 2 == 0 ? 0.12f : -0.09f) + i);
        }
    }
}

/// <summary>Drawing helpers shared by every screen.</summary>
public static class ScreenDrawing
{
    /// <summary>Darkens everything drawn so far, for overlays and pause screens.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="amount">0 (no change) to 1 (black).</param>
    public static void Dim(Renderer renderer, float amount = 0.65f) =>
        renderer.FillRect(0f, 0f, renderer.Width, renderer.Height, Color.Black * amount);

    /// <summary>Screen title in the standard position.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="title">Text of the title.</param>
    /// <param name="y">Top of the title.</param>
    public static void DrawTitle(Renderer renderer, string title, float y = 60f) =>
        renderer.DrawText(renderer.TitleFont, title, new Vector2(renderer.Width / 2f, y), renderer.Theme.Text, TextAlign.Center, 0.8f);

    /// <summary>Small dim text centered near the bottom of the screen (hints, help).</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="text">Text to draw.</param>
    /// <param name="y">Top of the text.</param>
    public static void DrawFooter(Renderer renderer, string text, float y = 665f) =>
        renderer.DrawText(renderer.UiFont, text, new Vector2(renderer.Width / 2f, y), renderer.Theme.TextDim, TextAlign.Center, 0.7f);

    /// <summary>
    /// A five-pointed star made of five petals. The fonts only have Latin-1 characters, so the
    /// stars on screen are drawn, not typed.
    /// </summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="center">Center of the star.</param>
    /// <param name="radius">Distance from the center to a tip.</param>
    /// <param name="color">Fill color.</param>
    public static void DrawStar(Renderer renderer, Vector2 center, float radius, Color color)
    {
        for (var i = 0; i < 5; i++)
        {
            var angle = -MathF.PI / 2f + i * MathF.Tau / 5f;
            var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            renderer.FillRotatedRect(center + direction * radius * 0.5f, new Vector2(radius, radius * 0.42f), angle, color);
        }

        renderer.FillCircle(center, radius * 0.42f, color);
    }

    /// <summary>A row of stars: earned ones in the accent color, the rest dim.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="left">Center of the first star.</param>
    /// <param name="earned">Stars earned.</param>
    /// <param name="total">Stars in the row.</param>
    /// <param name="radius">Size of each star.</param>
    /// <param name="spacing">Distance between star centers; 0 packs them close together.</param>
    public static void DrawStarRow(Renderer renderer, Vector2 left, int earned, int total, float radius, float spacing = 0f)
    {
        var step = spacing > 0f ? spacing : radius * 2.4f;
        for (var i = 0; i < total; i++)
        {
            var color = i < earned ? renderer.Theme.Accent : renderer.Theme.Line;
            DrawStar(renderer, left + new Vector2(i * step, 0f), radius, color);
        }
    }
}
