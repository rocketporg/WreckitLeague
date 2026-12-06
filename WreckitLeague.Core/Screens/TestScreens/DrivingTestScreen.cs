using Microsoft.Xna.Framework;
using MonoGame.Extended.ECS;
using MonoGame.Extended.Screens;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Player;
using WreckitLeague.Core.Shared;
using WreckitLeague.Core.Sprites;
using WreckitLeague.Core.Vehicles;

namespace WreckitLeague.Core.Screens.TestScreens;

/// <summary>
/// A test screen for driving a vehicle around without a map, used to verify the
/// physics and player input systems in isolation.
/// </summary>
internal class DrivingTestScreen(
    CustomRenderTarget customRenderTarget,
    GameMain game,
    GroundLevelSpriteDrawingSystem groundLevelSpriteDrawingSystem,
    PhysicsSystem physicsSystem,
    PlayerInputSystem playerInputSystem,
    PlayerSpawnSystem playerSpawnSystem,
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
        // Add systems        
        _world = new WorldBuilder()

            // First add the physics system so that all the other systems can use it.
            .AddSystem(physicsSystem)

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

            // Add the ground level sprite drawing system last so that it draws on top
            // of everything else.
            .AddSystem(groundLevelSpriteDrawingSystem)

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
    }
}
