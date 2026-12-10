using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using nkast.Aether.Physics2D.Dynamics;
using nkast.Aether.Physics2D.Dynamics.Contacts;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Map.Ramps;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Respawning;
using WreckitLeague.Core.Vehicles.Jumping;

namespace WreckitLeague.Core.Map.Water;

/// <summary>
/// Updates entities that collide with water traps.
/// </summary>
/// <param name="mapService">Provides the water-trap collision objects defined by the current map.</param>
/// <param name="waterSplashFactory">Creates water-splash effects for entities that sink.</param>
/// <param name="waterTrapFactory">Creates water-trap entities and registers their collision handlers.</param>
internal class WaterTrapUpdateSystem(MapService mapService, WaterSplashFactory waterSplashFactory, WaterTrapFactory waterTrapFactory) : EntityProcessingSystem(Aspect.All(
    typeof(WaterTrapCollisionComponent)))
{
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<JumpComponent> _jumpMapper = default!;
    private ComponentMapper<RampCollisionComponent> _rampCollisionMapper = default!;
    private ComponentMapper<RespawnComponent> _respawnMapper = default!;
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;
    private ComponentMapper<Transform2> _transformMapper = default!;
    private ComponentMapper<WaterTrapCollisionComponent> _waterTrapCollisionMapper = default!;

    public override void Initialize(IComponentMapperService mapperService)
    {
        // Get component mappers.        
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _jumpMapper = mapperService.GetMapper<JumpComponent>();
        _rampCollisionMapper = mapperService.GetMapper<RampCollisionComponent>();
        _respawnMapper = mapperService.GetMapper<RespawnComponent>();
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();
        _transformMapper = mapperService.GetMapper<Transform2>();
        _waterTrapCollisionMapper = mapperService.GetMapper<WaterTrapCollisionComponent>();

        // Create each water trap defined in the current map.
        foreach (var waterTrap in mapService.WaterTrapCollisionObjects)
            waterTrapFactory.Create(waterTrap, OnCollisionWithWaterTrap);
    }

    /// <summary>
    /// Updates the entity's state based on its dying, jumping, and water-trap conditions.
    /// </summary>
    /// <param name="gameTime">The elapsed game timing information.</param>
    /// <param name="entityId">The identifier of the entity to process.</param>
    public override void Process(GameTime gameTime, int entityId)
    {
        // Skip if the entity is already in the process of dying.
        if (IsDying(entityId))
            return;

        // If the entity has been marked as dead...
        if (IsDead(entityId))
        {
            // Destroy it and skip to the next...
            DestroyEntity(entityId);
            return;
        }

        // Skip if this entity is jumping
        if (IsJumping(entityId))
            return;

        // Otherwise, if the entity is still alive and has hit a water trap...
        var waterTrapCollisionComponent = _waterTrapCollisionMapper.Get(entityId);

        if (waterTrapCollisionComponent.IsColliding)
            SinkInWater(entityId);
    }

    /// <summary>
    /// Determines whether an entity is in the dead state.
    /// </summary>
    /// <param name="entityId">The entity identifier.</param>
    /// <returns><see langword="true"/> if the entity exists and is dead; otherwise, <see langword="false"/>.</returns>
    private bool IsDead(int entityId)
    {
        if (!_entityStateMapper.Has(entityId))
            return false;

        return _entityStateMapper.Get(entityId).State == EntityState.Dead;
    }

    /// <summary>
    /// Determines whether the specified entity is dying.
    /// </summary>
    /// <param name="entityId">The identifier of the entity.</param>
    /// <returns><see langword="true"/> if the entity is in the <see cref="EntityState.Dying"/> state; otherwise, <see
    /// langword="false"/>.</returns>
    private bool IsDying(int entityId)
    {
        if (!_entityStateMapper.Has(entityId))
            return false;

        return _entityStateMapper.Get(entityId).State == EntityState.Dying;
    }

    /// <summary>
    /// Determines whether an entity is jumping or in the process of jumping.
    /// </summary>
    /// <param name="entityId">The identifier of the entity to check.</param>
    /// <returns>true if the entity is jumping or in the process of jumping; otherwise, false.</returns>
    private bool IsJumping(int entityId)
    {
        // If this entity can't jump...
        if (!_jumpMapper.Has(entityId))
            return false;

        // If the entity is still on a ramp, but not yet jumped, we're
        // still going to count them as in the process of jumping
        var rampCollisionComponent = _rampCollisionMapper.Get(entityId);
        if (rampCollisionComponent.CollidingWithRamp is not null)
            return true;

        // If they're not on ramp, but are in the air...
        var jumpComponent = _jumpMapper.Get(entityId);
        return jumpComponent.HeightOffTheGround > 0;
    }

    /// <summary>
    /// This is called only once when a body collides with the water trap.
    /// </summary>
    /// <param name="waterTrapFixture">The physics 'sensor' for the water trap.</param>
    /// <param name="otherFixture">The fixture/body colliding with the water trap fixture.</param>
    /// <param name="contact">Contact details for the collision.</param>
    /// <returns>Return value is ignored for a sensor, either true or false is fine, but by convention this will return true.</returns>
    private bool OnCollisionWithWaterTrap(Fixture waterTrapFixture, Fixture otherFixture, Contact contact)
    {
        // If the body tag hasn't been set correctly in the
        // physics body that is colliding with the water trap, then skip
        // the rest of this method. All other physics bodies that collide
        // with the water trap should have a tag of type RigidBodyTag!
        if (otherFixture.Body.Tag is not RigidBodyTag bodyCollidingWithThisWaterTrap)
            return false;

        // This shouldn't happen, but just in case... Skip if the fixture
        // tag hasn't been set correctly for the water trap. Since all
        // water trap fixtures should have this particular tag!
        if (waterTrapFixture.Tag is not WaterTrapFixtureTag)
            return false;

        // If the entity that is colliding with the water (e.g. a vehicle) is
        // in the process of dying, do nothing, just return...
        if (IsDying(bodyCollidingWithThisWaterTrap.ParentEntity.Id))
            return false;

        // Skip if the entity colliding with the water is
        // jumping, since an entity can't sink while jumping.
        if (IsJumping(bodyCollidingWithThisWaterTrap.ParentEntity.Id))
            return false;

        // Skip if for some reason the entity that is colliding with the water
        // trap is missing the water collision component. Since that means it
        // can't be processed in the update loop of this system, and should be
        // ignored for water trap collisions.
        if (!_waterTrapCollisionMapper.Has(bodyCollidingWithThisWaterTrap.ParentEntity.Id))
            return false;

        // Otherwise, flag in the entity's water trap collision component that
        // it is colliding with a water trap, and thus it should be processed
        // in the update loop of this system to make it sink in the water.
        var waterTrapCollisionComponent = _waterTrapCollisionMapper.Get(bodyCollidingWithThisWaterTrap.ParentEntity.Id);
        waterTrapCollisionComponent.IsColliding = true;

        return true;
    }

    /// <summary>
    /// Makes the entity sink in the water.
    /// </summary>
    /// <remarks>
    /// If the entity is a vehicle it also then respawns them at the closest waypoint.
    /// </remarks>
    /// <param name="entityId">The id of the entity to sink (and possibly respawn).</param>    
    private void SinkInWater(int entityId)
    {
        // Ignore if this entity is already dying...
        if (IsDying(entityId))
            return;

        // Create a water splash animation at this position.
        var transformComponent = _transformMapper.Get(entityId);
        waterSplashFactory.CreateWaterSplash(CreateEntity(), transformComponent.Position);

        // Indicate that this entity is dying.
        var entityStateComponent = _entityStateMapper.Get(entityId);
        entityStateComponent.State = EntityState.Dying;

        // Reset all physics forces for this entities rigid body etc...
        var rigidBodyComponent = _rigidBodyMapper.Get(entityId);
        rigidBodyComponent.Body.ResetDynamics();

        // Try and get the 'tag' for this physics body. If the tag is not set correctly, then
        // we can't determine what type of entity this is, so just return. It is the responsibility
        // of the entity (or what created it) that is colliding with the water trap to have a tag
        // of type RigidBodyTag so we can determine what type of entity it is (e.g. vehicle, player, etc.)
        // and handle it accordingly.
        if (rigidBodyComponent.Body.Tag is not RigidBodyTag bodyTag)
            return;

        // For vehicles we want to set a respawn point after they sink. For other entities, we
        // might want to handle them differently and maybe don't need to set a respawn point. Note
        // that if the entity does NOT have a respawn component, then we can't set a respawn point for
        // it, so it will not respawn!
        if (bodyTag.EntityType == EntityType.Vehicle && _respawnMapper.Has(entityId))
        {
            // Set the respawn point...
            var respawnComponent = _respawnMapper.Get(entityId);
            respawnComponent.RespawnPosition = mapService.SpawnPositions[0];
        }
    }
}
