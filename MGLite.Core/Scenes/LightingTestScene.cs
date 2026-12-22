using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ZeEngine;
using ZeEngine.Achievements;
using ZeEngine.Graphics;
using ZeEngine.Scenes;

namespace MGLite.Scenes;

/// <summary>
/// A playground for the 2D lighting: round and cone-shaped lights, flickering and pulsing, colored
/// ambient light, shadows from boxes and polygons (one of them spinning), normal-mapped surfaces that
/// catch the light, and a scrolling, zooming camera that the lighting follows.
///
/// Every texture is generated in code (see the bottom of the file), so there are no art assets to load.
/// The code is meant to be copied from: the lighting setup is in <see cref="BuildLights"/> and the
/// frame is in <see cref="Draw"/>.
/// </summary>
public class LightingTestScene : Scene
{
    private const int Tile = 64;
    private const int WorldWidth = Tile * 30;
    private const int WorldHeight = Tile * 20;
    private const float PlayerSpeed = 230f;
    private const float PlayerRadius = 11f;
    private const float CrateSize = 56f;
    private const float OrbSize = 52f;
    private const int MaxPlacedLights = 24;

    // Ambient presets. Press N to move between them; the scene fades from one to the next.
    private static readonly (string Name, Color Color, float Intensity)[] AmbientPresets =
    {
        ("Dusk", new Color(255, 150, 95), 0.40f),
        ("Night", new Color(80, 100, 190), 0.32f),
        ("Day", new Color(255, 250, 235), 0.90f),
        ("Pitch black", Color.White, 0.00f),
    };

    // ------------------------------------------------------------ State

    public override bool UsesTouchControls => true;

    private SpriteFont _font;
    private Camera2D _camera;
    private LightingSystem _lighting;

    private Texture2D _floor, _floorNormal;
    private Texture2D _crate, _crateNormal;
    private Texture2D _orb, _orbNormal;

    private readonly List<Vector2> _crates = new();
    private readonly List<Vector2> _orbs = new();
    private readonly List<Rectangle> _walls = new();
    private readonly List<PointLight> _placedLights = new();

    private ShadowCaster _spinner;
    private Vector2 _spinnerCenter = new(1300, 760);
    private float _spinnerAngle;

    private PointLight _playerTorch, _cursorLight, _orbiter;
    private SpotLight _flashlight, _searchlight;
    private Vector2 _searchlightBase;

    private Vector2 _player = new(960, 700);
    private Vector2 _cursorWorld;
    private float _targetZoom = 1f;
    private float _time;
    private float _nextHue = 0.05f;

    private int _ambientIndex;
    private Color _ambientColor;
    private float _ambientIntensity;

    private bool _showBuffers;

    // Set when Initialize throws (for example on a phone whose GPU lacks something the lighting needs). The scene
    // then shows the message instead of closing the app.
    private string _initError;

    // Shadow looks. Press Y to move between them.
    private static readonly (string Name, float Intensity, float Fade)[] ShadowLooks =
    {
        ("Solid", 1.00f, 0.0f),
        ("Fading", 1.00f, 0.6f),
        ("Light", 0.55f, 0.0f),
    };
    private int _shadowLook;

    // ------------------------------------------------------------ Setup

    public override void LoadContent()
    {
        _font = Content.Load<SpriteFont>("fonts/04B_30");

        // Textures made in code: the color texture and its normal map side by side.
        (_floor, _floorNormal) = LightingTestTextures.CreateFloorTile();
        (_crate, _crateNormal) = LightingTestTextures.CreateCrate();
        (_orb, _orbNormal) = LightingTestTextures.CreateOrb();
    }

    public override void Initialize()
    {
        try
        {
            InitializeLighting();
        }
        catch (Exception ex)
        {
            _initError = ex.ToString();
            Console.WriteLine("[LightingTest] Initialize failed: " + _initError);
        }
    }

