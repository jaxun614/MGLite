using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ZeEngine;
using ZeEngine.Graphics;
using ZeEngine.Scenes;

namespace MGLite.Scenes;

/// <summary>
/// Shows the pieces working together: a Camera2D that follows the player, stays inside the world, zooms and
/// shakes; input actions that work with keyboard, gamepad and the on-screen touch controls; and the pause
/// menu on the scene stack. The code is meant to be copied from.
/// </summary>
public class CameraDemoScene : Scene
{
    private const int WorldWidth = 2400;
    private const int WorldHeight = 1400;
    private const int Tile = 64;
    private const float PlayerSpeed = 280f;
    private const int PlayerSize = 28;

    private readonly List<(Rectangle Rect, Color Color)> _pillars = new();
    private SpriteFont _font;
    private Camera2D _camera;
    private Vector2 _player;
    private Vector2 _cursorWorld;
    private float _targetZoom = 1f;

    /// <summary>Show the on-screen stick and buttons on touch devices.</summary>
    public override bool UsesTouchControls => true;

    public override void LoadContent()
    {
        _font = Content.Load<SpriteFont>("fonts/04B_30");
    }

    public override void Initialize()
    {
        base.Initialize();

        // A camera the size of the virtual screen, kept inside the world.
        _camera = new Camera2D { WorldBounds = new Rectangle(0, 0, WorldWidth, WorldHeight) };

        _player = new Vector2(WorldWidth / 2f, WorldHeight / 2f);
        _camera.SnapTo(_player);

        // A few landmarks so movement is visible. A fixed seed keeps the layout the same every visit.
        var random = new Random(7);
        for (int i = 0; i < 45; i++)
        {
            int size = random.Next(1, 4) * Tile / 2;
            var rect = new Rectangle(random.Next(1, WorldWidth / Tile - 2) * Tile, random.Next(1, WorldHeight / Tile - 2) * Tile, size, size);
            var color = new Color(random.Next(90, 220), random.Next(90, 220), random.Next(90, 220));
            _pillars.Add((rect, color));
        }
    }

    public override void Update(GameTime gameTime)
    {
        var actions = Core.Input.Actions;
        var pointer = Core.Input.Pointer;
        float realDt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        float dt = Core.ScaledDelta(gameTime);   // honours the Game speed option

        // Pause: the scene stack puts the pause menu on top and this scene stops updating.
        if (actions.WasPressed(GameActions.Pause))
        {
            Core.PushScene(new PauseScene());
            return;
        }

        // Movement from the four move actions. Keyboard gives 0/1, a stick gives smooth values in between.
        Vector2 move = actions.GetVector(GameActions.MoveLeft, GameActions.MoveRight, GameActions.MoveUp, GameActions.MoveDown);
        _player += move * PlayerSpeed * dt;
        _player = Vector2.Clamp(_player, new Vector2(PlayerSize), new Vector2(WorldWidth - PlayerSize, WorldHeight - PlayerSize));

        if (actions.WasPressed(GameActions.Primary)) _camera.AddTrauma(0.6f);                  // shake (honours the shake options)
        if (actions.WasPressed(GameActions.Secondary)) _targetZoom = _targetZoom > 1.5f ? 1f : 2f;

        if (pointer.ScrollDelta != 0)
            _targetZoom = Math.Clamp(_targetZoom * (pointer.ScrollDelta > 0 ? 1.15f : 1f / 1.15f), 0.5f, 4f);

        // Ease the zoom, follow the player, then let the shake run.
        _camera.Zoom = MathHelper.Lerp(_camera.Zoom, _targetZoom, 1f - MathF.Exp(-10f * realDt));
        _camera.Follow(_player, dt);
        _camera.Update(realDt);

        // Convert the pointer (mouse or finger) from the screen to the world.
        _cursorWorld = _camera.ScreenToWorld(pointer.VirtualPosition);
    }

