using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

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
    /// <summary>
    /// Systems also report a finger as a mouse, some of them only after it leaves the screen.
    /// The mouse is ignored this long after a touch (half a second), or a tap would count twice.
    /// </summary>
    private const int MouseSilenceFrames = 30;

    private readonly List<TouchPoint> _touches = new();
    private KeyboardState _keyboard;
    private KeyboardState _previousKeyboard;
    private MouseState _mouse;
    private MouseState _previousMouse;
    private MouseState _rawMouse;
    private bool _tapped;
    private int _framesSinceTouch = MouseSilenceFrames;
    private bool _phoneBack;
    private bool _previousPhoneBack;

    /// <summary>Fingers on the screen, in virtual-screen coordinates.</summary>
    public IReadOnlyList<TouchPoint> Touches => _touches;

    /// <summary>True while the player uses a finger: until the mouse or the keyboard is used.</summary>
    public bool UsingTouch { get; private set; }

    /// <summary>Mouse position in virtual-screen coordinates (1280x720).</summary>
    public Vector2 MousePosition { get; private set; }

    /// <summary>True if the mouse moved since the previous frame.</summary>
    public bool MouseMoved { get; private set; }

    /// <summary>Left mouse button (or a finger) went down this frame.</summary>
    public bool LeftClicked => _tapped ||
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
    public bool Back => Pressed(Keys.Escape) || (_phoneBack && !_previousPhoneBack);

    /// <summary>Debug only: conquer the map at once (F9).</summary>
    public bool DebugForceWin => Pressed(Keys.F9);

    /// <summary>Debug only: lose the match at once (F10).</summary>
    public bool DebugForceLoss => Pressed(Keys.F10);

    /// <summary>Save a screenshot of the game screen: F2.</summary>
    public bool Screenshot => Pressed(Keys.F2);

    /// <summary>Start or stop recording a video of the game screen: F3.</summary>
    public bool ToggleRecording => Pressed(Keys.F3);

    /// <summary>Starts in touch mode, on systems where a finger is the usual control.</summary>
    public void ExpectTouch() => UsingTouch = true;

    /// <summary>Reads the devices. Called once per frame, before the scenes update.</summary>
    /// <param name="windowIsActive">False while the window is in the background: input is then ignored.</param>
    /// <param name="screenToVirtual">Converts window pixels to virtual-screen coordinates.</param>
    public void Update(bool windowIsActive, Func<Point, Vector2> screenToVirtual)
    {
        _previousKeyboard = _keyboard;
        _previousMouse = _mouse;
        _previousPhoneBack = _phoneBack;
        ReadTouches(windowIsActive, screenToVirtual);

        if (windowIsActive)
        {
            _keyboard = Keyboard.GetState();
            ReadMouse();

            // The "back" of a phone arrives as a gamepad button. This game has no gamepad controls.
            _phoneBack = UsingTouch && GamePad.GetState(PlayerIndex.One).IsButtonDown(Buttons.Back);
        }
        else
        {
            _keyboard = default;
            _phoneBack = false;
        }

        if (_keyboard.GetPressedKeyCount() > 0)
        {
            UsingTouch = false;
        }

        var position = _touches.Count > 0 ? _touches[0].Position
            : UsingTouch ? MousePosition
            : screenToVirtual(_mouse.Position);
        MouseMoved = position != MousePosition;
        MousePosition = position;
    }

    /// <summary>Reads the fingers. Only the ones that are down matter; a lifted finger just disappears.</summary>
    private void ReadTouches(bool windowIsActive, Func<Point, Vector2> screenToVirtual)
    {
        _touches.Clear();
        _tapped = false;
        _framesSinceTouch = Math.Min(_framesSinceTouch + 1, MouseSilenceFrames);

        // Read even in the background, so an old touch does not show up later as a new one.
        var state = TouchPanel.GetState();
        if (!windowIsActive)
        {
            return;
        }

        foreach (var touch in state)
        {
            if (touch.State is TouchLocationState.Pressed or TouchLocationState.Moved)
            {
                var started = touch.State == TouchLocationState.Pressed;
                _touches.Add(new TouchPoint(touch.Id, started, screenToVirtual(touch.Position.ToPoint())));
                _tapped |= started && _touches.Count == 1;
            }
        }

        if (_touches.Count > 0)
        {
            UsingTouch = true;
            _framesSinceTouch = 0;
        }
    }

    /// <summary>Reads the mouse, unless what it reports is really a finger.</summary>
    private void ReadMouse()
    {
        var raw = Mouse.GetState();
        var changed = raw != _rawMouse;
        _rawMouse = raw;

        if (_framesSinceTouch < MouseSilenceFrames)
        {
            _mouse = default;
            return;
        }

        _mouse = raw;
        UsingTouch &= !changed;
    }

    /// <summary>-1, 1 or 0 from two pairs of keys; opposite keys cancel each other.</summary>
    private int Step(Keys back, Keys backArrow, Keys forward, Keys forwardArrow) =>
        (Pressed(forward) || Pressed(forwardArrow) ? 1 : 0) - (Pressed(back) || Pressed(backArrow) ? 1 : 0);

    /// <summary>True only on the frame a key goes down.</summary>
    private bool Pressed(Keys key) => _keyboard.IsKeyDown(key) && !_previousKeyboard.IsKeyDown(key);
}
