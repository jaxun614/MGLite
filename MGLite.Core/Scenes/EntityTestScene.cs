using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.Graphics;
using ZeEngine;
using MonoGame.Extended.Animations;
using ZeEngine.Entities;
using ZeEngine.Entities.Samples;
using ZeEngine.Graphics;
using ZeEngine.Input;
using ZeEngine.Scenes;
using NVector2 = System.Numerics.Vector2;   // the entity code uses System.Numerics; the rest of the game uses XNA's

namespace MGLite.Scenes;

/// <summary>
/// A sandbox for the entity system. Hundreds of little squares bounce around the window; each one is
/// an entity with Position, Velocity and Body components (and Lifetime, if it can expire). The
/// simulation itself lives in <see cref="EntityPlayground"/> (ZeEngine) and is unit tested; this scene
/// only feeds it input and draws what is in it.
///
/// Things to try:
///  - Click to spawn a burst. Turn on Mortal (M) first and watch them fade out and destroy themselves.
///  - Hold the right mouse button to destroy everything under the brush.
///  - The white squares are whatever the spatial hash says is under the brush. Press G to see its cells.
///  - Resize the window; the bodies are pulled back inside.
///
/// Worth reading as a template: the world is queried with <c>Each</c> to draw, and the hash answers
/// "what is near here?" without looking at every entity.
/// </summary>
public class EntityTestScene : Scene
{
    private const float TextScale = 0.5f;       // the font is big, so the HUD is drawn at half size
    private const float MinBrush = 20f;
    private const float MaxBrush = 200f;
    private const int BrushDots = 48;

    private static readonly Color[] Palette =
    {
        new Color(231, 76, 60), new Color(52, 152, 219), new Color(46, 204, 113), new Color(241, 196, 15),
        new Color(155, 89, 182), new Color(230, 126, 34), new Color(26, 188, 156), new Color(149, 165, 166),
    };

    private SpriteFont _font;
    private EntityPlayground _play;

    private readonly List<Entity> _near = new();
    private readonly HashSet<Entity> _highlighted = new();

    private float _brush = 60f;
    private bool _mortal;
    private bool _showCells;
    private bool _leaving;

    

    // ------------------------------------------------------------ Lifecycle

    public override void Initialize()
    {
        base.Initialize();   // required: this is what calls LoadContent()

        Rectangle bounds = Core.GraphicsDevice.Viewport.Bounds;
        _play = new EntityPlayground(Math.Max(1, bounds.Width), Math.Max(1, bounds.Height));
        _play.SpawnBurst(new NVector2(bounds.Width / 2f, bounds.Height / 2f), 40, mortal: false);
    }

    public override void LoadContent()
    {
        _font = Content.Load<SpriteFont>("fonts/04B_30");
    }

    // ------------------------------------------------------------ Update

    public override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        var keys = Core.Input.Keyboard;
        var mouse = Core.Input.Mouse;
        Rectangle bounds = Core.GraphicsDevice.Viewport.Bounds;

        if (!_leaving && keys.WasKeyJustPressed(Keys.Escape))
        {
            _leaving = true;
            Core.ChangeScene(new TitleScene());
            return;
        }

        // Follow the window size (it can be zero while minimized, which the playground refuses).
        if (bounds.Width > 0 && bounds.Height > 0) _play.SetBounds(bounds.Width, bounds.Height);

        if (keys.WasKeyJustPressed(Keys.C)) _play.Clear();
        if (keys.WasKeyJustPressed(Keys.M)) _mortal = !_mortal;
        if (keys.WasKeyJustPressed(Keys.G)) _showCells = !_showCells;
        if (keys.WasKeyJustPressed(Keys.Space))
            _play.SpawnBurst(new NVector2(bounds.Width / 2f, bounds.Height / 2f), 25, _mortal);

        var cursor = new NVector2(mouse.X, mouse.Y);

