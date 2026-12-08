using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ZeEngine;
using ZeEngine.Scenes;
using ZeEngine.UI;

namespace MGLite.Scenes;

/// <summary>
/// A pause menu that floats over the game. It shows how the scene stack works: push it with
/// <c>Core.PushScene(new PauseScene())</c>, and it takes itself off again with <c>Core.PopScene()</c>.
/// The scene underneath stops updating (<see cref="Scene.PausesScenesBelow"/>) but is still drawn
/// (<see cref="IsTransparent"/>).
/// </summary>
public class PauseScene : Scene
{
    private SpriteFont _font;
    private Menu _menu;
    private bool _closing;

    public override bool IsTransparent => true;

    public override void LoadContent()
    {
        _font = Content.Load<SpriteFont>("fonts/04B_30");
    }

    public override void Initialize()
    {
        base.Initialize();

        _menu = new Menu { Font = _font };
        _menu.Items.Add(new MenuButton("Resume", Resume));
        _menu.Items.Add(new MenuButton("Achievements", () => Core.PushScene(new AchievementsScene())));
        _menu.Items.Add(new MenuButton("Options", () => Core.PushScene(new OptionsScene(overlay: true))));
        _menu.Items.Add(new MenuButton("Quit to title", QuitToTitle));
        _menu.Cancelled += Resume;
        _menu.SelectFirst();
    }

    private void Resume()
    {
        if (_closing) return;
        _closing = true;
        Core.PopScene();
    }

    private void QuitToTitle()
    {
        if (_closing) return;
        _closing = true;
        Core.ChangeScene(new TitleScene());
    }

    private float Ui => Core.Screen.Height / 720f;

    private void Layout(out Rectangle panel, out Rectangle menuBounds)
    {
        float ui = Ui;
        int rowHeight = (int)MathF.Round(_font.LineSpacing * 0.7f * ui * 1.7f);
        int width = (int)(420 * ui);
        int height = (int)(110 * ui) + rowHeight * _menu.Items.Count;

        panel = new Rectangle((Core.Screen.Width - width) / 2, (Core.Screen.Height - height) / 2, width, height);
        menuBounds = new Rectangle(panel.X + (int)(20 * ui), panel.Y + (int)(80 * ui), panel.Width - (int)(40 * ui), rowHeight * _menu.Items.Count);

        _menu.TextScale = 0.7f * ui;
        _menu.RowHeight = rowHeight;
        _menu.Padding = (int)(14 * ui);
        _menu.Bounds = menuBounds;
    }

    public override void Update(GameTime gameTime)
    {
        if (_closing) return;

        Layout(out _, out _);
        _menu.Update(gameTime);

        // The Pause key (or button) also closes the menu, so the same press that opened it can close it.
        if (Core.Input.Actions.WasPressed(GameActions.Pause)) Resume();
    }

    public override void Draw(GameTime gameTime)
    {
        Layout(out Rectangle panel, out _);
        SpriteBatch sb = Core.SpriteBatch;
        float ui = Ui;

        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.Draw(Core.Pixel, Core.Screen.Bounds, Color.Black * 0.55f);
        Core.PanelSlice.Draw(sb, panel, Color.White, Math.Max(1, (int)MathF.Round(ui * 3f)));

        const string title = "Paused";
        float scale = 0.9f * ui;
        Vector2 size = _font.MeasureString(title) * scale;
        sb.DrawString(_font, title, new Vector2(MathF.Round(panel.Center.X - size.X / 2f), MathF.Round(panel.Y + 28 * ui)),
            Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.End();

        _menu.Draw(sb);
    }
}
