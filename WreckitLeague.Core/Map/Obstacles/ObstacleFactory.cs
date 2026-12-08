using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.Graphics;
using nkast.Aether.Physics2D.Dynamics;
using nkast.Aether.Physics2D.Dynamics.Contacts;
using System;
using System.Linq;
using WreckitLeague.ContentReaders.Obstacles;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Map.Collisions;
using WreckitLeague.Core.Map.Ramps;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Shared;
using WreckitLeague.Core.Sprites;
using WreckitLeague.Core.Vehicles.Jumping;

namespace WreckitLeague.Core.Map.Obstacles;

/// <summary>
/// Creates and manages obstacle entities.
/// </summary>
/// <param name="contentManager">Loads obstacle textures and related content assets.</param>
/// <param name="physicsService">Creates and manages obstacle physics bodies.</param>
internal class ObstacleFactory(ContentManager contentManager, PhysicsService physicsService) : IFactory
{
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<ObstacleComponent> _obstacleMapper = default!;

    /// <summary>
    /// Creates an obstacle entity at the specified position.
    /// </summary>
    /// <param name="entity">The entity to configure as an obstacle.</param>
    /// <param name="position">The position of the obstacle in world units.</param>
    /// <param name="obstacleType">The type of obstacle to create.</param>
    /// <param name="destructionImpulseThreshold">The impulse threshold at which the obstacle can be destroyed.</param>
    /// <returns>The configured obstacle entity.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="obstacleType"/> is not supported.</exception>
    public Entity CreateObstacle(Entity entity, Vector2 position, ObstacleType obstacleType, float destructionImpulseThreshold = 15f)
    {
        // Load the obstacle properties file and the texture atlas
        var configurations = contentManager.Load<ObstacleConfigurations>("Obstacles/obstacle-configurations");
        var spriteAtlas = contentManager.Load<Texture2DAtlas>("Obstacles/obstacle-atlas");

        // Get the properties for the specified obstacle.
        var regionName = obstacleType.ToString().ToLower();
        var regionFrame = "001";

        var obstacleConfiguration = configurations
            .Configurations
            .Where(configuration => configuration.Name == regionName)
            .Single();

        // We add an EntityStateComponent to obstacles so that we
        // can track their state (e.g., alive, dead) and manage
        // their lifecycle.
        entity.Attach(new EntityStateComponent());

        // We add a HazardCollisionComponent to obstacles so
        // that they can interact with hazards like oil slicks
        // or sticky traps and so on.
        //entity.Attach(new HazardCollisionComponent());

        // We add a JumpComponent to obstacles so that they
        // can interact with ramps/jumps.
        entity.Attach(new JumpComponent());

        // We add an ObstacleComponent to obstacle entities so that
        // they can be easily identified as obstacles.
        entity.Attach(new ObstacleComponent());

        // Add a RampCollisionComponent to obstacles so that
        // they can interact with ramps/jumps.
        entity.Attach(new RampCollisionComponent());

        // Add the necessary components for physics interactions.
        entity.Attach(new RigidBodyComponent());

        // Add the necessary components for rendering and positioning.
        entity.Attach(new SpriteComponent());
        entity.Attach(new Transform2());

        // Configure the obstacle component with the specified destruction impulse threshold and type.
        var obstacleComponent = entity.Get<ObstacleComponent>();
        obstacleComponent.DestructionImpulseThreshold = destructionImpulseThreshold;
        obstacleComponent.ObstacleType = obstacleType;

        // Configure the sprite component.        
        var spriteComponent = entity.Get<SpriteComponent>();
        spriteComponent.Sprite = spriteAtlas.CreateSprite(regionName + "/" + regionFrame);
        spriteComponent.IsGroundLevel = true;

        // Setup physics for the obstacle. This is a dynamic body that can be pushed around and destroyed.
        var rigidBody = physicsService.World.CreateBody(physicsService.ToSimUnits(position), 0, BodyType.Dynamic);

        // Give it a random rotation.
        var rand = new Random();
        rigidBody.Rotation = MathHelper.ToRadians(rand.NextSingle(0, 359));

        // Set some other stuff for the body.
        rigidBody.Mass = obstacleConfiguration.Mass;
        rigidBody.AngularDamping = obstacleConfiguration.AngularDamping;
        rigidBody.LinearDamping = obstacleConfiguration.LinearDamping;

        var fixture = rigidBody.CreateRectangle(
            width: physicsService.ToSimUnits(spriteComponent.Sprite.Size.X),
            height: physicsService.ToSimUnits(spriteComponent.Sprite.Size.Y),
            density: obstacleConfiguration.Density,
            offset: Vector2.Zero);

        fixture.Restitution = obstacleConfiguration.Restitution;
        fixture.Tag = EntityType.None;
        fixture.CollisionCategories = MapObjectCollisionCategory.GroundLevelObjectsCollisionCategory;
        fixture.CollidesWith = Category.All & ~MapObjectCollisionCategory.UpperLevelObjectsCollisionCategory;
        fixture.AfterCollision += AfterCollision;

        // Now configure the physics body component.
        var rigidBodyComponent = entity.Get<RigidBodyComponent>();
        rigidBodyComponent.Body = rigidBody;
        rigidBodyComponent.Body.Tag = new RigidBodyTag
        {
            EntityType = EntityType.Obstacle,
            ParentEntity = entity
        };

        return entity;
    }

