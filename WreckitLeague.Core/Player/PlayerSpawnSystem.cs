using Microsoft.Xna.Framework;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using WreckitLeague.Core.Vehicles;

namespace WreckitLeague.Core.Player;

/// <summary>
/// Spawns the player's vehicle entity into the ECS world when the system is initialised.
/// </summary>
internal class PlayerSpawnSystem(VehicleFactory vehicleFactory) : EntitySystem(Aspect.All(
    typeof(PlayerComponent)))
{   
    /// <summary>
    /// Creates the player's vehicle entity and attaches the player components to it.
    /// </summary>
    /// <param name="mapperService">The component mapper service used by the entity system.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        // Clear any existing player entities.
        foreach (var entityId in ActiveEntities) 
            DestroyEntity(entityId);

        // First get the player spawn positions from the map
        //var spawnPositions = _mapService.SpawnPositions;
        //var spawnPosition = spawnPositions[0];

        // Add 'standard' vehicle components to the player entity.
        var entity = vehicleFactory.Create(CreateEntity(), new Vector2(500, 500), VehicleType.RedCar);
        entity.Attach(new PlayerComponent());
    }
}
