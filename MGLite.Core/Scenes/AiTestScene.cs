using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ZeEngine;
using ZeEngine.AI.Samples;
using ZeEngine.Entities;
using ZeEngine.Entities.Samples;
using ZeEngine.Grids;
using ZeEngine.Input;
using ZeEngine.Scenes;
// using NVector2 = System.Numerics.Vector2;   // the AI code uses System.Numerics; the rest of the game uses XNA's

namespace MGLite.Scenes;

/// <summary>
/// A sandbox for the AI. Little agents patrol a tile map. Your mouse cursor is the thing they hunt: any
/// agent that can see it (close enough, with no wall in between) turns red and chases it, planning its
/// route around the walls. Lose them behind a wall and they go back to patrolling.
///
/// Things to try:
///  - Drag with the left button to paint walls, or to erase them if you start on a wall. Watch agents
///    re-route around what you build, and watch one that you wall in.
///  - Press T to hide from everyone, or hold the cursor still behind a wall to see line of sight at work.
///  - Press P to see each agent's planned route.
///
/// The behavior lives in <see cref="AiPlayground"/> (ZeEngine), which is unit tested; this scene only feeds
/// it input and draws it. Read that file to see how pathfinding, behavior trees, steering and the entity
/// system fit together.
/// </summary>
public class AiTestScene : Scene
{
    private const float TextScale = 0.5f;
    private const float TileSize = 24f;
    private const int StartingAgents = 8;
    private const int RingDots = 64;

    private static readonly Color FloorColor = new Color(24, 26, 33);
    private static readonly Color WallColor = new Color(70, 80, 110);
    private static readonly Color PatrolColor = new Color(46, 204, 113);
    private static readonly Color WaitColor = new Color(241, 196, 15);
    private static readonly Color ChaseColor = new Color(231, 76, 60);

    private SpriteFont _font;
    private AiPlayground _play;

    private bool _showPaths = true;
    private bool _painting;
    private bool _paintWall;
    private int _chasing;
    private bool _leaving;

    // ------------------------------------------------------------ Lifecycle

    public override void Initialize()
    {
        base.Initialize();   // required: this is what calls LoadContent()

        Rectangle bounds = Core.GraphicsDevice.Viewport.Bounds;
        int columns = Math.Max(1, (int)(bounds.Width / TileSize));
        int rows = Math.Max(1, (int)(bounds.Height / TileSize));

        _play = new AiPlayground(columns, rows, TileSize);
        NewMap();
    }

    public override void LoadContent()
    {
        _font = Content.Load<SpriteFont>("fonts/04B_30");
    }

    private void NewMap()
    {
        _play.ClearAgents();
        _play.GenerateWalls(0.2f);
        for (int i = 0; i < StartingAgents; i++) _play.TrySpawnAgentAnywhere(out _);
    }

    // ------------------------------------------------------------ Update

    public override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        var keys = Core.Input.Keyboard;
        var mouse = Core.Input.Mouse;

        if (!_leaving && keys.WasKeyJustPressed(Keys.Escape))
        {
            _leaving = true;
            Core.ChangeScene(new TitleScene());
            return;
        }

        if (keys.WasKeyJustPressed(Keys.R)) NewMap();
        if (keys.WasKeyJustPressed(Keys.C)) _play.ClearAgents();
        if (keys.WasKeyJustPressed(Keys.P)) _showPaths = !_showPaths;
        if (keys.WasKeyJustPressed(Keys.T)) _play.TargetActive = !_play.TargetActive;
        if (keys.WasKeyJustPressed(Keys.A))
            for (int i = 0; i < 5; i++) _play.TrySpawnAgentAnywhere(out _);

        // One mouse-wheel notch is usually 120.
        _play.SightRange = Math.Clamp(_play.SightRange + mouse.ScrollWheelDelta * 0.05f, 40f, 500f);

        // The cursor is what the agents are hunting.
        _play.Target =  new Vector2(Core.Input.Mouse.Position.X, Core.Input.Mouse.Position.Y);

        GridPoint cell = _play.CellOf(_play.Target);

        // Drag to paint walls (or to erase, if the drag started on a wall).
        if (mouse.WasButtonJustPressed(MouseButton.Left) && _play.Walls.InBounds(cell))
        {
            _painting = true;
            _paintWall = !_play.IsBlocked(cell);
        }

        if (!mouse.IsButtonDown(MouseButton.Left)) _painting = false;

        if (_painting && _play.Walls.InBounds(cell) && _play.IsBlocked(cell) != _paintWall)
            _play.ToggleWall(cell);

        if (mouse.WasButtonJustPressed(MouseButton.Right)) _play.TrySpawnAgent(cell, out _);

