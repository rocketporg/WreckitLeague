using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.Graphics;
using nkast.Aether.Physics2D.Dynamics;
using System.Linq;
using WreckitLeague.ContentReaders.Vehicles;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Map.Collisions;
using WreckitLeague.Core.Map.Hazards.OilSpills;
using WreckitLeague.Core.Map.Hazards.StickyPatches;
using WreckitLeague.Core.Map.Ramps;
using WreckitLeague.Core.Map.Water;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Respawning;
using WreckitLeague.Core.Shared;
using WreckitLeague.Core.Sprites;
using WreckitLeague.Core.Vehicles.Braking;
using WreckitLeague.Core.Vehicles.Drag;
using WreckitLeague.Core.Vehicles.Engine;
using WreckitLeague.Core.Vehicles.Jumping;
using WreckitLeague.Core.Vehicles.Reversing;
using WreckitLeague.Core.Vehicles.Steering;
using WreckitLeague.Core.Vehicles.TyreMarks;

namespace WreckitLeague.Core.Vehicles;

/// <summary>
/// Creates and configures vehicle entities.
/// </summary>
/// <param name="contentManager">Provides access to vehicle configurations and sprite assets.</param>
/// <param name="physicsService">Creates and manages the vehicle's physics body.</param>
/// <param name="tyreMarksService">Creates and manages the vehicle's tyre marks.</param>
internal class VehicleFactory(ContentManager contentManager, PhysicsService physicsService, TyreMarksService tyreMarksService) : IFactory
{
    /// <summary>
    /// Creates a configured vehicle entity at the specified position.
    /// </summary>
    /// <param name="entity">The entity to configure as a vehicle.</param>
    /// <param name="position">The position at which to create the vehicle.</param>
    /// <param name="vehicleType">The type of vehicle configuration to apply.</param>
    /// <returns>The configured vehicle entity.</returns>
    public Entity Create(Entity entity, Vector2 position, VehicleType vehicleType)
    {
        // Load the vehicle properties file and the texture atlas
        var configurations = contentManager.Load<VehicleConfigurations>("Vehicles/vehicle-configurations");
        var spriteAtlas = contentManager.Load<Texture2DAtlas>("Vehicles/vehicle-atlas");

        // Get the properties for the specified vehicle.
        var regionName = vehicleType.ToString().ToLower();
        var regionFrame = "001";

        var vehicleConfiguration = configurations
            .Configurations
            .Where(configuration => configuration.Name == regionName)
            .Single();

        // Attach the angular drag component, which allows the vehicle to experience drag/friction
        // forces in rotational motion. Works with the angular drag system to apply forces to the
        // vehicle's rigid body. Without this component and related systems, the vehicle wouldn't
        // be able to turn or rotate properly when steering or drifting.
        entity.Attach(new AngularDragComponent());

        // Attach the brake component, which works with the braking system to
        // allow the vehicle to slow down and stop. Also works with the handbrake
        // system to allow the vehicle to perform a handbrake turn.
        entity.Attach(new BrakeComponent());

        // The drift component works with the drifting system to allow the vehicle to
        // drift around corners and perform drifting maneuvers. 
        entity.Attach(new DriftComponent());

        // The driver input component works with the input system to allow the player
        // to control the vehicle using keyboard, mouse, or gamepad input.
        entity.Attach(new DriverInputComponent());

        // Attach the engine component, which works with the engine system to allow
        // the vehicle to have power and propulsion.
        entity.Attach(new EngineComponent());

        // Attach the entity state component, which allows the vehicle to have a
        // state machine (e.g., idle, alive, dead, dying etc.) to help manage
        // its behavior.
        entity.Attach(new EntityStateComponent());

        // We need to add the jump component to work with the jump system
        // to allow the vehicle to jump.
        entity.Attach(new JumpComponent());

        // Attach the linear drag component, which allows the vehicle to experience
        // drag/friction forces in straight line motion. Works with the linear drag
        // system to apply forces to the vehicle's rigid body.
        entity.Attach(new LinearDragComponent());

        // Attach the oil spill collision component, which allows the vehicle to
        // collide with oil spills and experience slipping and reduced grip.
        entity.Attach(new OilSpillCollisionComponent());

        // Attach the ramp collision component, which allows the vehicle to
        // interact with ramps in the game world.
        entity.Attach(new RampCollisionComponent());

        // Attach the respawn component, which works with the respawn system to allow
        // the vehicle to respawn at a specified position after a delay.
        entity.Attach(new RespawnComponent());

        // Attach the reverse component, which works with the reversing system
        // to allow the vehicle to move in reverse.
        entity.Attach(new ReverseComponent());

        // Attach the rigid body component, which allows the vehicle to interact with
        // the physics system and respond to forces and collisions.
        entity.Attach(new RigidBodyComponent());

        // Add the sprite and sprite shadow components, which allow the vehicle to be rendered
        // and display a shadow in the game world. The sprite component is used to render the
        // vehicle's texture.
        entity.Attach(new SpriteComponent());
        entity.Attach(new SpriteShadowComponent());

        // Attach the steering component, which allows the vehicle to turn and steer. Works
        // with the steering system to apply forces to the vehicle's rigid body.
        entity.Attach(new SteeringComponent());

        // Attach the sticky patch collision component, which allows the vehicle to get
        // stuck in sticky patches and experience reduced grip and slipping.
        entity.Attach(new StickyPatchCollisionComponent());

        // Attach the transform component, which allows the vehicle to have a position, rotation
        // and scale in the game world. This is used to track position mainly, and for rendering
        // the sprite and sprite shadow components.
        entity.Attach(new Transform2());

        // Attach the tyre marks component, which allows the vehicle to leave tyre marks on the ground.
        entity.Attach(new TyreMarksComponent());

        // Attach the water trap collision component, which allows the vehicle to detect when it
        // is colliding with a water trap. This is used to trigger the sinking behavior when the
        // vehicle enters a water trap area.
        entity.Attach(new WaterTrapCollisionComponent());

        // Configure the angular drag component.
        var angularDragComponent = entity.Get<AngularDragComponent>();
        angularDragComponent.Drag = vehicleConfiguration.AngularDrag;
        angularDragComponent.RateOfChange = configurations.AngularDragRateOfChange;

        // Configure the brake component.
        var brakeComponent = entity.Get<BrakeComponent>();
        brakeComponent.BrakePower = vehicleConfiguration.BrakePower;
        brakeComponent.HandBrakePower = vehicleConfiguration.HandBrakePower;

        // Configure the drift component.
        var driftComponent = entity.Get<DriftComponent>();
        driftComponent.DefaultDriftFactor = vehicleConfiguration.DriftFactor;
        driftComponent.DriftFactor = driftComponent.DefaultDriftFactor;
        driftComponent.DriftSkidThreshold = vehicleConfiguration.DriftSkidThreshold;
        driftComponent.SavedDriftFactor = 0;
        driftComponent.IsDriftingEnabled = true;
        driftComponent.IsSkidding = false;
        driftComponent.SkiddingDriftFactor = vehicleConfiguration.SkiddingDriftFactor;

        // Configure the engine component.
        var engineComponent = entity.Get<EngineComponent>();
        engineComponent.EnginePower = vehicleConfiguration.EnginePower;
        engineComponent.MaxForwardSpeed = vehicleConfiguration.MaxForwardSpeed;

        // Configure the linear drag component.
        var linearDragComponent = entity.Get<LinearDragComponent>();
        linearDragComponent.Drag = vehicleConfiguration.LinearDrag;
        linearDragComponent.RateOfChange = configurations.LinearDragRateOfChange;

        // Configure the reverse component.
        var reverseComponent = entity.Get<ReverseComponent>();
        reverseComponent.ReversePower = vehicleConfiguration.ReversePower;
        reverseComponent.MaxReverseSpeed = vehicleConfiguration.MaxReversingSpeed;

        // Configure the sprite component.        
        var spriteComponent = entity.Get<SpriteComponent>();
        spriteComponent.Sprite = spriteAtlas.CreateSprite(regionName + "/" + regionFrame);
        spriteComponent.IsGroundLevel = true;

        // Configure a sprite shadow.
        var spriteShadowComponent = entity.Get<SpriteShadowComponent>();
        spriteShadowComponent.Sprite = spriteAtlas.CreateSprite(regionName + "/" + regionFrame);
        spriteShadowComponent.Sprite.Color = new(Color.Black, 0.5f);
        spriteComponent.IsGroundLevel = true;

        // Configure the steering component.
        var steeringComponent = entity.Get<SteeringComponent>();
        steeringComponent.TurnSpeed = vehicleConfiguration.TurnSpeed;

        // Create the physics body for this vehicle.
        var body = physicsService.CreateBody(physicsService.ToSimUnits(position), 0, BodyType.Dynamic);
        body.Mass = vehicleConfiguration.Mass;
        body.Rotation = MathHelper.ToRadians(270);

        var fixture = body.CreateRectangle(
            width: physicsService.ToSimUnits(spriteComponent.Sprite.Size.X),
            height: physicsService.ToSimUnits(spriteComponent.Sprite.Size.Y),
            density: vehicleConfiguration.Density,
            offset: Vector2.Zero);

        fixture.Restitution = vehicleConfiguration.Restitution;
        fixture.Tag = EntityType.Vehicle;

        // Start off as on the ground, and ignore collisions with objects on the upper level
        fixture.CollisionCategories = MapObjectCollisionCategory.GroundLevelObjectsCollisionCategory;
        fixture.CollidesWith = Category.All & ~MapObjectCollisionCategory.UpperLevelObjectsCollisionCategory;

        var rigidBodyComponent = entity.Get<RigidBodyComponent>();
        rigidBodyComponent.Body = body;
        rigidBodyComponent.Body.Tag = new RigidBodyTag
        {
            EntityType = EntityType.Vehicle,
            ParentEntity = entity
        };

        // Configure the tyre marks component.
        var skidMarkComponent = entity.Get<TyreMarksComponent>();
        skidMarkComponent.TyreScale = vehicleConfiguration.TyreScale;
        skidMarkComponent.LeftTyre = tyreMarksService.CreateParticleEmitter("left", skidMarkComponent.TyreScale);
        skidMarkComponent.RightTyre = tyreMarksService.CreateParticleEmitter("right", skidMarkComponent.TyreScale);

        return entity;
    }
}
