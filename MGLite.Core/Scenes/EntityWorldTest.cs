using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MGLite.Net;
using ZeEngine;
using ZeEngine.Scenes;
using ZeEngine.Entities;

namespace MGLite.Scenes;

public class EntityWorldTest : Scene
{
    private SpriteFont _font;
    private string _myName = "Player" + new Random().Next(1000, 9999);

    private EntityWorld _world;



    public override void Initialize()
    {
        base.Initialize();   // required: this is what calls LoadContent()

        _world = new EntityWorld();
    }

    public override void LoadContent()
    {
        _font = Content.Load<SpriteFont>("fonts/04B_30");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            // Dispose managed resources here.
        }   

    }


    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);

        // Update your scene here.
    }


    public override void Draw(GameTime gameTime)
    {
        Core.GraphicsDevice.Clear(Color.Black);

        // Draw your scene here.


    }



}