        _play.Update(dt);

        _chasing = 0;
        _play.World.Each((Entity e, ref Position position, ref AiAgent agent) =>
        {
            if (agent.Context.Label == "Chasing") _chasing++;
        });
    }

    // ------------------------------------------------------------ Draw

    public override void Draw(GameTime gameTime)
    {
        Core.GraphicsDevice.Clear(FloorColor);

        SpriteBatch sb = Core.SpriteBatch;
        sb.Begin(samplerState: SamplerState.PointClamp);

        DrawWalls(sb);
        if (_showPaths) DrawPaths(sb);
        DrawAgents(sb);
        DrawTarget(sb);
        DrawHud(sb);

        sb.End();
    }

    private void DrawWalls(SpriteBatch sb)
    {
        int tile = (int)TileSize;

        for (int y = 0; y < _play.Rows; y++)
            for (int x = 0; x < _play.Columns; x++)
                if (_play.Walls[x, y])
                    sb.Draw(Core.Pixel, new Rectangle(x * tile, y * tile, tile - 1, tile - 1), WallColor);
    }

    private void DrawPaths(SpriteBatch sb)
    {
        Color dot = Color.White * 0.35f;

        _play.World.Each((Entity e, ref Position position, ref AiAgent agent) =>
        {
            AgentContext context = agent.Context;

            // From the agent along its remaining waypoints, as a trail of dots.
            Vector2 from = position.Value;
            for (int i = context.PathIndex; i < context.Path.Count; i++)
            {
                Vector2 to = _play.CenterOf(context.Path[i]);
                float length = Vector2.Distance(from, to);
                int dots = Math.Max(1, (int)(length / 8f));

                for (int d = 1; d <= dots; d++)
                {
                    Vector2 p = Vector2.Lerp(from, to, d / (float)dots);
                    sb.Draw(Core.Pixel, new Rectangle((int)p.X - 1, (int)p.Y - 1, 2, 2), dot);
                }

                from = to;
            }
        });
    }

    private void DrawAgents(SpriteBatch sb)
    {
        int size = (int)(AiPlayground.AgentRadius * 2f);

        _play.World.Each((Entity e, ref Position position, ref AiAgent agent) =>
        {
            string label = agent.Context.Label;
            Color color = label == "Chasing" ? ChaseColor : label == "Waiting" ? WaitColor : PatrolColor;

            var rect = new Rectangle((int)(position.Value.X - AiPlayground.AgentRadius),
                                     (int)(position.Value.Y - AiPlayground.AgentRadius), size, size);
            sb.Draw(Core.Pixel, rect, color);
        });
    }

    private void DrawTarget(SpriteBatch sb)
    {
        Vector2 target = _play.Target;

        // The sight range, as a faint ring around the cursor (grey when you are hiding).
        Color ring = _play.TargetActive ? Color.White * 0.25f : Color.White * 0.08f;
        for (int i = 0; i < RingDots; i++)
        {
            float angle = i / (float)RingDots * MathF.Tau;
            int x = (int)(target.X + MathF.Cos(angle) * _play.SightRange);
            int y = (int)(target.Y + MathF.Sin(angle) * _play.SightRange);
            sb.Draw(Core.Pixel, new Rectangle(x - 1, y - 1, 2, 2), ring);
        }

        Color core = _play.TargetActive ? Color.White : Color.White * 0.3f;
        sb.Draw(Core.Pixel, new Rectangle((int)target.X - 4, (int)target.Y - 4, 8, 8), core);
    }

    private void DrawHud(SpriteBatch sb)
    {
        string[] lines =
        {
            $"Agents: {_play.AgentCount}    Chasing: {_chasing}    Path searches this frame: {_play.PathSearchesLastUpdate}    Sight: {(int)_play.SightRange}    Hidden: {(_play.TargetActive ? "no" : "yes")}",
            "Drag: paint/erase walls    Right click: add agent    Wheel: sight range",
            "A: add 5    R: new map    C: clear agents    T: hide    P: paths    Esc: back",
        };

        int lineHeight = (int)(_font.LineSpacing * TextScale);
        float y = 8f;

        foreach (string text in lines)
        {
            // A dark copy underneath keeps the text readable over the map.
            sb.DrawString(_font, text, new Vector2(9f, y + 1f), Color.Black, 0f, Vector2.Zero, TextScale, SpriteEffects.None, 0f);
            sb.DrawString(_font, text, new Vector2(8f, y), Color.White, 0f, Vector2.Zero, TextScale, SpriteEffects.None, 0f);
            y += lineHeight + 2;
        }
    }
}
