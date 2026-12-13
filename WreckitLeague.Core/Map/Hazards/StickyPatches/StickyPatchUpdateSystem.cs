using Microsoft.Xna.Framework;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using nkast.Aether.Physics2D.Dynamics;
using nkast.Aether.Physics2D.Dynamics.Contacts;
using System;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Extensions;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Vehicles.Steering;

namespace WreckitLeague.Core.Map.Hazards.StickyPatches;

/// <summary>
/// Processes sticky patch collisions and applies slipping and reduced grip to entities.
/// </summary>
/// <param name="hazardFactory">Creates hazards for the sticky patch collision objects in the current map.</param>
/// <param name="mapService">Provides the sticky patch collision objects in the current map.</param>
internal class StickyPatchUpdateSystem(HazardFactory hazardFactory, MapService mapService) : EntityProcessingSystem(Aspect.All(
    typeof(EntityStateComponent),
    typeof(StickyPatchCollisionComponent),
    typeof(RigidBodyComponent)))
{
    private ComponentMapper<DriftComponent> _driftMapper = default!;
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<StickyPatchCollisionComponent> _stickyPatchCollisionMapper = default!;
    private readonly Random _rand = new();
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;

    /// <summary>
    /// Initializes component mappers and creates sticky patch hazards for the current map.
    /// </summary>
    /// <param name="mapperService">The service that provides component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        // Get component mappers.
        _driftMapper = mapperService.GetMapper<DriftComponent>();
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _stickyPatchCollisionMapper = mapperService.GetMapper<StickyPatchCollisionComponent>();
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();

        // Create the sticky patch hazards in the current map.
        foreach (var stickyPatch in mapService.StickyPatchCollisionObjects)
            hazardFactory.CreateHazard(stickyPatch, HazardType.StickyPatch, OnCollisionWithStickyPatch, OnSeparationFromStickyPatch);
    }

    /// <summary>
    /// Processes an entity's sticky patch collision state. Any entity that has the StickyPatchCollisionComponent 
    /// will be processed here, and if it is colliding with a sticky patch, it will be made to slip and spin.
    /// </summary>
    /// <param name="gameTime">Provides the timing information for the current game update.</param>
    /// <param name="entityId">Identifies the entity to process.</param>
    public override void Process(GameTime gameTime, int entityId)
    {
        // Skip if the entity is already in the process of dying, or is dead.
        if (_entityStateMapper.IsDying(entityId) || _entityStateMapper.IsDead(entityId))
            return;

        // Skip if this entity is jumping
        //if (IsJumping(entityId))
        //    continue;

        // Otherwise, if the entity is still alive and has hit a sticky patch...
        var stickyPatchCollisionComponent = _stickyPatchCollisionMapper.Get(entityId);

        if (stickyPatchCollisionComponent.IsColliding)
            SlowDownMovement(entityId);
    }

    /// <summary>
    /// This is called (for a sensor) only once when a body collides with an 
    /// sticky patch. In here we determine where the body first entered the sensor.
    /// </summary>
    /// <param name="stickyPatchFixture">The physics 'sensor' for the sticky patch.</param>
    /// <param name="other">The body colliding with the fixture.</param>
    /// <param name="contact">Contact details for the collision.</param>
    /// <returns>Return value is ignored for a sensor, either true or false is fine, but by convention this will return true.</returns>
    private bool OnCollisionWithStickyPatch(Fixture stickyPatchFixture, Fixture other, Contact contact)
    {
        // Don't bother if the fixture tag hasn't been set correctly...
        if (stickyPatchFixture.Tag is not HazardBodyTag hazard)
            return false;

        // If for some reason this fixture is not a sticky patch, just return...
        if (hazard.HazardType != HazardType.StickyPatch)
            return false;

        // Don't bother if the body tag hasn't been set correctly for the
        // colliding body (this shouldn't happen, but just incase its not
        // been set correctly when the body was first created).
        if (other.Body.Tag is not RigidBodyTag bodyTag)
            return false;

        // Don't bother if the entity is jumping...
        //if (IsJumping(bodyTag.ParentEntity.Id))
        //    return false;

        // If the entity is in the process of dying, do nothing, just return...
        if (_entityStateMapper.IsDying(bodyTag.ParentEntity.Id))
            return false;

        // Return if for some reason this entity is missing the sticky patch
        // collision component. Although this shouldn't happen really.
        if (!_stickyPatchCollisionMapper.Has(bodyTag.ParentEntity.Id))
            return false;

        // Otherwise, flag the entity as colliding with the sticky patch, and
        // then lastly, return true to indicate that the collision has been handled.
        var stickyPatchCollisionComponent = _stickyPatchCollisionMapper.Get(bodyTag.ParentEntity.Id);
        stickyPatchCollisionComponent.IsColliding = true;

        return true;
    }

    /// <summary>
    /// This is called only once when a body exits the sticky patch.
    /// </summary>
    /// <param name="stickyPatchFixture">The physics 'sensor' for the sticky patch.</param>
    /// <param name="other">The body colliding with the sticky patch.</param>
    /// <param name="contact">Contact details for the collision.</param>    
    private void OnSeparationFromStickyPatch(Fixture stickyPatchFixture, Fixture other, Contact contact)
    {
        // Return if the body tag is not populated (this shouldn't happen, but
        // just incase its not been set correctly when the body was first created)        
        if (other.Body.Tag is not RigidBodyTag bodyTag)
            return;

        // If the entity is dying, just return...
        if (_entityStateMapper.IsDying(bodyTag.ParentEntity.Id))
            return;

        // Get the sticky patch collision component and reset the IsColliding flag
        // to false, since the entity has now exited the sticky patch.
        var stickyPatchCollisionComponent = _stickyPatchCollisionMapper.Get(bodyTag.ParentEntity.Id);
        stickyPatchCollisionComponent.IsColliding = false;

        // For vehicles...
        if (bodyTag.EntityType == EntityType.Vehicle)
        {
            // Reset the grip/drift now we're out of the sticky patch.
            var driftComponent = _driftMapper.Get(bodyTag.ParentEntity.Id);
            driftComponent.DriftFactor = driftComponent.DefaultDriftFactor;
        }
    }

    /// <summary>
    /// Slow the entity down like its moving through treacle.
    /// </summary>
    /// <param name="entityId">The id of the entity.</param>
    private void SlowDownMovement(int entityId)
    {
        var rigidBodyComponent = _rigidBodyMapper.Get(entityId);
        rigidBodyComponent.Body.LinearDamping = 10f;
    }
}
