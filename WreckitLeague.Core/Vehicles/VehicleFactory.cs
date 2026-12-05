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
using WreckitLeague.Core.Map.Jumps;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Shared;
using WreckitLeague.Core.Sprites;
using WreckitLeague.Core.Vehicles.Braking;
using WreckitLeague.Core.Vehicles.Drag;
using WreckitLeague.Core.Vehicles.Engine;
using WreckitLeague.Core.Vehicles.Reversing;
using WreckitLeague.Core.Vehicles.Steering;

namespace WreckitLeague.Core.Vehicles;

/// <summary>
/// Creates and configures vehicle entities with components, sprites, and physics bodies.
/// </summary>
internal class VehicleFactory : IFactory
{
    private readonly ContentManager _contentManager;
    private readonly Texture2DAtlas _spriteAtlas;
    private readonly VehicleConfigurations _vehicleConfigurations;
    private readonly PhysicsService _physicsService;

    public VehicleFactory(ContentManager contentManager, PhysicsService physicsService)
    {
        _contentManager = contentManager;
        _physicsService = physicsService;

        // Load the vehicle properties file and the texture atlas
        _vehicleConfigurations = _contentManager.Load<VehicleConfigurations>("Vehicles/vehicle-configurations");
        _spriteAtlas = _contentManager.Load<Texture2DAtlas>("Vehicles/vehicle-atlas");
    }

    /// <summary>
    /// Creates a configured vehicle entity at the specified position.
    /// </summary>
    /// <param name="entity">The entity to configure as a vehicle.</param>
    /// <param name="position">The position at which to create the vehicle.</param>
    /// <param name="vehicleType">The type of vehicle configuration to apply.</param>
    /// <returns>The configured vehicle entity.</returns>
    public Entity Create(Entity entity, Vector2 position, VehicleType vehicleType)
    {
        // Attach the necessary components to the entity, add them in alphabetical
        // order to make it easier to find them later.
        entity.Attach(new AngularDragComponent());
        entity.Attach(new BrakeComponent());
        entity.Attach(new DriftComponent());
        entity.Attach(new DriverInputComponent());
        entity.Attach(new EngineComponent());
        entity.Attach(new EntityStateComponent());
        entity.Attach(new JumpComponent());
        entity.Attach(new LinearDragComponent());
        entity.Attach(new RampCollisionComponent());
        entity.Attach(new ReverseComponent());
        entity.Attach(new RigidBodyComponent());
        entity.Attach(new SpriteComponent());
        entity.Attach(new SpriteShadowComponent());
        entity.Attach(new SteeringComponent());
        entity.Attach(new Transform2());

        // Get the properties for the specified vehicle.
        var regionName = vehicleType.ToString().ToLower();
        var regionFrame = "001";

        var vehicleConfiguration = _vehicleConfigurations
            .Vehicles
            .Where(configuration => configuration.Name == regionName)
            .Single();

        // Configure the angular drag component.
        var angularDragComponent = entity.Get<AngularDragComponent>();
        angularDragComponent.Drag = vehicleConfiguration.AngularDrag;
        angularDragComponent.RateOfChange = _vehicleConfigurations.AngularDragRateOfChange;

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
        linearDragComponent.RateOfChange = _vehicleConfigurations.LinearDragRateOfChange;

        // Configure the reverse component.
        var reverseComponent = entity.Get<ReverseComponent>();
        reverseComponent.ReversePower = vehicleConfiguration.ReversePower;
        reverseComponent.MaxReverseSpeed = vehicleConfiguration.MaxReversingSpeed;

        // Configure the sprite component.        
        var spriteComponent = entity.Get<SpriteComponent>();
        spriteComponent.Sprite = _spriteAtlas.CreateSprite(regionName + "/" + regionFrame);
        spriteComponent.IsGroundLevel = true;

        // Configure a sprite shadow.
        var spriteShadowComponent = entity.Get<SpriteShadowComponent>();
        spriteShadowComponent.Sprite = _spriteAtlas.CreateSprite(regionName + "/" + regionFrame);
        spriteShadowComponent.Sprite.Color = new(Color.Black, 0.5f);
        spriteComponent.IsGroundLevel = true;

        // Configure the steering component.
        var steeringComponent = entity.Get<SteeringComponent>();
        steeringComponent.TurnSpeed = vehicleConfiguration.TurnSpeed;

        // Create the physics body for this vehicle.
        var body = _physicsService.CreateBody(_physicsService.ToSimUnits(position), 0, BodyType.Dynamic);
        body.Mass = vehicleConfiguration.Mass;
        body.Rotation = MathHelper.ToRadians(270);

        var fixture = body.CreateRectangle(
            width: _physicsService.ToSimUnits(spriteComponent.Sprite.Size.X),
            height: _physicsService.ToSimUnits(spriteComponent.Sprite.Size.Y),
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

        return entity;
    }
}