    private void InitializeLighting()
    {
        Console.WriteLine("[LightingTest] Initialize: start");
        base.Initialize();   // calls LoadContent
        Console.WriteLine("[LightingTest] Initialize: content loaded");
        // The achievements used here (first_light, light_show, shadow_play) are defined in Data/achievements.json.

        _camera = new Camera2D { WorldBounds = new Rectangle(0, 0, WorldWidth, WorldHeight) };
        _camera.SnapTo(_player);

        // The lighting system owns the renderer's three buffers, so it is disposed with the scene.
        _lighting = new LightingSystem();
        Console.WriteLine("[LightingTest] Initialize: lighting system created (multiple render targets: "
            + _lighting.Renderer.UseMultipleRenderTargets + ")");

        BuildLights();
        BuildWorld();

        _ambientColor = AmbientPresets[_ambientIndex].Color;
        _ambientIntensity = AmbientPresets[_ambientIndex].Intensity;
        Console.WriteLine("[LightingTest] Initialize: done");
    }

    private void BuildLights()
    {
        // A torch that goes with the player. It flickers.
        _playerTorch = new PointLight
        {
            Radius = 320,
            Color = new Color(255, 170, 90),
            Animation = new LightFlicker(amount: 0.25f, speed: 10f, seed: 1)
        };

        // A flashlight: a cone that points at the cursor.
        _flashlight = new SpotLight
        {
            Radius = 560,
            Color = new Color(230, 238, 255),
            Intensity = 1.1f,
            ConeAngle = 0.9f,
            Softness = 0.35f
        };

        // A light on the cursor, so every shape and shadow can be inspected.
        _cursorLight = new PointLight { Radius = 260, Color = new Color(120, 180, 255) };

        // A slowly sweeping searchlight in the lower left.
        _searchlightBase = new Vector2(300, 1120);
        _searchlight = new SpotLight
        {
            Position = _searchlightBase,
            Radius = 760,
            Color = new Color(255, 245, 200),
            ConeAngle = 0.55f,
            Softness = 0.5f,
            Angle = -MathHelper.PiOver4
        };

        // A small light that circles the spinning block, to show moving shadows.
        _orbiter = new PointLight { Radius = 210, Color = new Color(110, 255, 150) };

        _lighting.Lights.Add(_playerTorch);
        _lighting.Lights.Add(_flashlight);
        _lighting.Lights.Add(_cursorLight);
        _lighting.Lights.Add(_searchlight);
        _lighting.Lights.Add(_orbiter);

        // Lamps that stay where they are. The first two breathe, the third flickers.
        _lighting.Lights.Add(new PointLight
        {
            Position = new Vector2(420, 380), Radius = 330, Color = new Color(255, 70, 60),
            Animation = new LightPulse(speed: 0.35f, min: 0.45f, max: 1.1f)
        });
        _lighting.Lights.Add(new PointLight
        {
            Position = new Vector2(1520, 430), Radius = 330, Color = new Color(80, 255, 110),
            Animation = new LightPulse(speed: 0.35f, min: 0.45f, max: 1.1f, phase: MathHelper.Pi)
        });
        _lighting.Lights.Add(new PointLight
        {
            Position = new Vector2(1560, 1100), Radius = 300, Color = new Color(255, 80, 220),
            Animation = new LightFlicker(amount: 0.5f, speed: 14f, seed: 7)
        });

        // A big dim light that ignores shadows and fills in the middle of the map.
        _lighting.Lights.Add(new PointLight
        {
            Position = new Vector2(960, 640), Radius = 620, Color = new Color(70, 110, 160),
            Intensity = 0.45f, CastShadows = false
        });
    }

