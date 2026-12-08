using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ZeEngine;
using ZeEngine.Scenes;
using ZeEngine.UI;

namespace MGLite.Scenes;

public class TitleScene : Scene
{
    private float _time;
    private SpriteFont _font;
    private Menu _menu;
    private bool _leaving;

    public override void Initialize()
    {
        base.Initialize();   // required: this is what calls LoadContent()

        // The menu works with keyboard, gamepad, mouse and touch. Replace these rows with your own.
        _menu = new Menu { Font = _font };
        _menu.Items.Add(new MenuButton("Camera demo", () => GoTo(new CameraDemoScene())));
        _menu.Items.Add(new MenuButton("Entity test", () => GoTo(new EntityTestScene())));
        _menu.Items.Add(new MenuButton("Network test", () => GoTo(new NetworkTestScene())));
        _menu.Items.Add(new MenuButton("Achievements", () => Core.PushScene(new AchievementsScene())));
        _menu.Items.Add(new MenuButton("Options", () => GoTo(new OptionsScene())));
        _menu.Items.Add(new MenuButton("AI test", () => GoTo(new AiTestScene())));
        _menu.Items.Add(new MenuButton("Lighting test", () => GoTo(new LightingTestScene())));

        // Phones have no "quit": the player leaves with the home gesture (and iOS forbids apps from quitting).
        if (!Core.IsMobile)
            _menu.Items.Add(new MenuButton("Quit", () => { _leaving = true; Core.Instance.Exit(); }));

        _menu.SelectFirst();
    }

    public override void LoadContent()
    {
        // Scene-specific assets go through the scene's own `Content`,
        // which is unloaded automatically when the scene is disposed.
        // Example: _texture = Content.Load<Texture2D>("images/player");
        _font = Content.Load<SpriteFont>("fonts/04B_30");
    }

    private void GoTo(Scene next)
    {
        if (_leaving) return;
        _leaving = true;
        Core.ChangeScene(next);
    }

    public override void Update(GameTime gameTime)
    {
        _time += (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Shortcuts for the demos.
        var keys = Core.Input.Keyboard;
        if (keys.WasKeyJustPressed(Keys.C)) GoTo(new CameraDemoScene());
        if (keys.WasKeyJustPressed(Keys.N)) GoTo(new NetworkTestScene());
        if (keys.WasKeyJustPressed(Keys.E)) GoTo(new EntityTestScene());
        if (keys.WasKeyJustPressed(Keys.O)) GoTo(new OptionsScene());
        if (keys.WasKeyJustPressed(Keys.A)) GoTo(new AiTestScene());
        if (keys.WasKeyJustPressed(Keys.L)) GoTo(new LightingTestScene());

        float ui = Core.Screen.Height / 720f;
        Rectangle bounds = Core.Screen.Bounds;

        int rowHeight = (int)MathF.Round(_font.LineSpacing * 0.7f * ui * 1.7f);
        int width = (int)(360 * ui);
        int height = rowHeight * _menu.Items.Count;
        _menu.TextScale = 0.7f * ui;
        _menu.RowHeight = rowHeight;
        _menu.Padding = (int)(14 * ui);
        _menu.Bounds = new Rectangle((bounds.Width - width) / 2, (int)(bounds.Height * 0.52f), width, height);

        _menu.Update(gameTime);
    }

    public override void Draw(GameTime gameTime)
    {
        // Core.Draw does not clear, so the scene must.
        Core.GraphicsDevice.Clear(Color.CornflowerBlue);

        // Bobbing square, drawn with the engine's 1x1 pixel texture.
        Rectangle bounds = Core.Screen.Bounds;
        float ui = bounds.Height / 720f;
        float y = bounds.Height * 0.28f + MathF.Sin(_time * 2f) * 24f * ui;
        int size = (int)(80 * ui);
        var rect = new Rectangle(bounds.Width / 2 - size / 2, (int)y - size / 2, size, size);

        Core.SpriteBatch.Begin(samplerState: SamplerState.PointClamp);
        Core.SpriteBatch.Draw(Core.Pixel, rect, Color.White);

        string hint = Core.IsMobile ? "Tap an option" : "Up/Down + Enter, or click";
        float hintScale = 0.5f * ui;
        Vector2 hintSize = _font.MeasureString(hint) * hintScale;
        Core.SpriteBatch.DrawString(_font, hint,
            new Vector2((int)(bounds.Width / 2f - hintSize.X / 2f), bounds.Height - hintSize.Y - 24 * ui),
            Color.White, 0f, Vector2.Zero, hintScale, SpriteEffects.None, 0f);
        Core.SpriteBatch.End();

        _menu.Draw(Core.SpriteBatch);
    }
}
