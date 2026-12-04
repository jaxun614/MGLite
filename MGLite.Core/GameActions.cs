using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ZeEngine.Input;

namespace MGLite;

/// <summary>
/// The things the player can do in your game, with their default keys and buttons. Gameplay code asks about
/// these names (<c>Core.Input.Actions.IsDown(GameActions.Primary)</c>) and never about a specific key, so
/// the Controls screen can rebind them and gamepads and touch controls work without extra code.
///
/// Add your own: give it a name here, define it in <see cref="Register"/>, and use it. It shows up in the
/// Controls screen automatically.
/// </summary>
public static class GameActions
{
    public const string MoveLeft = "MoveLeft";
    public const string MoveRight = "MoveRight";
    public const string MoveUp = "MoveUp";
    public const string MoveDown = "MoveDown";
    public const string Primary = "Primary";
    public const string Secondary = "Secondary";
    public const string Pause = "Pause";

    /// <summary>Defines every action and its default bindings.</summary>
    public static void Register(InputMap map)
    {
        map.Define(MoveLeft, "Move Left", InputBinding.Key(Keys.A), InputBinding.Key(Keys.Left),
            InputBinding.Pad(Buttons.DPadLeft), InputBinding.Axis(PadAxis.LeftStickLeft));
        map.Define(MoveRight, "Move Right", InputBinding.Key(Keys.D), InputBinding.Key(Keys.Right),
            InputBinding.Pad(Buttons.DPadRight), InputBinding.Axis(PadAxis.LeftStickRight));
        map.Define(MoveUp, "Move Up", InputBinding.Key(Keys.W), InputBinding.Key(Keys.Up),
            InputBinding.Pad(Buttons.DPadUp), InputBinding.Axis(PadAxis.LeftStickUp));
        map.Define(MoveDown, "Move Down", InputBinding.Key(Keys.S), InputBinding.Key(Keys.Down),
            InputBinding.Pad(Buttons.DPadDown), InputBinding.Axis(PadAxis.LeftStickDown));

        map.Define(Primary, "Primary Action", InputBinding.Key(Keys.Space), InputBinding.Mouse(MouseButton.Left),
            InputBinding.Pad(Buttons.A));
        map.Define(Secondary, "Secondary Action", InputBinding.Key(Keys.E), InputBinding.Mouse(MouseButton.Right),
            InputBinding.Pad(Buttons.X));

        map.Define(Pause, "Pause", InputBinding.Key(Keys.P), InputBinding.Key(Keys.Escape),
            InputBinding.Pad(Buttons.Start));
    }

    /// <summary>
    /// The on-screen controls for touch devices: a stick for movement, two buttons and a pause button.
    /// Positions are in layout units measured inward from a screen corner (see TouchControls).
    /// </summary>
    public static void ConfigureTouchControls(TouchControls touch)
    {
        touch.Clear();
        touch.AddStick(MoveLeft, MoveRight, MoveUp, MoveDown, ScreenAnchor.BottomLeft, new Vector2(190, 190), 120f)
             .AddButton(Primary, "A", ScreenAnchor.BottomRight, new Vector2(150, 150), 70f)
             .AddButton(Secondary, "B", ScreenAnchor.BottomRight, new Vector2(300, 100), 55f)
             .AddButton(Pause, "II", ScreenAnchor.TopRight, new Vector2(60, 60), 34f);
    }
}