    private void BuildWorld()
    {
        // Walls: long boxes that make good, sharp shadows.
        _walls.Add(new Rectangle(480, 520, 380, 28));
        _walls.Add(new Rectangle(480, 520, 28, 300));
        _walls.Add(new Rectangle(1180, 260, 28, 360));
        _walls.Add(new Rectangle(1180, 920, 420, 28));

        foreach (var wall in _walls)
            _lighting.Casters.Add(ShadowCaster.Box(wall));

        // A block that spins on the spot. Casters can rotate, and the shadow follows.
        _spinner = ShadowCaster.Box(_spinnerCenter, 90f, 22f);
        _lighting.Casters.Add(_spinner);

        // Crates and boulders, scattered with a fixed seed so the layout is the same every visit. They keep
        // clear of the player's start, the lamps, the walls and each other.
        var random = new Random(11);
        var keepClear = new List<Vector2> { _player, _spinnerCenter };
        foreach (var light in _lighting.Lights)
            if (light.Position != Vector2.Zero) keepClear.Add(light.Position);   // the moving lights aren't placed yet

        var wallZones = new List<Rectangle>();
        foreach (var wall in _walls)
        {
            var zone = wall;
            zone.Inflate(50, 50);
            wallZones.Add(zone);
        }

        for (int attempt = 0, made = 0; attempt < 4000 && made < 20; attempt++)
        {
            var p = new Vector2(random.Next(120, WorldWidth - 120), random.Next(120, WorldHeight - 120));

            bool blocked = false;
            foreach (var other in keepClear)
                if (Vector2.DistanceSquared(p, other) < 110f * 110f) { blocked = true; break; }
            if (blocked) continue;

            foreach (var zone in wallZones)
                if (zone.Contains((int)p.X, (int)p.Y)) { blocked = true; break; }
            if (blocked) continue;

            bool crate = made < 12;
            if (crate)
            {
                _crates.Add(p);
                _lighting.Casters.Add(ShadowCaster.Box(p, CrateSize, CrateSize));
            }
            else
            {
                _orbs.Add(p);
                _lighting.Casters.Add(ShadowCaster.Polygon(p, OrbSize * 0.46f, 14));
            }

            keepClear.Add(p);
            made++;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _lighting?.Dispose();
            _floor?.Dispose(); _floorNormal?.Dispose();
            _crate?.Dispose(); _crateNormal?.Dispose();
            _orb?.Dispose(); _orbNormal?.Dispose();
        }
        base.Dispose(disposing);
    }

    // ------------------------------------------------------------ Update

    public override void Update(GameTime gameTime)
    {
        var actions = Core.Input.Actions;
        var pointer = Core.Input.Pointer;
        var keys = Core.Input.Keyboard;
        float realDt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        float dt = Core.ScaledDelta(gameTime);

        if (actions.WasPressed(GameActions.Pause))
        {
            Core.PushScene(new PauseScene());
            return;
        }

        if (_initError != null) return;   // nothing to run; Draw shows the error

        // Move, and don't walk into things (a light inside a crate would look odd).
        Vector2 move = actions.GetVector(GameActions.MoveLeft, GameActions.MoveRight, GameActions.MoveUp, GameActions.MoveDown);
        _player += move * PlayerSpeed * dt;
        ResolveCollisions();
        _player = Vector2.Clamp(_player, new Vector2(PlayerRadius), new Vector2(WorldWidth - PlayerRadius, WorldHeight - PlayerRadius));

        // Camera: follow, and zoom with the wheel. The lighting is drawn through the camera's view matrix,
        // so light radii and shadows scale with the zoom.
        if (pointer.ScrollDelta != 0)
            _targetZoom = Math.Clamp(_targetZoom * (pointer.ScrollDelta > 0 ? 1.15f : 1f / 1.15f), 0.6f, 2.5f);
        _camera.Zoom = MathHelper.Lerp(_camera.Zoom, _targetZoom, 1f - MathF.Exp(-10f * realDt));
        _camera.Follow(_player, dt);
        _camera.Update(realDt);

        _cursorWorld = _camera.ScreenToWorld(pointer.VirtualPosition);

        // Place a colored light at the cursor, or sweep them all away.
        if (actions.WasPressed(GameActions.Primary)) PlaceLight(_cursorWorld);
        if (actions.WasPressed(GameActions.Secondary)) ClearPlacedLights();

        HandleToggles(keys);

        // Move the lights and things that move.
        _time += dt;

        _playerTorch.Position = _player;

        _flashlight.Position = _player;
        _flashlight.PointAt(_cursorWorld);

        _cursorLight.Position = _cursorWorld;

        _searchlight.Angle = -MathHelper.PiOver4 + 0.9f * MathF.Sin(_time * 0.5f);

        _spinnerAngle += 0.8f * dt;
        _spinner.Rotation = _spinnerAngle;
        _orbiter.Position = _spinnerCenter + 150f * new Vector2(MathF.Cos(_time * 1.3f), MathF.Sin(_time * 1.3f));

        // Advances the flicker and pulse animations.
        _lighting.Update(dt);

        // Ease toward the chosen ambient light.
        var preset = AmbientPresets[_ambientIndex];
        float ease = 1f - MathF.Exp(-3f * realDt);
        _ambientColor = Color.Lerp(_ambientColor, preset.Color, ease);
        _ambientIntensity = MathHelper.Lerp(_ambientIntensity, preset.Intensity, ease);
    }

