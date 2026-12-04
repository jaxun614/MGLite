using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ZeEngine;
using ZeEngine.Scenes;
using ZeEngine.UI;

namespace MGLite.Scenes;

/// <summary>
/// The options screen: Graphics, Audio, Controls and Gameplay tabs. Changes apply immediately and are saved
/// when each change is finished. Add your own settings by adding a property to GameOptions and a row here.
///
/// Open it as the whole screen with <c>Core.ChangeScene(new OptionsScene())</c>, or over another scene (the pause
/// menu) with <c>Core.PushScene(new OptionsScene(overlay: true))</c>.
/// </summary>
public class OptionsScene : Scene
{
    private static readonly string[] TabNames = { "Graphics", "Audio", "Controls", "Gameplay" };

    private readonly bool _overlay;
    private readonly Menu[] _menus = new Menu[TabNames.Length];
    private readonly Rectangle[] _tabRects = new Rectangle[TabNames.Length];
    private SpriteFont _font;
    private int _tab;
    private bool _leaving;
    private bool _bindGamepad;     // the Controls tab is editing gamepad (true) or keyboard/mouse (false) bindings

    private static GameOptions O => OptionsService.Instance.Current;
    private static OptionsService Service => OptionsService.Instance;

    public OptionsScene(bool overlay = false) => _overlay = overlay;

    /// <summary>As an overlay the scene underneath stays visible (dimmed) behind the panel.</summary>
    public override bool IsTransparent => _overlay;

    public override void LoadContent()
    {
        _font = Content.Load<SpriteFont>("fonts/04B_30");
    }

    public override void Initialize()
    {
        base.Initialize();   // calls LoadContent

        _menus[0] = BuildGraphics();
        _menus[1] = BuildAudio();
        _menus[2] = BuildControls();
        _menus[3] = BuildGameplay();

        foreach (var menu in _menus)
        {
            menu.Font = _font;
            menu.Changed += Service.Notify;       // apply right away so the player sees/hears the effect
            menu.Committed += Service.Save;       // write to disk once the change is finished
            menu.Cancelled += Leave;
        }

        Layout();
        foreach (var menu in _menus) menu.SelectFirst();
    }

    // ------------------------------------------------------------ Tabs

    private Menu BuildGraphics()
    {
        var m = new Menu();
        bool desktop = !Core.IsMobile;

        m.Items.Add(new MenuHeader("Display"));
        m.Items.Add(new MenuChoice<WindowMode>("Window mode",
            new[] { WindowMode.Windowed, WindowMode.Borderless, WindowMode.Fullscreen },
            () => O.WindowMode, v => O.WindowMode = v,
            v => v.ToString()) { IsVisible = () => desktop });

        List<Point> sizes = desktop ? OptionsApplier.GetResolutionChoices() : new List<Point>();
        m.Items.Add(new MenuChoice<Point>("Resolution", sizes,
            () => new Point(O.ResolutionWidth, O.ResolutionHeight),
            v => { O.ResolutionWidth = v.X; O.ResolutionHeight = v.Y; },
            v => $"{v.X} x {v.Y}")
        {
            IsVisible = () => desktop,
            IsEnabled = () => O.WindowMode != WindowMode.Borderless,   // borderless always matches the desktop
        });

        m.Items.Add(new MenuToggle("Pixel-perfect scaling", () => O.IntegerScaling, v => O.IntegerScaling = v)
        {
            IsVisible = () => Core.Screen.IsEnabled,
        });

        m.Items.Add(new MenuHeader("Performance"));
        m.Items.Add(new MenuToggle("VSync", () => O.VSync, v => O.VSync = v));
        m.Items.Add(new MenuChoice<int>("Frame rate limit", new[] { 30, 60, 120, 144, 240, 0 },
            () => O.FrameRateCap, v => O.FrameRateCap = v,
            v => v == 0 ? "Unlimited" : $"{v} FPS"));
        m.Items.Add(new MenuToggle("Show FPS", () => O.ShowFps, v => O.ShowFps = v));

        AddFooter(m);
        return m;
    }

