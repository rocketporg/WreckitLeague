using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Physics;

namespace WreckitLeague.Core.Respawning;

/// <summary>
/// Updates entities that are queued for respawning.
/// </summary>
/// <param name="physicsService">Converts respawn positions from game units to physics simulation units.</param>
internal class RepawnSystem(PhysicsService physicsService) : EntityUpdateSystem(Aspect.All(
    typeof(EntityStateComponent),
    typeof(RespawnComponent)))
{
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<RespawnComponent> _respawnMapper = default!;
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;

    /// <summary>
    /// Initializes component mappers used by the respawn system.
    /// </summary>
    /// <param name="mapperService">The service used to obtain component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _respawnMapper = mapperService.GetMapper<RespawnComponent>();
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();
    }

    /// <summary>
    /// Updates respawning entities, counts down respawn timers, and restores entities to their requested positions.
    /// </summary>
    /// <param name="gameTime">Provides the elapsed time used to update respawn timers.</param>
    public override void Update(GameTime gameTime)
    {
        var deltaTime = gameTime.GetElapsedSeconds();

        foreach (var entityId in ActiveEntities)
        {
            // Get the components for this entity.
            var respawnComponent = _respawnMapper.Get(entityId);
            var entityStateComponent = _entityStateMapper.Get(entityId);

            // If a respawn was requested and the entity is not already
            // respawning, then start the respawn.
            if (respawnComponent.RespawnPosition is not null &&
                entityStateComponent.State != EntityState.Respawning)
            {
                // Mark as respawning and disable physics.
                entityStateComponent.State = EntityState.Respawning;

                var rigidBodyComponent = _rigidBodyMapper.Get(entityId);
                rigidBodyComponent.Body.Enabled = false;

                // Move the requested position into the pending fields and
                // start the countdown.
                respawnComponent.PendingRespawnPosition = respawnComponent.RespawnPosition;
                respawnComponent.RespawnPosition = null;
                respawnComponent.RemainingRespawnTime = respawnComponent.RespawnDelayInSeconds;
            }

            // If this entity is currently respawning, count down the remaining time
            // and perform the respawn when the timer reaches zero.
            if (entityStateComponent.State == EntityState.Respawning &&
                respawnComponent.PendingRespawnPosition is not null)
            {
                // Count down the remaining time.
                respawnComponent.RemainingRespawnTime -= deltaTime;

                if (respawnComponent.RemainingRespawnTime <= 0f)
                {
                    // Perform the final respawn on the main thread where all
                    // game objects are valid / not disposed.
                    entityStateComponent.State = EntityState.Alive;

                    var rigidBodyComponent = _rigidBodyMapper.Get(entityId);
                    rigidBodyComponent.Body.Enabled = true;
                    rigidBodyComponent.Body.SetTransform(
                        position: physicsService.ToSimUnits(respawnComponent.PendingRespawnPosition.Value),
                        rotation: rigidBodyComponent.Body.Rotation);

                    // Clear pending data.
                    respawnComponent.PendingRespawnPosition = null;
                    respawnComponent.RemainingRespawnTime = 0f;
                }
            }
        }
    }
}
