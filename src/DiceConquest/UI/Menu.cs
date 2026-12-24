using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using DiceConquest.Audio;
using DiceConquest.Input;
using DiceConquest.Rendering;

namespace DiceConquest.UI;

/// <summary>
/// Vertical menu for mouse and keyboard. Adjustable rows: click the left or right half, use the
/// wheel, or press A/D. Every screen of the game is built from one of these.
/// </summary>
public sealed class Menu
{
    private readonly List<MenuItem> _items = new();

    /// <summary>Horizontal center of the menu.</summary>
    public float CenterX { get; init; } = 640f;

    /// <summary>Y of the first row.</summary>
    public float Top { get; init; } = 320f;

    /// <summary>Width of every row.</summary>
    public float Width { get; init; } = 560f;

    /// <summary>Distance between rows.</summary>
    public float RowHeight { get; init; } = 58f;

    /// <summary>Text size multiplier.</summary>
    public float TextScale { get; init; } = 1f;

    /// <summary>Called on Esc. Null means "back" does nothing on this menu.</summary>
    public Action? OnBack { get; init; }

    /// <summary>Index of the highlighted row: the last one reached with the mouse or the keys.</summary>
    public int SelectedIndex { get; private set; }

    /// <summary>The highlighted row.</summary>
    public MenuItem Selected => _items[SelectedIndex];

    /// <summary>Adds a row; returns the menu so calls can be chained.</summary>
    /// <param name="item">Row to add.</param>
    public Menu Add(MenuItem item)
    {
        _items.Add(item);
        return this;
    }

    /// <summary>Highlights a row.</summary>
    /// <param name="index">Row index (clamped to the valid range).</param>
    public void Select(int index) => SelectedIndex = Math.Clamp(index, 0, Math.Max(0, _items.Count - 1));

    /// <summary>Reacts to input. Called once per frame by the owning scene.</summary>
    /// <param name="input">Current input snapshot.</param>
    /// <param name="audio">Plays the navigation sounds.</param>
    public void Update(InputState input, AudioService audio)
    {
        if (input.Back && OnBack is not null)
        {
            audio.Play(SoundCue.MenuBack);
            OnBack();
            return;
        }

        // A resting mouse must not steal the highlight from the keyboard, so the row under it
        // counts only when the mouse does something.
        var usesMouse = input.MouseMoved || input.LeftClicked || input.ScrollDelta != 0;
        var hovered = usesMouse ? HoveredIndex(input.MousePosition) : -1;
        if (hovered >= 0)
        {
            Highlight(hovered, audio);
        }

        if (input.MenuVertical != 0)
        {
            Highlight((SelectedIndex + input.MenuVertical + _items.Count) % _items.Count, audio);
        }

        var clicked = hovered >= 0 && input.LeftClicked;
        if (Selected.IsAdjustable)
        {
            var direction = input.MenuHorizontal != 0 ? input.MenuHorizontal
                : hovered >= 0 && input.ScrollDelta != 0 ? Math.Sign(input.ScrollDelta)
                : clicked ? (input.MousePosition.X < RowBounds(hovered).Center.X ? -1 : 1)
                : 0;
            if (direction != 0)
            {
                Selected.Adjust(direction);
                audio.Play(SoundCue.MenuMove);
            }
        }
        else if (clicked || input.MenuConfirm)
        {
            audio.Play(Selected.IsEnabled ? SoundCue.MenuConfirm : SoundCue.MenuBack);
            if (Selected.IsEnabled)
            {
                Selected.Activate();
            }
        }
    }

    /// <summary>Draws every row; the selected one gets a highlight bar.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void Draw(Renderer renderer)
    {
        var font = renderer.UiFont;
        var theme = renderer.Theme;

        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            var row = RowBounds(i);
            var selected = i == SelectedIndex;
            var color = !item.IsEnabled ? theme.TextDim : selected ? theme.Accent : theme.Text;
            var textY = row.Center.Y - font.LineSpacing * TextScale / 2f;

            if (selected)
            {
                renderer.FillRect(row, theme.Accent * 0.12f);
                renderer.FillRect(row.X, row.Y, 4, row.Height, theme.Accent);
            }

            var value = item.Value;
            if (value is null)
            {
                renderer.DrawText(font, item.Label(), new Vector2(row.Center.X, textY), color, TextAlign.Center, TextScale);
                continue;
            }

            renderer.DrawText(font, item.Label(), new Vector2(row.X + 24, textY), color, TextAlign.Left, TextScale);
            var shownValue = item.IsAdjustable ? $"<  {value}  >" : value;
            renderer.DrawText(font, shownValue, new Vector2(row.Right - 24, textY), color, TextAlign.Right, TextScale);
        }
    }

    private void Highlight(int index, AudioService audio)
    {
        if (index != SelectedIndex)
        {
            SelectedIndex = index;
            audio.Play(SoundCue.MenuMove);
        }
    }

    /// <summary>Index of the row under the mouse, or -1.</summary>
    private int HoveredIndex(Vector2 mouse)
    {
        for (var i = 0; i < _items.Count; i++)
        {
            if (RowBounds(i).Contains(mouse.ToPoint()))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Screen area of a row.</summary>
    private Rectangle RowBounds(int index) => new(
        (int)(CenterX - Width / 2f),
        (int)(Top + index * RowHeight),
        (int)Width,
        (int)RowHeight - 8);
}
