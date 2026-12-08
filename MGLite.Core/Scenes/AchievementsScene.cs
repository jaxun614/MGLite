using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ZeEngine;
using ZeEngine.Achievements;
using ZeEngine.Input;
using ZeEngine.Scenes;

namespace MGLite.Scenes;

/// <summary>
/// The list of achievements, floating over whatever is underneath. Open it with
/// <c>Core.PushScene(new AchievementsScene())</c>. Up/Down or the mouse wheel scroll, Escape closes it.
/// Hidden achievements show as "???" until they are earned.
/// </summary>
public class AchievementsScene : Scene
{
    private SpriteFont _font;
    private int _scroll;       // index of the first row shown
    private bool _closing;

    public override bool IsTransparent => true;

    public override void LoadContent()
    {
        _font = Content.Load<SpriteFont>("fonts/04B_30");
    }

    private float Ui => Core.Screen.Height / 720f;

    private void Layout(out Rectangle panel, out Rectangle list, out int rowHeight, out int visibleRows)
    {
        float ui = Ui;
        int width = Math.Min((int)(720 * ui), Core.Screen.Width - (int)(40 * ui));
        int height = Math.Min((int)(580 * ui), Core.Screen.Height - (int)(40 * ui));
        panel = new Rectangle((Core.Screen.Width - width) / 2, (Core.Screen.Height - height) / 2, width, height);

        int top = (int)(86 * ui);
        int bottom = (int)(44 * ui);
        list = new Rectangle(panel.X + (int)(24 * ui), panel.Y + top, panel.Width - (int)(48 * ui), panel.Height - top - bottom);

        rowHeight = (int)(78 * ui);
        visibleRows = Math.Max(1, list.Height / rowHeight);
    }

    public override void Update(GameTime gameTime)
    {
        if (_closing) return;

        var actions = Core.Input.Actions;
        if (actions.WasPressed(UiActions.Cancel) || actions.WasPressed(GameActions.Pause))
        {
            _closing = true;
            Core.PopScene();
            return;
        }

        Layout(out _, out _, out _, out int visibleRows);
        int count = Core.Achievements.Definitions.Count;
        int maxScroll = Math.Max(0, count - visibleRows);

        if (actions.WasPressed(UiActions.Down)) _scroll++;
        if (actions.WasPressed(UiActions.Up)) _scroll--;
        _scroll -= Math.Sign(Core.Input.Mouse.ScrollWheelDelta);

#if DEBUG
        // Sample progress without playing: first_light, marathon and shadow_play earned, light_show 4/10, ...
        // (Data/achievements.save.mock.json). Replaces what is saved, so only in debug builds.
        if (Core.Input.Keyboard.WasKeyJustPressed(Microsoft.Xna.Framework.Input.Keys.M))
        {
            int imported = Core.Achievements.ImportState(Core.ReadContentText("data/achievements.save.mock.json"));
            Console.WriteLine($"Achievements: loaded sample progress for {imported} entries");
        }
#endif
        _scroll = Math.Clamp(_scroll, 0, maxScroll);
    }

