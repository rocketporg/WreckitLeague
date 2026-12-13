using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using nkast.Aether.Physics2D.Dynamics;
using nkast.Aether.Physics2D.Dynamics.Contacts;
using System;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Extensions;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Vehicles.Steering;

namespace WreckitLeague.Core.Map.Hazards.OilSpills;

/// <summary>
/// Processes oil-spill collisions and applies slipping and reduced grip to entities.
/// </summary>
/// <param name="hazardFactory">Creates hazards for the oil-spill collision objects in the current map.</param>
/// <param name="mapService">Provides the oil-spill collision objects in the current map.</param>
internal class OilSpillUpdateSystem(HazardFactory hazardFactory, MapService mapService) : EntityProcessingSystem(Aspect.All(
    typeof(EntityStateComponent),
    typeof(OilSpillCollisionComponent),
    typeof(RigidBodyComponent)))
{
    private ComponentMapper<DriftComponent> _driftMapper = default!;
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<OilSpillCollisionComponent> _oilSpillCollisionMapper = default!;
    private readonly Random _rand = new();
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;

    /// <summary>
    /// Initializes component mappers and creates oil spill hazards for the current map.
    /// </summary>
    /// <param name="mapperService">The service that provides component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        // Get component mappers.
        _driftMapper = mapperService.GetMapper<DriftComponent>();
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _oilSpillCollisionMapper = mapperService.GetMapper<OilSpillCollisionComponent>();
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();

        // Create the oil spill hazards in the current map.
        foreach (var oilSpill in mapService.OilSpillCollisionObjects)
            hazardFactory.CreateHazard(oilSpill, HazardType.OilSpill, OnCollisionWithOilSpill, OnSeparationFromOilSpill);
    }

    /// <summary>
    /// Processes an entity's oil-spill collision state. Any entity that has the OilSpillCollisionComponent 
    /// will be processed here, and if it is colliding with an oil spill, it will be made to slip and spin.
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

        // Otherwise, if the entity is still alive and has hit an oil spill...
        var oilSpillCollisionComponent = _oilSpillCollisionMapper.Get(entityId);

        if (oilSpillCollisionComponent.IsColliding)
            SlipOnOil(entityId);
    }

    /// <summary>
    /// This is called (for a sensor) only once when a body collides with an 
    /// oil spill. In here we determine where the body first entered the sensor.
    /// </summary>
    /// <param name="oilSpillFixture">The physics 'sensor' for the oil spill.</param>
    /// <param name="other">The body colliding with the fixture.</param>
    /// <param name="contact">Contact details for the collision.</param>
    /// <returns>Return value is ignored for a sensor, either true or false is fine, but by convention this will return true.</returns>
    private bool OnCollisionWithOilSpill(Fixture oilSpillFixture, Fixture other, Contact contact)
    {
        // Don't bother if the fixture tag hasn't been set correctly...
        if (oilSpillFixture.Tag is not HazardBodyTag hazard)
            return false;

        // If for some reason this fixture is not an oil spill, just return...
        if (hazard.HazardType != HazardType.OilSpill)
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

        // Return if for some reason this entity is missing the oil spill
        // collision component. Although this shouldn't happen really.
        if (!_oilSpillCollisionMapper.Has(bodyTag.ParentEntity.Id))
            return false;

        // Otherwise, flag the entity as colliding with the oil spill, and
        // then lastly, return true to indicate that the collision has been handled.
        var oilSpillCollisionComponent = _oilSpillCollisionMapper.Get(bodyTag.ParentEntity.Id);
        oilSpillCollisionComponent.IsColliding = true;

        return true;
    }

    /// <summary>
    /// This is called only once when a body exits the oil spill.
    /// </summary>
    /// <param name="oilSpillFixture">The physics 'sensor' for the oil spill.</param>
    /// <param name="other">The body colliding with the oil spill.</param>
    /// <param name="contact">Contact details for the collision.</param>    
    private void OnSeparationFromOilSpill(Fixture oilSpillFixture, Fixture other, Contact contact)
    {
        // Return if the body tag is not populated (this shouldn't happen, but
        // just incase its not been set correctly when the body was first created)        
        if (other.Body.Tag is not RigidBodyTag bodyTag)
            return;

        // If the entity is dying, just return...
        if (_entityStateMapper.IsDying(bodyTag.ParentEntity.Id))
            return;

        // Get the oil spill collision component and reset the IsColliding flag
        // to false, since the entity has now exited the oil spill.
        var oilSpillCollisionComponent = _oilSpillCollisionMapper.Get(bodyTag.ParentEntity.Id);
        oilSpillCollisionComponent.IsColliding = false;

        // For vehicles...
        if (bodyTag.EntityType == EntityType.Vehicle)
        {
            // Reset the grip/drift now we're out of the oil spill.
            var driftComponent = _driftMapper.Get(bodyTag.ParentEntity.Id);
            driftComponent.DriftFactor = driftComponent.DefaultDriftFactor;
        }
    }

    /// <summary>
    /// Makes the entity slip and spin after hitting oil.
    /// </summary>
    /// <param name="entityId">The id of the entity.</param>
    private void SlipOnOil(int entityId)
    {
        // Twitch the entity slightly/randomly.
        var rigidBodyComponent = _rigidBodyMapper.Get(entityId);
        rigidBodyComponent.Body.ApplyTorque(_rand.NextSingle(-155f, 155f));

        // If the body tag hasn't been set, just return...
        if (rigidBodyComponent.Body.Tag is not RigidBodyTag bodyTag)
            return;

        // For vehicles...
        if (bodyTag.EntityType == EntityType.Vehicle)
        {
            // Reduce grip whilst in the oil.
            var driftComponent = _driftMapper.Get(entityId);
            driftComponent.DriftFactor = 1f;
        }
    }
}
