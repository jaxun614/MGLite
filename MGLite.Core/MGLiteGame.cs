using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ZeEngine;
using MGLite.Scenes;
using MonoGame.Extended;
using System;
using MGLite.Net;
using MonoGame.Extended.Screens;
using ZeEngine.Input;
using ZeEngine.Graphics;

namespace MGLite;

public class MGLiteGame : Core
{

    public MGLiteGame() : base("MGLite", 1080, 720, false)
    {
        // Virtual resolution: the game is written for this size and scaled to fit any window, with black
        // bars where the shape doesn't match. For pixel art try (480, 270) with ScreenScaleMode.IntegerFit.
        // To draw straight to the window instead, delete this line.
        Screen.SetDesignResolution(1080, 720, ScreenScaleMode.Fit);
        Graphics.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;

        ShowInputDebug = true; // Set to true to see the input debug overlay (red, green, blue crosses) on top of the game.
        // Saves and options go in a folder named after the title above. To pick another name:
        // SaveManager.GameName = "MyGame";
        
    }

    protected override void ConfigureInput(InputManager input)
    {
        // Your actions, their default keys and the touch layout. The Controls screen lets the player rebind them.
        GameActions.Register(input.Actions);
        GameActions.ConfigureTouchControls(input.TouchControls);
        // GameActions.

        // Uncomment to try the on-screen touch controls on a desktop (the left mouse button acts as a finger).
        // input.Touch.EmulateWithMouse = true;
    }

    protected override void Initialize()
    {
        // TODO: Add your initialization logic here

        base.Initialize();

        GameMessages.Register(Network);
    }

    protected override void LoadContent()
    {
        base.LoadContent();

        // Used by the engine's small overlays (FPS counter, touch button labels).
        OverlayFont = Content.Load<SpriteFont>("fonts/04B_30");

        LoadAchievementDefinitions();

        ChangeScene(new TitleScene());

        // TODO: use this.Content to load your game content here
    }

    /// <summary>
    /// The achievements come from data: Content/data/achievements.json, shipped by Content.mgcb with the other content.
    /// </summary>
    private static void LoadAchievementDefinitions()
    {
        string text = ReadContentText("data/achievements.json");

        if (text == null)
        {
            string where = System.IO.Path.GetFullPath(System.IO.Path.Combine(Content.RootDirectory, "data/achievements.json"));
            AchievementsLoadReport = "File not found: " + where + "\nIs it listed in Content.mgcb? Do a clean build.";
        }
        else
        {
            Achievements.LoadDefinitionsFromJson(text);
            AchievementsLoadReport = "Content/data/achievements.json\n" + Achievements.DefinitionsReport;
        }

        Console.WriteLine("Achievements: " + AchievementsLoadReport.Replace("\n", " | "));
    }

    /// <summary>Where the achievements came from and how loading went. Shown by the achievements screen when the list is empty.</summary>
    public static string AchievementsLoadReport { get; private set; } = "Definitions were never loaded (LoadContent did not run LoadAchievementDefinitions).";

    protected override void Update(GameTime gameTime)
    {
        // TODO: Add your update logic here
        // TODO: Add your global update logic here (per-scene logic belongs in the scenes)

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);

        // Scenes clear and draw themselves (Core draws them into the virtual screen), so there is nothing to do
        // before base.Draw.
        
        base.Draw(gameTime);
    }
}