    private void HandleToggles(ZeEngine.Input.KeyboardInfo keys)
    {
        if (keys.WasKeyJustPressed(Keys.F)) _flashlight.Enabled = !_flashlight.Enabled;
        if (keys.WasKeyJustPressed(Keys.M)) _cursorLight.Enabled = !_cursorLight.Enabled;
        if (keys.WasKeyJustPressed(Keys.T))
        {
            _lighting.ShadowsEnabled = !_lighting.ShadowsEnabled;
            if (_lighting.ShadowsEnabled) Core.Achievements.Unlock("shadow_play");   // earned on switching them back on
        }
        if (keys.WasKeyJustPressed(Keys.L)) _lighting.Enabled = !_lighting.Enabled;
        if (keys.WasKeyJustPressed(Keys.B)) _showBuffers = !_showBuffers;
        if (keys.WasKeyJustPressed(Keys.N)) _ambientIndex = (_ambientIndex + 1) % AmbientPresets.Length;
        if (keys.WasKeyJustPressed(Keys.J)) Core.PushScene(new AchievementsScene());
        if (keys.WasKeyJustPressed(Keys.C))
            _lighting.Renderer.ContactShadowStrength = _lighting.Renderer.ContactShadowStrength > 0f ? 0f : 0.55f;
        if (keys.WasKeyJustPressed(Keys.Y))
        {
            _shadowLook = (_shadowLook + 1) % ShadowLooks.Length;
            _lighting.Renderer.ShadowIntensity = ShadowLooks[_shadowLook].Intensity;
            _lighting.Renderer.ShadowFade = ShadowLooks[_shadowLook].Fade;
        }

        var renderer = _lighting.Renderer;
        if (keys.WasKeyJustPressed(Keys.OemOpenBrackets))
            renderer.ShadowSoftness = Math.Clamp(renderer.ShadowSoftness - 0.02f, 0f, 0.2f);
        if (keys.WasKeyJustPressed(Keys.OemCloseBrackets))
            renderer.ShadowSoftness = Math.Clamp(renderer.ShadowSoftness + 0.02f, 0f, 0.2f);
    }

    private void PlaceLight(Vector2 position)
    {
        var light = new PointLight
        {
            Position = position,
            Radius = 240,
            Color = Color.Lerp(ColorFromHue(_nextHue), Color.White, 0.2f)
        };
        _nextHue = (_nextHue + 0.137f) % 1f;   // a step that walks around the color wheel without repeating soon

        _placedLights.Add(light);
        _lighting.Lights.Add(light);

        Core.Achievements.Unlock("first_light");
        Core.Achievements.AddProgress("light_show");

        if (_placedLights.Count > MaxPlacedLights)
        {
            _lighting.Lights.Remove(_placedLights[0]);
            _placedLights.RemoveAt(0);
        }
    }

    private void ClearPlacedLights()
    {
        foreach (var light in _placedLights) _lighting.Lights.Remove(light);
        _placedLights.Clear();
    }

    // ------------------------------------------------------------ Collision (the player only)