    public override void Draw(GameTime gameTime)
    {
        Layout(out Rectangle panel, out Rectangle list, out int rowHeight, out int visibleRows);
        SpriteBatch sb = Core.SpriteBatch;
        float ui = Ui;
        var service = Core.Achievements;
        var defs = service.Definitions;

        sb.Begin(samplerState: SamplerState.PointClamp);
        sb.Draw(Core.Pixel, Core.Screen.Bounds, Color.Black * 0.6f);
        Core.PanelSlice.Draw(sb, panel, Color.White, Math.Max(1, (int)MathF.Round(ui * 3f)));

        string title = $"Achievements  {service.UnlockedCount}/{defs.Count}";
        float titleScale = 0.8f * ui;
        Vector2 titleSize = _font.MeasureString(title) * titleScale;
        sb.DrawString(_font, title, new Vector2(MathF.Round(panel.Center.X - titleSize.X / 2f), MathF.Round(panel.Y + 26 * ui)),
            Color.White, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);

        if (defs.Count == 0)
        {
            DrawFit(sb, "No achievements are defined.", new Vector2(list.X, list.Y + 10 * ui), Color.White, 0.5f * ui, list.Width);
            float lineY = list.Y + 44 * ui;
            foreach (string line in MGLiteGame.AchievementsLoadReport.Split('\n'))
            {
                DrawFit(sb, line, new Vector2(list.X, lineY), Color.Gray, 0.32f * ui, list.Width);
                lineY += 22 * ui;
            }
        }

        var gold = new Color(255, 200, 60);
        int last = Math.Min(defs.Count, _scroll + visibleRows);
        for (int i = _scroll; i < last; i++)
        {
            AchievementDef def = defs[i];
            bool done = service.IsUnlocked(def.Id);
            bool secret = def.Hidden && !done;

            int y = list.Y + (i - _scroll) * rowHeight;
            var row = new Rectangle(list.X, y, list.Width, rowHeight - (int)(6 * ui));
            sb.Draw(Core.Pixel, row, (done ? new Color(60, 50, 20) : new Color(24, 24, 32)) * 0.85f);

            int badgeSize = row.Height - (int)(16 * ui);
            var badge = new Rectangle(row.X + (int)(8 * ui), row.Y + (row.Height - badgeSize) / 2, badgeSize, badgeSize);
            sb.Draw(Core.Pixel, badge, done ? gold : new Color(70, 70, 80));
            sb.Draw(Core.Pixel, new Rectangle(badge.X + badge.Width / 4, badge.Y + badge.Height / 4, badge.Width / 2, badge.Height / 2),
                done ? new Color(60, 50, 20) : new Color(40, 40, 48));

            float textX = badge.Right + 12 * ui;
            float textWidth = row.Right - 10 * ui - textX;

            DrawFit(sb, secret ? "???" : def.Title, new Vector2(textX, row.Y + 6 * ui), done ? Color.White : new Color(180, 180, 190), 0.5f * ui, textWidth);
            DrawFit(sb, secret ? "Hidden achievement" : def.Description, new Vector2(textX, row.Y + 28 * ui), new Color(160, 160, 172), 0.34f * ui, textWidth);

            if (done)
            {
                DateTime? when = service.GetUnlockedUtc(def.Id);
                string text = when != null ? $"Unlocked {when.Value.ToLocalTime():yyyy-MM-dd}" : "Unlocked";
                DrawFit(sb, text, new Vector2(textX, row.Y + 46 * ui), gold, 0.3f * ui, textWidth);
            }
            else if (def.HasProgress)
            {
                int progress = service.GetProgress(def.Id);
                var bar = new Rectangle((int)textX, (int)(row.Y + 48 * ui), (int)(textWidth * 0.6f), Math.Max(2, (int)(8 * ui)));
                sb.Draw(Core.Pixel, bar, new Color(50, 50, 60));
                sb.Draw(Core.Pixel, new Rectangle(bar.X, bar.Y, (int)(bar.Width * progress / (float)def.Goal), bar.Height), gold);
                DrawFit(sb, $"{progress}/{def.Goal}", new Vector2(bar.Right + 10 * ui, row.Y + 44 * ui), Color.White, 0.32f * ui, textWidth * 0.35f);
            }
        }

        // A thin scroll bar when there is more than fits.
        if (defs.Count > visibleRows)
        {
            int track = list.Height;
            int thumb = Math.Max((int)(20 * ui), track * visibleRows / defs.Count);
            int thumbY = list.Y + (track - thumb) * _scroll / Math.Max(1, defs.Count - visibleRows);
            sb.Draw(Core.Pixel, new Rectangle(panel.Right - (int)(14 * ui), list.Y, Math.Max(2, (int)(4 * ui)), track), new Color(50, 50, 60));
            sb.Draw(Core.Pixel, new Rectangle(panel.Right - (int)(14 * ui), thumbY, Math.Max(2, (int)(4 * ui)), thumb), gold);
        }

#if DEBUG
        const string hint = "Up / Down or wheel: scroll     M: load sample progress     Esc: close";
#else
        const string hint = "Up / Down or wheel: scroll     Esc: close";
#endif
        DrawFit(sb, hint, new Vector2(list.X, panel.Bottom - 34 * ui), Color.Gray, 0.3f * ui, list.Width);
        sb.End();
    }

    // Draws text at the given scale, or smaller when it would not fit the width.
    private void DrawFit(SpriteBatch sb, string text, Vector2 position, Color color, float scale, float maxWidth)
    {
        if (string.IsNullOrEmpty(text)) return;

        float width = _font.MeasureString(text).X * scale;
        if (width > maxWidth) scale *= maxWidth / width;

        position = new Vector2(MathF.Round(position.X), MathF.Round(position.Y));
        sb.DrawString(_font, text, position + new Vector2(1, 1), Color.Black * 0.6f, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.DrawString(_font, text, position, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }
}
