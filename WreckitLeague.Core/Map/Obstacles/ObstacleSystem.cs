using Microsoft.Xna.Framework;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Physics;

namespace WreckitLeague.Core.Map.Obstacles;

/// <summary>
/// Manages obstacle entities and removes them from the physics simulation when they are destroyed.
/// </summary>
/// <param name="mapService">Provides the map-defined obstacle positions.</param>
/// <param name="obstacleFactory">Creates and destroys obstacle entities.</param>
internal class ObstacleSystem(MapService mapService, ObstacleFactory obstacleFactory) : EntityProcessingSystem(Aspect.All(
    typeof(EntityStateComponent),
    typeof(ObstacleComponent)))
{
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;

    /// <summary>
    /// Initializes component mappers, obstacle factories, and map-defined box obstacles.
    /// </summary>
    /// <param name="mapperService">The service used to obtain component mappers and initialize the obstacle factory.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        // Get component mappers        
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();

        // Initialise factories
        obstacleFactory.Initialise(mapperService);

        // Create each box obstacle defined in the current map.
        foreach (var boxPosition in mapService.Boxes)
            obstacleFactory.CreateObstacle(CreateEntity(), boxPosition, ObstacleType.Box);
    }

    /// <summary>
    /// Processes an obstacle entity and removes it when it is dead.
    /// </summary>
    /// <remarks>Removes the obstacle from the physics simulation and destroys the entity.</remarks>
    /// <param name="gameTime">The elapsed game time.</param>
    /// <param name="entityId">The identifier of the obstacle entity.</param>
    public override void Process(GameTime gameTime, int entityId)
    {
        var entityStateComponent = _entityStateMapper.Get(entityId);

        // Destroy any dead entities.
        if (entityStateComponent.State == EntityState.Dead)
        {
            // Remove the obstacle from the physics simulation.
            var rigidBodyComponent = _rigidBodyMapper.Get(entityId);
            obstacleFactory.DestroyObstacle(rigidBodyComponent.Body);

            // Finallyu, remove the entity from the ECS system so we don't process it further...
            DestroyEntity(entityId);
        }
    }
}