    private void ResolveCollisions()
    {
        foreach (var c in _crates) PushOutOfCircle(c, CrateSize * 0.5f + PlayerRadius);
        foreach (var o in _orbs) PushOutOfCircle(o, OrbSize * 0.46f + PlayerRadius);
        PushOutOfCircle(_spinnerCenter, 46f + PlayerRadius);
        foreach (var wall in _walls) PushOutOfRectangle(wall);
    }

    private void PushOutOfCircle(Vector2 center, float radius)
    {
        Vector2 offset = _player - center;
        float length = offset.Length();
        if (length >= radius) return;

        _player = length < 0.001f ? center + new Vector2(radius, 0f) : center + offset / length * radius;
    }

    private void PushOutOfRectangle(Rectangle rect)
    {
        var closest = new Vector2(Math.Clamp(_player.X, rect.Left, rect.Right), Math.Clamp(_player.Y, rect.Top, rect.Bottom));
        Vector2 offset = _player - closest;
        float length = offset.Length();
        if (length >= PlayerRadius) return;

        if (length > 0.001f)
        {
            _player = closest + offset / length * PlayerRadius;
            return;
        }

        // The player's center is inside the rectangle: leave by the nearest side.
        float left = _player.X - rect.Left, right = rect.Right - _player.X;
        float top = _player.Y - rect.Top, bottom = rect.Bottom - _player.Y;
        float nearest = Math.Min(Math.Min(left, right), Math.Min(top, bottom));

        if (nearest == left) _player.X = rect.Left - PlayerRadius;
        else if (nearest == right) _player.X = rect.Right + PlayerRadius;
        else if (nearest == top) _player.Y = rect.Top - PlayerRadius;
        else _player.Y = rect.Bottom + PlayerRadius;
    }

    // ------------------------------------------------------------ Draw

    public override void Draw(GameTime gameTime)
    {
        Core.GraphicsDevice.Clear(Color.Black);
        SpriteBatch sb = Core.SpriteBatch;

        if (_initError != null)
        {
            DrawError(sb, "Lighting test could not start:\n" + _initError);
            return;
        }

        if (!_loggedFirstFrame)
        {
            _loggedFirstFrame = true;
            Console.WriteLine("[LightingTest] first Draw");
        }

        Matrix view = _camera.GetViewMatrix();

        _lighting.AmbientColor = _ambientColor;
        _lighting.AmbientIntensity = _ambientIntensity;

        // One call draws the lit scene. The callback draws the world into the color and normal buffers;
        // the lighting system then draws the lights (with shadows) and combines everything.
        _lighting.Render(view, () => DrawWorld(sb, view));

        if (_showBuffers) _lighting.Renderer.DebugDraw();

        DrawHud(sb);

        if (_lighting.LastError != null)
            DrawError(sb, "Lighting failed, showing the scene unlit:\n" + _lighting.LastError, top: 90f);
    }

    private bool _loggedFirstFrame;

