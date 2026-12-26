using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using DiceConquest.Audio;
using DiceConquest.Input;
using DiceConquest.Rendering;

namespace DiceConquest.UI;

/// <summary>
/// Vertical menu for mouse and keyboard. Adjustable rows: click the left or right half, use the
/// wheel, or press A/D. With a finger, rows are too small to hit safely: a tap only selects, and
/// large buttons at the sides (see <see cref="TouchLayout"/>) do the rest. Every screen of the game is built from one of these.
/// </summary>
public sealed class Menu
{
    private readonly List<MenuItem> _items = new();
    private bool _showsButtons;

    /// <summary>Horizontal center of the menu.</summary>
    public float CenterX { get; set; } = 640f;

    /// <summary>Y of the first row.</summary>
    public float Top { get; init; } = 320f;

    /// <summary>Width of every row.</summary>
    public float Width { get; set; } = 560f;

    /// <summary>Distance between rows.</summary>
    public float RowHeight { get; init; } = 58f;

    /// <summary>Text size multiplier.</summary>
    public float TextScale { get; set; } = 1f;

    /// <summary>False on a screen where a tap anywhere goes back, so it needs no buttons.</summary>
    public bool HasButtons { get; init; } = true;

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
        _showsButtons = input.UsingTouch;
        var button = _showsButtons ? TouchLayout.PressedMenuButton(input.Touches, ButtonShift) : null;
        if (HasOneChoice && button != MenuButton.Confirm)
        {
            button = null;
        }

        if ((button == MenuButton.Back || input.Back) && OnBack is not null)
        {
            audio.Play(SoundCue.MenuBack);
            OnBack();
            return;
        }

        // A resting mouse must not steal the highlight from the keyboard, so the row under it
        // counts only when the mouse does something. A finger counts only when it taps.
        var usesMouse = input.UsingTouch
            ? input.LeftClicked && button is null
            : input.MouseMoved || input.LeftClicked || input.ScrollDelta != 0;
        var hovered = usesMouse ? HoveredIndex(input.MousePosition) : -1;
        if (hovered >= 0)
        {
            var wasSelected = hovered == SelectedIndex;
            Highlight(hovered, audio);
            if (input.UsingTouch && !wasSelected)
            {
                return;
            }
        }

        var vertical = button switch
        {
            MenuButton.Up => -1,
            MenuButton.Down => 1,
            _ => input.MenuVertical,
        };
        if (vertical != 0)
        {
            Highlight((SelectedIndex + vertical + _items.Count) % _items.Count, audio);
        }

        var clicked = hovered >= 0 && input.LeftClicked;
        if (Selected.IsAdjustable)
        {
            var direction = button == MenuButton.Left ? -1
                : button == MenuButton.Right ? 1
                : input.MenuHorizontal != 0 ? input.MenuHorizontal
                : hovered >= 0 && input.ScrollDelta != 0 ? Math.Sign(input.ScrollDelta)
                : clicked ? (input.MousePosition.X < RowBounds(hovered).Center.X ? -1 : 1)
                : 0;
            if (direction != 0)
            {
                Selected.Adjust(direction);
                audio.Play(SoundCue.MenuMove);
            }
        }
        else if (clicked || button == MenuButton.Confirm || input.MenuConfirm)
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

        if (_showsButtons && HasButtons)
        {
            DrawButtons(renderer);
        }
    }

    /// <summary>The buttons sit beside the rows, so they go down with a menu at the bottom of the screen.</summary>
    private float ButtonShift => Top >= 480f ? TouchLayout.LowMenuShift : 0f;

    /// <summary>With a single row there is nothing to move to: only the confirm button is shown.</summary>
    private bool HasOneChoice => _items.Count == 1 && !Selected.IsAdjustable;

    /// <summary>Draws the buttons for fingers. The arrows that do nothing on this row are faint.</summary>
    private void DrawButtons(Renderer renderer)
    {
        var theme = renderer.Theme;
        var shift = new Vector2(0f, ButtonShift);

        renderer.FillCircle(TouchLayout.MenuConfirm + shift, TouchLayout.MenuConfirmRadius, theme.Accent);
        renderer.DrawTextCentered(renderer.UiFont, "OK", TouchLayout.MenuConfirm + shift, theme.Background, 1.2f);
        if (HasOneChoice)
        {
            return;
        }

        var pad = TouchLayout.MenuPad + shift;
        renderer.FillCircle(pad, TouchLayout.MenuPadRadius, theme.Panel);

        var sides = Selected.IsAdjustable ? theme.Text : theme.TextDim * 0.35f;
        DrawArrow(renderer, pad, new Vector2(0f, -1f), theme.Text);
        DrawArrow(renderer, pad, new Vector2(0f, 1f), theme.Text);
        DrawArrow(renderer, pad, new Vector2(-1f, 0f), sides);
        DrawArrow(renderer, pad, new Vector2(1f, 0f), sides);

        if (OnBack is not null)
        {
            renderer.FillCircle(TouchLayout.MenuBack + shift, TouchLayout.MenuBackRadius, theme.Panel);
            renderer.DrawTextCentered(renderer.UiFont, "X", TouchLayout.MenuBack + shift, theme.Text);
        }
    }

    /// <summary>Draws one arrow of the pad, as a stack of thin bars that get shorter towards the tip.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="pad">Center of the pad.</param>
    /// <param name="direction">Where the arrow points (one axis is 0, the other is 1 or -1).</param>
    /// <param name="color">Color.</param>
    private static void DrawArrow(Renderer renderer, Vector2 pad, Vector2 direction, Color color)
    {
        const int Length = 26;
        const float Start = 44f;
        for (var i = 0; i < Length; i++)
        {
            var center = pad + direction * (Start + i);
            var half = Length - i;
            if (direction.X == 0f)
            {
                renderer.FillRect(center.X - half, center.Y, half * 2f, 1f, color);
            }
            else
            {
                renderer.FillRect(center.X, center.Y - half, 1f, half * 2f, color);
            }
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