    /// <summary>
    /// Destroys an obstacle and removes it from the physics world.
    /// </summary>
    /// <remarks>Removes the obstacle's collision event handler before removing it from the physics
    /// world.</remarks>
    /// <param name="body">The obstacle body to destroy.</param>
    public void DestroyObstacle(Body body)
    {
        // Obstacles should only have a single fixture so we can remove the event handler
        // from the first fixture in the fixture list.
        body.FixtureList[0].AfterCollision -= AfterCollision;

        // Now we can safely remove the body...
        physicsService.World.Remove(body);
    }

    /// <summary>
    /// Initializes the entity state and obstacle component mappers.
    /// </summary>
    /// <param name="mapperService">The component mapper service used to obtain the entity state and obstacle mappers.</param>
    public void Initialise(IComponentMapperService mapperService)
    {
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _obstacleMapper = mapperService.GetMapper<ObstacleComponent>();
    }

    /// <summary>
    /// Handles post-collision logic for an obstacle, determining whether it should be marked 
    /// for destruction based on collision impulses and momentum.
    /// </summary>
    /// <remarks>
    /// This method evaluates the total normal impulse, linear momentum, angular 
    /// momentum, and relative momentum to decide if the obstacle should be destroyed. It 
    /// ensures that the obstacle entity has not already been destroyed before updating 
    /// its state.
    /// </remarks>
    /// <param name="sender">The fixture representing the obstacle involved in the collision.</param>
    /// <param name="other">The fixture representing the other body involved in the collision.</param>
    /// <param name="contact">The contact information for the collision, including details about the contact point.</param>
    /// <param name="impulse">The contact velocity constraint containing the normal impulse values at the contact point.</param>
    private void AfterCollision(Fixture sender, Fixture other, Contact contact, ContactVelocityConstraint impulse)
    {
        // Don't bother if the body tag hasn't been set correctly...
        if (sender.Body.Tag is not RigidBodyTag obstacleBodyTag)
            return;

        // Skip if this for some reason isn't an obstacle.
        if (obstacleBodyTag.EntityType != EntityType.Obstacle)
            return;

        // Just incase entity has already been destroyed...
        if (!_obstacleMapper.Has(obstacleBodyTag.ParentEntity.Id))
            return;

        // In this Aether variant, impulse.Normal is a Vector2:
        //  X = normal impulse at contact point 0
        //  Y = normal impulse at contact point 1        
        var normalImpulseTotal = 0f;

        if (impulse.normal.X > 0f) normalImpulseTotal += impulse.normal.X;
        if (impulse.normal.Y > 0f) normalImpulseTotal += impulse.normal.Y;

        // Decide if we should destroy the obstacle. Start with the contact impulse.
        var obstacleComponent = _obstacleMapper.Get(obstacleBodyTag.ParentEntity.Id);
        var shouldDestroy = normalImpulseTotal >= obstacleComponent.DestructionImpulseThreshold;

        // If the contact impulse wasn't over the threshold, also consider other ways
        // the body can "feel" force: sustained velocity/momentum and relative
        // velocities with other bodies. These help catch cases where an obstacle
        // is being crushed/pushed between bodies without a single large collision
        // impulse.
        if (!shouldDestroy)
        {
            // Approximate linear momentum (mass * speed).
            var linearMomentum = sender.Body.Mass * sender.Body.LinearVelocity.Length();

            // Approximate angular momentum using mass as a proxy for rotational
            // inertia. This is a simple heuristic to detect strong spins.
            var angularMomentum = Math.Abs(sender.Body.Mass * sender.Body.AngularVelocity);

            // Consider relative momentum between the other body and this body.
            var relativeMomentum = 0f;

            if (other?.Body is not null)
            {
                var rel = other.Body.LinearVelocity - sender.Body.LinearVelocity;
                relativeMomentum = sender.Body.Mass * rel.Length();
            }

            // If any of these exceed the threshold, mark this obstacle for destruction.
            shouldDestroy = linearMomentum >= obstacleComponent.DestructionImpulseThreshold
                || angularMomentum >= obstacleComponent.DestructionImpulseThreshold
                || relativeMomentum >= obstacleComponent.DestructionImpulseThreshold;
        }

        // Do we destroy this obstacle?
        if (shouldDestroy)
        {
            // Just incase entity has already been destroyed...
            if (!_entityStateMapper.Has(obstacleBodyTag.ParentEntity.Id))
                return;

            // Set this obstacle's state to dead (or maybe dying if we want to implement that).
            var entityStateComponent = _entityStateMapper.Get(obstacleBodyTag.ParentEntity.Id);
            entityStateComponent.State = EntityState.Dead;
        }
    }
}
