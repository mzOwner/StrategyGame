using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Strategy.Engine.Input;

/// <summary>
/// Keyboard and mouse state for one frame, including edges such as a key press or a click.
/// </summary>
public sealed class InputManager
{
    private KeyboardState _previousKeyboard;
    private KeyboardState _keyboard;
    private MouseState _previousMouse;
    private MouseState _mouse;

    /// <summary>Samples the keyboard and mouse. Call once at the start of the update.</summary>
    public void Update()
    {
        _previousKeyboard = _keyboard;
        _previousMouse = _mouse;
        _keyboard = Keyboard.GetState();
        _mouse = Mouse.GetState();
    }

    /// <summary>True while the key is held.</summary>
    public bool IsKeyDown(Keys key)
    {
        return _keyboard.IsKeyDown(key);
    }

    /// <summary>True on the frame the key transitions from up to down.</summary>
    public bool IsKeyPressed(Keys key)
    {
        return _keyboard.IsKeyDown(key) && _previousKeyboard.IsKeyUp(key);
    }

    /// <summary>True on the frame the left button transitions from up to down.</summary>
    public bool IsLeftClick =>
        _mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;

    /// <summary>Mouse position in screen pixels.</summary>
    public Point MousePosition => _mouse.Position;

    /// <summary>Change in the scroll wheel since the previous sample.</summary>
    public int ScrollDelta => _mouse.ScrollWheelValue - _previousMouse.ScrollWheelValue;
}