    public override void Draw(GameTime gameTime)
    {
        Core.GraphicsDevice.Clear(new Color(14, 17, 26));
        SpriteBatch sb = Core.SpriteBatch;

        // Everything between Begin and End is in world coordinates.
        sb.Begin(transformMatrix: _camera.GetViewMatrix(), samplerState: SamplerState.PointClamp);

        Rectangle view = _camera.VisibleArea;   // only draw what the camera can see
        int x0 = Math.Max(0, view.Left / Tile), x1 = Math.Min(WorldWidth / Tile, view.Right / Tile + 1);
        int y0 = Math.Max(0, view.Top / Tile), y1 = Math.Min(WorldHeight / Tile, view.Bottom / Tile + 1);

        for (int y = y0; y < y1; y++)
        {
            for (int x = x0; x < x1; x++)
            {
                Color c = ((x + y) & 1) == 0 ? new Color(30, 36, 52) : new Color(26, 31, 46);
                sb.Draw(Core.Pixel, new Rectangle(x * Tile, y * Tile, Tile, Tile), c);
            }
        }

        foreach (var (rect, color) in _pillars)
            if (rect.Intersects(view)) sb.Draw(Core.Pixel, rect, color);

        DrawFrame(sb, new Rectangle(0, 0, WorldWidth, WorldHeight), 6, new Color(255, 205, 80));

        // A marker under the pointer, to show the screen-to-world conversion working through zoom and scaling.
        sb.Draw(Core.Pixel, new Rectangle((int)_cursorWorld.X - 10, (int)_cursorWorld.Y - 1, 20, 2), Color.White);
        sb.Draw(Core.Pixel, new Rectangle((int)_cursorWorld.X - 1, (int)_cursorWorld.Y - 10, 2, 20), Color.White);

        // The player.
        var body = new Rectangle((int)_player.X - PlayerSize / 2, (int)_player.Y - PlayerSize / 2, PlayerSize, PlayerSize);
        sb.Draw(Core.Pixel, new Rectangle(body.X - 3, body.Y - 3, body.Width + 6, body.Height + 6), Color.White);
        sb.Draw(Core.Pixel, body, new Color(231, 76, 60));

        sb.End();

        DrawHud(sb);
    }

    private static void DrawFrame(SpriteBatch sb, Rectangle r, int thickness, Color color)
    {
        sb.Draw(Core.Pixel, new Rectangle(r.X - thickness, r.Y - thickness, r.Width + thickness * 2, thickness), color);
        sb.Draw(Core.Pixel, new Rectangle(r.X - thickness, r.Bottom, r.Width + thickness * 2, thickness), color);
        sb.Draw(Core.Pixel, new Rectangle(r.X - thickness, r.Y, thickness, r.Height), color);
        sb.Draw(Core.Pixel, new Rectangle(r.Right, r.Y, thickness, r.Height), color);
    }

    private void DrawHud(SpriteBatch sb)
    {
        var actions = Core.Input.Actions;
        string Key(string action) => actions[action].FirstBinding(false)?.DisplayName ?? "-";

        string[] lines = Core.IsMobile
            ? new[] { "Stick: move    A: shake    B: zoom    II: pause" }
            : new[]
            {
                $"{Key(GameActions.MoveUp)} {Key(GameActions.MoveLeft)} {Key(GameActions.MoveDown)} {Key(GameActions.MoveRight)} or stick: move",
                $"{Key(GameActions.Primary)}: shake    {Key(GameActions.Secondary)} or wheel: zoom    {Key(GameActions.Pause)}: pause",
            };

        float scale = 0.5f * Core.Screen.Height / 720f;
        int lineHeight = (int)(_font.LineSpacing * scale);
        float y = 8f;

        sb.Begin(samplerState: SamplerState.PointClamp);
        foreach (string line in lines)
        {
            sb.DrawString(_font, line, new Vector2(11, y + 1), Color.Black * 0.7f, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            sb.DrawString(_font, line, new Vector2(10, y), Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            y += lineHeight;
        }

        string status = $"Zoom {_camera.Zoom:0.00}   Camera {(int)_camera.Position.X},{(int)_camera.Position.Y}";
        sb.DrawString(_font, status, new Vector2(10, y + 4), new Color(255, 205, 80), 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.End();
    }
}