    private Menu BuildAudio()
    {
        var m = new Menu();

        m.Items.Add(new MenuHeader("Volume"));
        m.Items.Add(new MenuSlider("Master", 0f, 1f, 0.05f, () => O.MasterVolume, v => O.MasterVolume = v, Percent));
        m.Items.Add(new MenuSlider("Music", 0f, 1f, 0.05f, () => O.MusicVolume, v => O.MusicVolume = v, Percent));
        m.Items.Add(new MenuSlider("Sound effects", 0f, 1f, 0.05f, () => O.SfxVolume, v => O.SfxVolume = v, Percent));

        m.Items.Add(new MenuHeader("Behavior"));
        m.Items.Add(new MenuToggle("Mute when unfocused", () => O.MuteOnFocusLost, v => O.MuteOnFocusLost = v));

        AddFooter(m);
        return m;
    }

    private Menu BuildControls()
    {
        var m = new Menu();
        bool desktop = !Core.IsMobile;
        Func<bool> touchRelevant = () => Core.IsMobile || Core.Input.Touch.IsAvailable || Core.Input.Touch.EmulateWithMouse;

        m.Items.Add(new MenuHeader("General") );
        m.Items.Add(new MenuSlider("Mouse sensitivity", 0.25f, 3f, 0.05f, () => O.MouseSensitivity, v => O.MouseSensitivity = v,
            v => v.ToString("0.00")) { IsVisible = () => desktop });
        m.Items.Add(new MenuToggle("Invert Y axis", () => O.InvertY, v => O.InvertY = v) { IsVisible = () => desktop });
        m.Items.Add(new MenuToggle("Controller vibration", () => O.ControllerVibration, v => O.ControllerVibration = v));
        m.Items.Add(new MenuSlider("Stick deadzone", 0f, 0.5f, 0.05f, () => O.GamepadDeadzone, v => O.GamepadDeadzone = v,
            v => v.ToString("0.00")));

        m.Items.Add(new MenuHeader("Touch controls") { IsVisible = touchRelevant });
        m.Items.Add(new MenuToggle("Show on-screen controls", () => O.ShowTouchControls, v => O.ShowTouchControls = v) { IsVisible = touchRelevant });
        m.Items.Add(new MenuSlider("Opacity", 0.1f, 1f, 0.05f, () => O.TouchControlsOpacity, v => O.TouchControlsOpacity = v, Percent)
        { IsVisible = touchRelevant, IsEnabled = () => O.ShowTouchControls });
        m.Items.Add(new MenuSlider("Size", 0.5f, 2f, 0.1f, () => O.TouchControlsScale, v => O.TouchControlsScale = v, Percent)
        { IsVisible = touchRelevant, IsEnabled = () => O.ShowTouchControls });

        m.Items.Add(new MenuHeader("Key bindings"));
        m.Items.Add(new MenuChoice<bool>("Edit bindings for", new[] { false, true },
            () => _bindGamepad, v => _bindGamepad = v,
            v => v ? "Gamepad" : "Keyboard & mouse"));

        foreach (var action in Core.Input.Actions.Actions)
        {
            if (!action.Rebindable) continue;
            m.Items.Add(new MenuKeyBind(action.DisplayName, action.Name, () => _bindGamepad));
        }

        m.Items.Add(new MenuButton("Reset key bindings", () =>
        {
            Core.Input.Actions.ResetToDefaults();
            Service.CaptureBindings();
            Service.Notify();
            Service.Save();
        }));

        AddFooter(m);
        return m;
    }

    private Menu BuildGameplay()
    {
        var m = new Menu();

        m.Items.Add(new MenuHeader("World"));
        m.Items.Add(new MenuChoice<Difficulty>("Difficulty",
            new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard },
            () => O.Difficulty, v => O.Difficulty = v, v => v.ToString()));
        m.Items.Add(new MenuSlider("Game speed", 0.5f, 2f, 0.1f, () => O.PlayRate, v => O.PlayRate = v, v => $"x{v:0.0}"));