    // Word-wraps an error message over the top of the screen so it can be read (and photographed) on a phone.
    private void DrawError(SpriteBatch sb, string message, float top = 8f)
    {
        float scale = 0.4f * Core.Screen.Height / 720f;
        int charsPerLine = Math.Max(20, (int)(Core.Screen.Width / (_font.MeasureString("M").X * scale)) - 2);
        int lineHeight = (int)(_font.LineSpacing * scale);
        int maxLines = Math.Max(4, (int)((Core.Screen.Height - top) / lineHeight) - 1);

        var lines = new List<string>();
        foreach (string raw in message.Replace("\r", "").Split('\n'))
        {
            string text = raw.Trim();
            do
            {
                int take = Math.Min(charsPerLine, text.Length);
                lines.Add(text.Substring(0, take));
                text = text.Substring(take);
            } while (text.Length > 0);
        }

        sb.Begin(samplerState: SamplerState.PointClamp);
        float y = top;
        for (int i = 0; i < lines.Count && i < maxLines; i++)
        {
            sb.DrawString(_font, lines[i], new Vector2(11, y + 1), Color.Black, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            sb.DrawString(_font, lines[i], new Vector2(10, y), new Color(255, 120, 110), 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            y += lineHeight;
        }
        sb.End();
    }

    // Every group of sprites starts with BeginSprites, which picks the shader that writes the normal
    // buffer, and gives the normal map that goes with the sprites' texture (or none, for flat surfaces).
    private void DrawWorld(SpriteBatch sb, Matrix view)
    {
        Rectangle visible = _camera.VisibleArea;

        // Floor
        _lighting.BeginSprites(sb, view, _floorNormal);
        int x0 = Math.Max(0, visible.Left / Tile), x1 = Math.Min(WorldWidth / Tile, visible.Right / Tile + 1);
        int y0 = Math.Max(0, visible.Top / Tile), y1 = Math.Min(WorldHeight / Tile, visible.Bottom / Tile + 1);
        for (int y = y0; y < y1; y++)
        {
            for (int x = x0; x < x1; x++)
            {
                Color tint = ((x + y) & 1) == 0 ? Color.White : new Color(235, 235, 240);
                sb.Draw(_floor, new Vector2(x * Tile, y * Tile), tint);
            }
        }
        sb.End();

        // Walls and the spinning block: plain colored shapes with no normal map, so they are flat.
        _lighting.BeginSprites(sb, view);
        foreach (var wall in _walls)
            sb.Draw(Core.Pixel, wall, new Color(70, 76, 96));
        sb.Draw(Core.Pixel, _spinnerCenter, null, new Color(190, 120, 70), _spinnerAngle,
            new Vector2(0.5f), new Vector2(90f, 22f), SpriteEffects.None, 0f);
        sb.End();

        // Crates
        _lighting.BeginSprites(sb, view, _crateNormal);
        foreach (var p in _crates)
        {
            if (!InView(visible, p, CrateSize)) continue;
            DrawCentered(sb, _crate, p, CrateSize, Color.White);
        }
        sb.End();

        // Boulders, and the player (the same sprite, smaller and tinted)
        _lighting.BeginSprites(sb, view, _orbNormal);
        foreach (var p in _orbs)
        {
            if (!InView(visible, p, OrbSize)) continue;
            DrawCentered(sb, _orb, p, OrbSize, new Color(215, 215, 225));
        }
        DrawCentered(sb, _orb, _player, PlayerRadius * 2f, new Color(240, 90, 70));
        sb.End();
    }

    private static bool InView(Rectangle visible, Vector2 center, float size)
        => visible.Intersects(new Rectangle((int)(center.X - size), (int)(center.Y - size), (int)(size * 2), (int)(size * 2)));

    private static void DrawCentered(SpriteBatch sb, Texture2D texture, Vector2 center, float size, Color tint)
    {
        sb.Draw(texture, center, null, tint, 0f, new Vector2(texture.Width * 0.5f, texture.Height * 0.5f),
            size / texture.Width, SpriteEffects.None, 0f);
    }

    private void DrawHud(SpriteBatch sb)
    {
        var actions = Core.Input.Actions;
        string Key(string action) => actions[action].FirstBinding(false)?.DisplayName ?? "-";

        var renderer = _lighting.Renderer;
        int enabledLights = 0;
        foreach (var light in _lighting.Lights) if (light.Enabled) enabledLights++;

        var preset = AmbientPresets[_ambientIndex];

        var lines = new List<string>();
        if (Core.IsMobile)
        {
            lines.Add("Stick: move    A: place light    B: clear lights");
        }
        else
        {
            lines.Add($"{Key(GameActions.MoveUp)} {Key(GameActions.MoveLeft)} {Key(GameActions.MoveDown)} {Key(GameActions.MoveRight)}: move    wheel: zoom    {Key(GameActions.Pause)}: pause");
            lines.Add($"{Key(GameActions.Primary)}: place light    {Key(GameActions.Secondary)}: clear placed lights");
            lines.Add("F flashlight   M mouse light   T shadows   Y shadow look   J achievements   C base halo   L lighting   N ambient   B buffers   [ ] soft");
        }

        string status =
            $"Lights {renderer.LightsDrawn}/{enabledLights}   Passes {renderer.LightPasses}   Shadow edges {renderer.ShadowEdgesDrawn}   Ambient {preset.Name}   " +
            $"Soft {renderer.ShadowSoftness:0.00}   Shadows {(_lighting.ShadowsEnabled ? ShadowLooks[_shadowLook].Name : "off")}   Lighting {(_lighting.Enabled ? "on" : "off")}";

        float scale = 0.5f * Core.Screen.Height / 720f;
        int lineHeight = (int)(_font.LineSpacing * scale);
        float y = 8f;

        sb.Begin(samplerState: SamplerState.PointClamp);
        foreach (string line in lines)
        {
            sb.DrawString(_font, line, new Vector2(11, y + 1), Color.Black * 0.8f, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            sb.DrawString(_font, line, new Vector2(10, y), Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            y += lineHeight;
        }
        sb.DrawString(_font, status, new Vector2(11, y + 5), Color.Black * 0.8f, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.DrawString(_font, status, new Vector2(10, y + 4), new Color(255, 205, 80), 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        sb.End();
    }

    private static Color ColorFromHue(float hue)
    {
        float h = (hue - MathF.Floor(hue)) * 6f;
        int sector = (int)MathF.Floor(h);
        float f = h - sector;
        float q = 1f - f;

        return sector switch
        {
            0 => new Color(1f, f, 0f),
            1 => new Color(q, 1f, 0f),
            2 => new Color(0f, 1f, f),
            3 => new Color(0f, q, 1f),
            4 => new Color(f, 0f, 1f),
            _ => new Color(1f, 0f, q),
        };
    }
}

/// <summary>
/// Makes the test scene's textures in code: each one with its normal map. A normal map stores which way
/// a surface faces as a color (red = right, green = up, blue = toward the viewer, with 0.5 meaning "zero"),
/// which is what lets a flat picture catch light like a bumpy surface.
/// </summary>
internal static class LightingTestTextures
{
    // A stone floor tile: bevelled edges around a slightly rough face.
    public static (Texture2D Color, Texture2D Normal) CreateFloorTile()
    {
        const int size = 64;
        var color = new Color[size * size];
        var normal = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                int edge = Math.Min(Math.Min(x, y), Math.Min(size - 1 - x, size - 1 - y));
                float noise = Hash(x, y);

                if (edge < 2)
                {
                    // grout between the tiles: dark and flat
                    color[i] = new Color(22, 24, 30);
                    normal[i] = Flat;
                }
                else if (edge < 5)
                {
                    // bevel: the surface leans away from the middle of the tile
                    float nx = x == edge ? -1f : (size - 1 - x == edge ? 1f : 0f);
                    float ny = y == edge ? -1f : (size - 1 - y == edge ? 1f : 0f);
                    byte v = (byte)(120 + noise * 20);
                    color[i] = new Color(v, v, (byte)(v + 8), (byte)255);
                    normal[i] = EncodeNormal(nx * 0.9f, ny * 0.9f, 1f);
                }
                else
                {
                    // the face: a little roughness
                    byte v = (byte)(138 + noise * 26);
                    color[i] = new Color(v, v, (byte)(v + 10), (byte)255);
                    normal[i] = EncodeNormal((Hash(x + 91, y) - 0.5f) * 0.18f, (Hash(x, y + 57) - 0.5f) * 0.18f, 1f);
                }
            }
        }

        return (MakeTexture(size, size, color), MakeTexture(size, size, normal));
    }

    // A wooden crate: a raised frame around a sunken panel with plank grooves.
    public static (Texture2D Color, Texture2D Normal) CreateCrate()
    {
        const int size = 64;
        var color = new Color[size * size];
        var normal = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                int edge = Math.Min(Math.Min(x, y), Math.Min(size - 1 - x, size - 1 - y));
                float noise = Hash(x, y);

                if (edge < 3)
                {
                    // outer rim: bevel facing outward
                    float nx = x == edge ? -1f : (size - 1 - x == edge ? 1f : 0f);
                    float ny = y == edge ? -1f : (size - 1 - y == edge ? 1f : 0f);
                    color[i] = new Color((byte)(70 + noise * 14), (byte)(46 + noise * 10), (byte)30, (byte)255);
                    normal[i] = EncodeNormal(nx, ny, 0.9f);
                }
                else if (edge < 9)
                {
                    // the frame: flat on top, with a bevel on the inside edge that faces into the panel
                    bool inner = edge >= 7;
                    float nx = 0f, ny = 0f;
                    if (inner)
                    {
                        nx = x == edge ? 1f : (size - 1 - x == edge ? -1f : 0f);
                        ny = y == edge ? 1f : (size - 1 - y == edge ? -1f : 0f);
                    }
                    color[i] = new Color((byte)(176 + noise * 22), (byte)(124 + noise * 16), (byte)(72 + noise * 10), (byte)255);
                    normal[i] = EncodeNormal(nx, ny, inner ? 0.9f : 2f);
                }
                else
                {
                    // the panel: darker wood, with a groove every 14 pixels
                    bool groove = (x - 9) % 14 == 0;
                    color[i] = groove
                        ? new Color(60, 38, 22)
                        : new Color((byte)(120 + noise * 20), (byte)(82 + noise * 14), (byte)(48 + noise * 8), (byte)255);
                    normal[i] = groove ? EncodeNormal(-0.8f, 0f, 1f) : Flat;
                }
            }
        }

        return (MakeTexture(size, size, color), MakeTexture(size, size, normal));
    }

    // A boulder: a dome, so the normal leans outward more and more toward the rim. Outside the circle the
    // pixels are transparent and get cut out by the shader.
    public static (Texture2D Color, Texture2D Normal) CreateOrb()
    {
        const int size = 64;
        const float radius = 30f;
        const float center = (size - 1) * 0.5f;

        var color = new Color[size * size];
        var normal = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x;
                float dx = (x - center) / radius;
                float dy = (y - center) / radius;
                float d2 = dx * dx + dy * dy;

                if (d2 > 1f)
                {
                    color[i] = Color.Transparent;     // alpha 0, and color 0 as well (premultiplied)
                    normal[i] = Flat;
                    continue;
                }

                float z = MathF.Sqrt(1f - d2);
                float noise = Hash(x, y);
                byte v = (byte)(150 + noise * 40);
                color[i] = new Color(v, v, (byte)(v + 6), (byte)255);
                normal[i] = EncodeNormal(dx * 0.95f, dy * 0.95f, MathF.Max(z, 0.2f));
            }
        }

        return (MakeTexture(size, size, color), MakeTexture(size, size, normal));
    }

    /// <summary>"Facing the viewer": the color of a normal map where the surface is flat.</summary>
    private static readonly Color Flat = new(128, 128, 255, 255);

    /// <summary>
    /// Turns a direction into a normal-map color. x and y are given as they look on the screen (y grows
    /// downward); normal maps keep green pointing up, so y is flipped here.
    /// </summary>
    private static Color EncodeNormal(float x, float y, float z)
    {
        var n = Vector3.Normalize(new Vector3(x, -y, z));
        return new Color(
            (byte)MathF.Round((n.X * 0.5f + 0.5f) * 255f),
            (byte)MathF.Round((n.Y * 0.5f + 0.5f) * 255f),
            (byte)MathF.Round((n.Z * 0.5f + 0.5f) * 255f),
            (byte)255);
    }

    private static Texture2D MakeTexture(int width, int height, Color[] pixels)
    {
        var texture = new Texture2D(Core.GraphicsDevice, width, height);
        texture.SetData(pixels);
        return texture;
    }

    // Cheap repeatable noise in 0..1, so the textures look the same every run.
    private static float Hash(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }
    }
}