using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.ECS;
using MonoGame.Extended.Input;
using MonoGame.Extended.Screens;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Levels;
using WreckitLeague.Core.Map;
using WreckitLeague.Core.Map.Bridges;
using WreckitLeague.Core.Map.GroundLevel;
using WreckitLeague.Core.Map.Hazards.OilSpills;
using WreckitLeague.Core.Map.Hazards.StickyPatches;
using WreckitLeague.Core.Map.Obstacles;
using WreckitLeague.Core.Map.Ramps;
using WreckitLeague.Core.Map.UpperLevel;
using WreckitLeague.Core.Map.Water;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Player;
using WreckitLeague.Core.Respawning;
using WreckitLeague.Core.Shared;
using WreckitLeague.Core.Sprites;
using WreckitLeague.Core.Vehicles;
using WreckitLeague.Core.Vehicles.TyreMarks;

namespace WreckitLeague.Core.Screens.TestScreens;

/// <summary>
/// A test screen for testing tyre marks.
/// </summary>
internal class TyreMarksTestScreen(
    BridgeDrawingSystem bridgeDrawingSystem,
    CameraSystem cameraSystem,
    CustomRenderTarget customRenderTarget,
    FinishedLevelScreen finishedLevelScreen,
    GameMain game,
    GroundLevelMapDrawingSystem groundLevelMapDrawingSystem,
    GroundLevelMapInitialisationSystem groundLevelMapInitialisationSystem,
    GroundLevelSpriteDrawingSystem groundLevelSpriteDrawingSystem,
    GroundLevelTransitionSystem groundLevelTransitionSystem,
    LevelCompletionSystem levelCompletionSystem,
    LevelService levelService,
    MapLoadingSystem mapLoadingSystem,
    ObstacleSystem obstacleSystem,
    OilSpillDrawingSystem oilSpillDrawingSystem,
    OilSpillUpdateSystem oilSpillUpdateSystem,
    PauseScreen pauseScreen,
    PhysicsSystem physicsSystem,
    PlayerInputSystem playerInputSystem,
    PlayerSpawnSystem playerSpawnSystem,
    RampDrawingSystem rampDrawingSystem,
    RampUpdateSystem rampUpdateSystem,
    RepawnSystem repawnSystem,
    ScreenManager screenManager,
    SpriteShadowDrawingSystem spriteShadowDrawingSystem,
    StickyPatchDrawingSystem stickyPatchDrawingSystem,
    StickyPatchUpdateSystem stickyPatchUpdateSystem,
    TyreMarksDrawingSystem tyreMarksDrawingSystem,
    TyreMarksUpdateSystem tyreMarksUpdateSystem,
    UpperLevelMapDrawingSystem upperLevelMapDrawingSystem,
    UpperLevelMapInitialisationSystem upperLevelMapInitialisationSystem,
    UpperLevelSpriteDrawingSystem upperLevelSpriteDrawingSystem,
    UpperLevelTransitionSystem upperLevelTransitionSystem,
    VehicleControlSystem vehicleControlSystem,
    VehicleSystemCollection vehicleSystemCollection,
    WaterTrapDrawingSystem waterTrapDrawingSystem,
    WaterTrapUpdateSystem waterTrapUpdateSystem) : GameScreen(game)
{
    private int _currentLevel;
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
        // Save the current level, we can use this to check if the
        // level has changed and we need to reset the world.
        _currentLevel = levelService.CurrentLevel;

        // Add systems        
        _world = new WorldBuilder()

            // First add the physics system so that all the other systems can use it.
            .AddSystem(physicsSystem)

            // Add the map initialisation system so that the map details are available
            // to the other systems. This system will also create the map boundaries in
            // the physics simulation.
            .AddSystem(mapLoadingSystem)
            .AddSystem(groundLevelMapInitialisationSystem)
            .AddSystem(upperLevelMapInitialisationSystem)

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

            // Add the tyre marks update system after the vehicle systems.
            .AddSystem(tyreMarksUpdateSystem)

            // Add the ramp update system after the vehicle systems. This is because
            // the ramp update system needs to know the state of the vehicles.
            .AddSystem(rampUpdateSystem)

            // Add a more update systems.
            .AddSystem(obstacleSystem)
            .AddSystem(waterTrapUpdateSystem)
            .AddSystem(oilSpillUpdateSystem)
            .AddSystem(stickyPatchUpdateSystem)

            // Add the respawn system which will handle respawning vehicles that
            // have 'died' or are otherwise in a state that requires respawning.
            .AddSystem(repawnSystem)

            // Add the ground level map drawing system as its the first thing that should
            // be drawn on the screen, before any sprites are drawn.
            .AddSystem(groundLevelTransitionSystem)
            .AddSystem(groundLevelMapDrawingSystem)
            .AddSystem(rampDrawingSystem)
            .AddSystem(waterTrapDrawingSystem)
            .AddSystem(oilSpillDrawingSystem)
            .AddSystem(stickyPatchDrawingSystem)

            // Add the ground level sprite drawing system last so that it draws on top of
            // everything else including the ground level map.
            .AddSystem(spriteShadowDrawingSystem)
            .AddSystem(tyreMarksDrawingSystem) // Maybe need an upper level tyre marks drawing system as well, but for now we will just use the ground level one.
            .AddSystem(groundLevelSpriteDrawingSystem)

            // Add the upper level systems. We add these after the ground level systems so
            // that the upper level is drawn on top of the ground level.
            .AddSystem(upperLevelTransitionSystem)
            .AddSystem(upperLevelMapDrawingSystem)
            .AddSystem(bridgeDrawingSystem)
            .AddSystem(upperLevelSpriteDrawingSystem)

            // Add the camera system last so that it can adjust the camera position based on
            // the player position after all the other systems have run.
            .AddSystem(cameraSystem)

            // Add the level completion system last so that it can check if the player has
            // completed the level after all the other systems have run.
            .AddSystem(levelCompletionSystem)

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

        // Check to see if we've completed the level, we want to show the level completion
        // screen if we've completed it, but we also want to keep the gameplay screen active
        // so we can still see the world and any celebrations going on in the background ;-)
        if (levelService.LevelCompleted && IsActive)
        {
            // Level is finished, but keep the gameplay screen going
            // whilst showing level completion screen.
            DrawWhenInactive = true;
            UpdateWhenInactive = true;

            // Show the finish level screen.
            screenManager.ShowScreen(finishedLevelScreen);
        }

        // Check to see if the level has changed since we last checked, if
        // it has then we need to reset the world and load any new level content.
        if (_currentLevel != levelService.CurrentLevel)
        {
            // The level has changed, we need to reset the
            // world and load the new level content.
            UnloadContent();
            LoadContent();
        }
    }
}