        m.Items.Add(new MenuHeader("Player"));
        m.Items.Add(new MenuToggle("Auto pickup", () => O.AutoPickup, v => O.AutoPickup = v));
        m.Items.Add(new MenuToggle("Auto jump", () => O.AutoJump, v => O.AutoJump = v));

        m.Items.Add(new MenuHeader("Visual"));
        m.Items.Add(new MenuToggle("Screen shake", () => O.ScreenShake, v => O.ScreenShake = v));
        m.Items.Add(new MenuSlider("Shake intensity", 0f, 2f, 0.1f, () => O.ScreenShakeIntensity, v => O.ScreenShakeIntensity = v, Percent)
        { IsEnabled = () => O.ScreenShake });
        m.Items.Add(new MenuToggle("Damage numbers", () => O.ShowDamageNumbers, v => O.ShowDamageNumbers = v));
        m.Items.Add(new MenuToggle("Show hitboxes", () => O.ShowHitBoxes, v => O.ShowHitBoxes = v));
        m.Items.Add(new MenuToggle("Entity shadows", () => O.ShowEntityShadow, v => O.ShowEntityShadow = v));

        m.Items.Add(new MenuHeader("Accessibility"));
        m.Items.Add(new MenuToggle("Subtitles", () => O.Subtitles, v => O.Subtitles = v));

