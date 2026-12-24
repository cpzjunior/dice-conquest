using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace DiceConquest.Input;

/// <summary>
/// Snapshot of the mouse and of the keys the game uses, for the current and the previous frame.
/// Comparing both frames tells "just pressed" apart from "being held".
/// </summary>
/// <remarks>
/// A match is played with the mouse only: every decision is "this territory" or "that
/// button", which is exactly what pointing does best. Menus are lists, so they also accept
/// the keyboard. No key is ever required.
/// </remarks>
public sealed class InputState
{
    private KeyboardState _keyboard;
    private KeyboardState _previousKeyboard;
    private MouseState _mouse;
    private MouseState _previousMouse;

    /// <summary>Mouse position in virtual-screen coordinates (1280x720).</summary>
    public Vector2 MousePosition { get; private set; }

    /// <summary>True if the mouse moved since the previous frame.</summary>
    public bool MouseMoved { get; private set; }

    /// <summary>Left mouse button went down this frame.</summary>
    public bool LeftClicked =>
        _mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;

    /// <summary>Right mouse button went down this frame.</summary>
    public bool RightClicked =>
        _mouse.RightButton == ButtonState.Pressed && _previousMouse.RightButton == ButtonState.Released;

    /// <summary>Mouse wheel movement this frame (positive = up).</summary>
    public int ScrollDelta => _mouse.ScrollWheelValue - _previousMouse.ScrollWheelValue;

    /// <summary>Menu row change this frame: -1 for up (W or arrow), 1 for down (S or arrow), 0 for none.</summary>
    public int MenuVertical => Step(Keys.W, Keys.Up, Keys.S, Keys.Down);

    /// <summary>Menu value change this frame: -1 for left (A or arrow), 1 for right (D or arrow), 0 for none.</summary>
    public int MenuHorizontal => Step(Keys.A, Keys.Left, Keys.D, Keys.Right);

    /// <summary>Activate the highlighted menu row: Enter or Space.</summary>
    public bool MenuConfirm => Pressed(Keys.Enter) || Pressed(Keys.Space);

    /// <summary>Go back, or pause a match: Esc.</summary>
    public bool Back => Pressed(Keys.Escape);

    /// <summary>Debug only: conquer the map at once (F9).</summary>
    public bool DebugForceWin => Pressed(Keys.F9);

    /// <summary>Debug only: lose the match at once (F10).</summary>
    public bool DebugForceLoss => Pressed(Keys.F10);

    /// <summary>Save a screenshot of the game screen: F2.</summary>
    public bool Screenshot => Pressed(Keys.F2);

    /// <summary>Start or stop recording a video of the game screen: F3.</summary>
    public bool ToggleRecording => Pressed(Keys.F3);

    /// <summary>Reads the devices. Called once per frame, before the scenes update.</summary>
    /// <param name="windowIsActive">False while the window is in the background: input is then ignored.</param>
    /// <param name="screenToVirtual">Converts window pixels to virtual-screen coordinates.</param>
    public void Update(bool windowIsActive, Func<Point, Vector2> screenToVirtual)
    {
        _previousKeyboard = _keyboard;
        _previousMouse = _mouse;

        if (windowIsActive)
        {
            _keyboard = Keyboard.GetState();
            _mouse = Mouse.GetState();
        }
        else
        {
            _keyboard = default;
        }

        var position = screenToVirtual(_mouse.Position);
        MouseMoved = position != MousePosition;
        MousePosition = position;
    }

    /// <summary>-1, 1 or 0 from two pairs of keys; opposite keys cancel each other.</summary>
    private int Step(Keys back, Keys backArrow, Keys forward, Keys forwardArrow) =>
        (Pressed(forward) || Pressed(forwardArrow) ? 1 : 0) - (Pressed(back) || Pressed(backArrow) ? 1 : 0);

    /// <summary>True only on the frame a key goes down.</summary>
    private bool Pressed(Keys key) => _keyboard.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key);
}
