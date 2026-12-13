using Microsoft.Xna.Framework;
using MonoGame.Extended.ECS.Systems;
using WreckitLeague.Core.Levels;
using WreckitLeague.Core.Physics;
using World = MonoGame.Extended.ECS.World;

namespace WreckitLeague.Core.Map;

/// <summary>
/// ECS system that initialises the map for a screen: loads the tilemap and builds the physics boundary around 
/// it. Note that this system is only intended to be used once per screen, and should be disposed of after use. It
/// should not contain any draw or update logic, that should be handled by other systems.
/// </summary>
internal class MapLoadingSystem(LevelService levelService, MapService mapService, PhysicsService physicsService) : ISystem
{
    /// <inheritdoc />
    public void Dispose() { }

    /// <summary>
    /// Loads the map and creates static edge fixtures along all four sides so vehicles cannot leave the play area.
    /// </summary>
    public void Initialize(World world)
    {
        // Load the map from the current level's map file path.
        mapService.LoadMap(levelService.CurrentLevelMapContentPath);

        // Define the four boundary edges of the map.
        AddMapEdges();
    }

    /// <summary>
    /// Creates one static edge fixture per side of the map, using the map's corner points converted to physics sim units.
    /// </summary>
    private void AddMapEdges()
    {
        // Define the four corners of the map in physics sim units.
        var topLeft = Vector2.Zero;
        var topRight = physicsService.ToSimUnits(mapService.TopRight);
        var bottomLeft = physicsService.ToSimUnits(mapService.BottomLeft);
        var bottomRight = physicsService.ToSimUnits(mapService.BottomRight);

        // Top of the map.
        physicsService.CreateEdgeWithFixture(topLeft, topRight);

        // Left side of the map.
        physicsService.CreateEdgeWithFixture(topLeft, bottomLeft);

        // Right side of the map.
        physicsService.CreateEdgeWithFixture(topRight, bottomRight);

        // Bottom of the map.
        physicsService.CreateEdgeWithFixture(bottomLeft, bottomRight);
    }
}