        AddFooter(m);
        return m;
    }

    // Every tab ends with the same two buttons, so there is always a tappable way out.
    private void AddFooter(Menu m)
    {
        m.Items.Add(new MenuHeader(""));
        m.Items.Add(new MenuButton("Reset all options", ResetAll));
        m.Items.Add(new MenuButton("Back", Leave));
    }

    private static string Percent(float v) => $"{v * 100:0}%";

    private void ResetAll()
    {
        // Keep the window as it is; the player wouldn't expect "reset" to resize their window.
        var old = O;
        Service.Apply(new GameOptions
        {
            ResolutionWidth = old.ResolutionWidth,
            ResolutionHeight = old.ResolutionHeight,
            WindowMode = old.WindowMode,
        });
    }

    private void Leave()
    {
        if (_leaving) return;
        _leaving = true;

        Service.Save();

        if (Core.SceneCount > 1) Core.PopScene();
        else Core.ChangeScene(new TitleScene());
    }

    // ------------------------------------------------------------ Layout

    private float Ui => Core.Screen.Height / 720f;

    private Rectangle _panel;
    private Vector2 _titlePosition;
    private float _titleScale;
    private float _tabScale;
    private Vector2 _hintPosition;
    private float _hintScale;

    private void Layout()
    {
        float ui = Ui;
        int w = Core.Screen.Width;
        int h = Core.Screen.Height;

        int panelWidth = (int)MathF.Min(w - 24, 900 * ui);
        int panelHeight = (int)MathF.Min(h - 24, 640 * ui);
        _panel = new Rectangle((w - panelWidth) / 2, (h - panelHeight) / 2, panelWidth, panelHeight);

        _titleScale = 0.9f * ui;
        _tabScale = 0.6f * ui;
        _hintScale = 0.45f * ui;
        _titlePosition = new Vector2(_panel.X + 28 * ui, _panel.Y + 22 * ui);

        // Tabs share the panel width.
        int tabTop = _panel.Y + (int)(78 * ui);
        int tabHeight = (int)(40 * ui);
        int tabWidth = (_panel.Width - (int)(48 * ui)) / TabNames.Length;
        for (int i = 0; i < TabNames.Length; i++)
            _tabRects[i] = new Rectangle(_panel.X + (int)(24 * ui) + i * tabWidth, tabTop, tabWidth, tabHeight);

        int menuTop = tabTop + tabHeight + (int)(14 * ui);
        int hintHeight = (int)(40 * ui);
        var bounds = new Rectangle(
            _panel.X + (int)(24 * ui), menuTop,
            _panel.Width - (int)(48 * ui), _panel.Bottom - menuTop - hintHeight - (int)(10 * ui));

        foreach (var menu in _menus)
        {
            menu.Bounds = bounds;
            menu.TextScale = 0.6f * ui;
            menu.Padding = (int)(14 * ui);
        }

        _hintPosition = new Vector2(_panel.X + 28 * ui, _panel.Bottom - hintHeight + 6 * ui);
    }

    // ------------------------------------------------------------ Update / Draw

    public override void Update(GameTime gameTime)
    {
        if (_leaving) return;

        // The virtual size can change (a different window shape with a stretched screen, or a rotated phone).
        Layout();

        var menu = _menus[_tab];

        if (!menu.IsCapturing)
        {
            int change = 0;
            var keys = Core.Input.Keyboard;
            if (keys.WasKeyJustPressed(Keys.Q)) change--;
            if (keys.WasKeyJustPressed(Keys.E)) change++;
            foreach (var pad in Core.Input.GamePads)
            {
                if (pad.WasButtonJustPressed(Buttons.LeftShoulder)) change--;
                if (pad.WasButtonJustPressed(Buttons.RightShoulder)) change++;
            }

            var pointer = Core.Input.Pointer;
            if (pointer.WasPressed)
            {
                Point p = pointer.VirtualPosition.ToPoint();
                for (int i = 0; i < _tabRects.Length; i++)
                    if (_tabRects[i].Contains(p)) { SelectTab(i); menu = _menus[_tab]; break; }
            }

            if (change != 0) SelectTab((_tab + change + TabNames.Length) % TabNames.Length);
            menu = _menus[_tab];
        }

        menu.Update(gameTime);
    }

    private void SelectTab(int index)
    {
        if (index == _tab) return;
        _tab = index;
        _menus[_tab].SelectFirst();
    }

    public override void Draw(GameTime gameTime)
    {
        SpriteBatch sb = Core.SpriteBatch;
        Rectangle screen = Core.Screen.Bounds;

        if (_overlay)
        {
            // The scene underneath is already drawn; darken it so the panel stands out.
            sb.Begin();
            sb.Draw(Core.Pixel, screen, Color.Black * 0.65f);
            sb.End();
        }
        else
        {
            Core.GraphicsDevice.Clear(new Color(24, 28, 40));
        }

        int panelScale = Math.Max(1, (int)MathF.Round(Ui * 3f));
        sb.Begin(samplerState: SamplerState.PointClamp);
        Core.PanelSlice.Draw(sb, _panel, Color.White, panelScale);

        DrawText(sb, "Options", _titlePosition, _titleScale, Color.White);

        for (int i = 0; i < TabNames.Length; i++)
        {
            bool active = i == _tab;
            Rectangle r = _tabRects[i];

            if (active) sb.Draw(Core.Pixel, r, new Color(255, 255, 255, 24));
            sb.Draw(Core.Pixel, new Rectangle(r.X, r.Bottom - 3, r.Width, 3), active ? new Color(255, 205, 80) : new Color(255, 255, 255, 40));

            Vector2 size = _font.MeasureString(TabNames[i]) * _tabScale;
            DrawText(sb, TabNames[i], new Vector2(r.Center.X - size.X / 2f, r.Center.Y - size.Y / 2f), _tabScale,
                active ? new Color(255, 205, 80) : new Color(200, 210, 230));
        }

        string hint = Core.IsMobile ? "Tap a tab or a row" : "Q / E: change tab     Esc: back";
        DrawText(sb, hint, _hintPosition, _hintScale, new Color(150, 160, 180));
        sb.End();

        // The menu manages its own SpriteBatch so it can clip long lists.
        _menus[_tab].Draw(sb);
    }

    private void DrawText(SpriteBatch sb, string text, Vector2 position, float scale, Color color)
    {
        sb.DrawString(_font, text, new Vector2(MathF.Round(position.X), MathF.Round(position.Y)),
            color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }
}