        if (mouse.WasButtonJustPressed(MouseButton.Left)) _play.SpawnBurst(cursor, 10, _mortal);
        if (mouse.IsButtonDown(MouseButton.Right)) _play.DestroyNear(cursor, _brush);

        // One mouse-wheel notch is usually 120.
        _brush = Math.Clamp(_brush + mouse.ScrollWheelDelta * 0.05f, MinBrush, MaxBrush);

        _play.Update(dt);

        // Ask the spatial hash what is under the brush (after the update, so it matches what is drawn).
        _near.Clear();
        _play.QueryNear(cursor, _brush, _near);
        _highlighted.Clear();
        foreach (Entity e in _near) _highlighted.Add(e);
    }

    // ------------------------------------------------------------ Draw

    public override void Draw(GameTime gameTime)
    {
        Core.GraphicsDevice.Clear(new Color(24, 26, 33));

        Rectangle bounds = Core.GraphicsDevice.Viewport.Bounds;
        SpriteBatch sb = Core.SpriteBatch;
        sb.Begin(samplerState: SamplerState.PointClamp);

        if (_showCells) DrawCells(sb, bounds);

        // Draw every body. The callback gets each component by ref, straight from the world's storage.
        EntityWorld world = _play.World;
        world.Each((Entity e, ref Position position, ref Body body) =>
        {
            int size = Math.Max(2, (int)(body.Radius * 2f));
            var rect = new Rectangle((int)(position.Value.X - body.Radius), (int)(position.Value.Y - body.Radius), size, size);

            Color color = _highlighted.Contains(e) ? Color.White : Palette[body.ColorIndex];

            // Bodies that can expire fade out over their last second.
            if (world.TryGet(e, out Lifetime life)) color *= Math.Clamp(life.Remaining, 0.15f, 1f);

            sb.Draw(Core.Pixel, rect, color);
        });



        DrawBrush(sb);
        DrawHud(sb, bounds);

        sb.End();
    }

    private void DrawCells(SpriteBatch sb, Rectangle bounds)
    {
        Color line = Color.White * 0.08f;
        int cell = (int)EntityPlayground.CellSize;

        for (int x = 0; x < bounds.Width; x += cell) sb.Draw(Core.Pixel, new Rectangle(x, 0, 1, bounds.Height), line);
        for (int y = 0; y < bounds.Height; y += cell) sb.Draw(Core.Pixel, new Rectangle(0, y, bounds.Width, 1), line);
    }

    private void DrawBrush(SpriteBatch sb)
    {
        var mouse = Core.Input.Mouse;
        Color color = mouse.IsButtonDown(MouseButton.Right) ? new Color(231, 76, 60) : Color.White * 0.7f;

        for (int i = 0; i < BrushDots; i++)
        {
            float angle = i / (float)BrushDots * MathF.Tau;
            int x = mouse.X + (int)(MathF.Cos(angle) * _brush);
            int y = mouse.Y + (int)(MathF.Sin(angle) * _brush);
            sb.Draw(Core.Pixel, new Rectangle(x - 1, y - 1, 3, 3), color);
        }
    }

    private void DrawHud(SpriteBatch sb, Rectangle bounds)
    {
        string[] lines =
        {
            $"Entities: {_play.Count}    Under brush: {_near.Count}    Brush: {(int)_brush}    Mortal: {(_mortal ? "on" : "off")}",
            "Left click: spawn    Right click: destroy    Wheel: brush size",
            "Space: burst    M: mortal    G: grid    C: clear    Esc: back",
        };

        int lineHeight = (int)(_font.LineSpacing * TextScale);
        float y = 8f;

        foreach (string text in lines)
        {
            // A dark copy underneath keeps the text readable over the bodies.
            sb.DrawString(_font, text, new Vector2(9f, y + 1f), Color.Black, 0f, Vector2.Zero, TextScale, SpriteEffects.None, 0f);
            sb.DrawString(_font, text, new Vector2(8f, y), Color.White, 0f, Vector2.Zero, TextScale, SpriteEffects.None, 0f);
            y += lineHeight + 2;
        }
    }
}
