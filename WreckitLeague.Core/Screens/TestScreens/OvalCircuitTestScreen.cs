using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.ECS;
using MonoGame.Extended.Input;
using MonoGame.Extended.Screens;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Levels;
using WreckitLeague.Core.Map;
using WreckitLeague.Core.Map.GroundLevel;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Player;
using WreckitLeague.Core.Shared;
using WreckitLeague.Core.Sprites;
using WreckitLeague.Core.Vehicles;

namespace WreckitLeague.Core.Screens.TestScreens;

/// <summary>
/// A test screen for testing an oval circuit.
/// </summary>
internal class OvalCircuitTestScreen(
    CameraSystem cameraSystem,
    CustomRenderTarget customRenderTarget,
    GameMain game,
    GroundLevelMapDrawingSystem groundLevelMapDrawingSystem,
    GroundLevelMapInitialisationSystem groundLevelMapInitialisationSystem,
    GroundLevelSpriteDrawingSystem groundLevelSpriteDrawingSystem,
    LevelService levelService,
    MapLoadingSystem mapLoadingSystem,
    PauseScreen pauseScreen,
    PhysicsSystem physicsSystem,
    PlayerInputSystem playerInputSystem,
    PlayerSpawnSystem playerSpawnSystem,
    ScreenManager screenManager,
    SpriteShadowDrawingSystem spriteShadowDrawingSystem,
    VehicleControlSystem vehicleControlSystem,
    VehicleSystemCollection vehicleSystemCollection) : GameScreen(game)
{    
    private World? _world;

    public override void Draw(GameTime gameTime)
    {
        game.GraphicsDevice.Clear(Color.CornflowerBlue);
        customRenderTarget.Begin();
        _world?.Draw(gameTime);
        customRenderTarget.Draw();
    }

    public override void LoadContent()
    {
        // Save the current level.
        levelService.SetCustomLevels(["Maps/Test/test-tilemap-oval-circuit"], 1);

        // Add systems        
        _world = new WorldBuilder()

            // First add the physics system so that all the other systems can use it.
            .AddSystem(physicsSystem)

            // Add the map initialisation system so that the map details are available
            // to the other systems. This system will also create the map boundaries in
            // the physics simulation.
            .AddSystem(mapLoadingSystem)
            .AddSystem(groundLevelMapInitialisationSystem)

            // Add the player spawn system before the player input system so that the
            // player entity is created before we try to process input for it.
            .AddSystem(playerSpawnSystem)
            .AddSystem(playerInputSystem)

            // Add the vehicle control system after the input systems so that
            // the driver's intent is applied to the vehicle each frame.
            .AddSystem(vehicleControlSystem)

            // Add the vehicle systems which will handle all the vehicle logic for the
            // player and any other vehicles in the game.
            .AddSystemCollection(vehicleSystemCollection)

            // Add the ground level map drawing system as its the first thing that should
            // be drawn on the screen, before any sprites are drawn.            
            .AddSystem(groundLevelMapDrawingSystem)

            // Add the ground level sprite drawing system last so that it draws on top of
            // everything else including the ground level map.
            .AddSystem(spriteShadowDrawingSystem)
            .AddSystem(groundLevelSpriteDrawingSystem)

            // Add the camera system last so that it can adjust the camera position based on
            // the player position after all the other systems have run.
            .AddSystem(cameraSystem)

            // Finally, we build the ECS world ;-)
            .Build();

        base.LoadContent();
    }

    public override void UnloadContent()
    {
        // The ECS world will still have all the entities
        // in it which will cause all sorts of weird issues if
        // we don't dispose of it when the screen is unloaded.
        _world?.Dispose();

        base.UnloadContent();
    }

    public override void Update(GameTime gameTime)
    {
        // Update the world, this will run all the systems in the world which
        // will update the game state and do all the drawing.
        _world?.Update(gameTime);

        // Check to see if the pause button was pressed, if it was we
        // show the pause screen (which will pause the game until it's closed).
        var keyboardState = KeyboardExtended.GetState();

        if (keyboardState.WasKeyPressed(Keys.P))
        {
            // When the game is paused, we still draw the gameplay screen
            // but we don't update anything (i.e. paused ;-).
            DrawWhenInactive = true;
            UpdateWhenInactive = false;

            // Now show the pause screen...
            screenManager.ShowScreen(pauseScreen);
        }
    }
}
