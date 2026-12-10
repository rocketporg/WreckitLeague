using MonoGame.Extended.Tilemaps;
using nkast.Aether.Physics2D.Dynamics;
using System;
using WreckitLeague.Core.Map.Collisions;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Shared;

namespace WreckitLeague.Core.Map.Water;

internal class WaterTrapFactory(PhysicsService physicsService) : IFactory
{
    /// <summary>
    /// Creates water trap collision edges for the physics simulation.
    /// </summary>
    /// <remarks>Each polygon boundary is represented by a sensor edge fixture.</remarks>    
    /// <param name="waterTrapTilemapObject">The tilemap object that defines the water trap boundaries, should be a polygon object.</param>
    /// <param name="onCollision">The handler invoked when a collision begins.</param>        
    public void Create(TilemapObject waterTrapTilemapObject, OnCollisionEventHandler onCollision)
    {
        // Get the position of the water trap polygon in world coordinates, and then iterate through its points
        // to create edges between each pair of consecutive points, wrapping around to the first point
        // at the end. Each edge is converted to physics sim units and a fixture is created for it with
        // the specified collision category and collidesWith settings.
        if (waterTrapTilemapObject is not TilemapPolygonObject)
            throw new NotImplementedException($"Water trap collision object type '{waterTrapTilemapObject.GetType().Name}' is not supported. Only polygon objects are supported.");

        var polygon = (TilemapPolygonObject)waterTrapTilemapObject;
        var position = waterTrapTilemapObject.Position;

        for (var i = 0; i < polygon.Points.Length; i++)
        {
            var startPoint = position + polygon.Points[i];
            var endPoint = position + polygon.Points[(i + 1) % polygon.Points.Length];
            var startSimUnits = physicsService.ToSimUnits(startPoint);
            var endSimUnits = physicsService.ToSimUnits(endPoint);

            // For each edge in the polygon we're creating an edge fixture instead of a single polygon fixture
            // because the polygon may not be convex, and edge fixtures are more flexible for arbitrary shapes, so
            // this is ok for our use case.
            var fixture = physicsService.CreateEdgeWithFixture(startSimUnits, endSimUnits);

            // Set the fixture's tag.
            fixture.Tag = new WaterTrapFixtureTag();

            // Only collide with ground level objects, not upper level objects.
            fixture.CollisionCategories = MapObjectCollisionCategory.GroundLevelObjectsCollisionCategory;
            fixture.CollidesWith = Category.All & ~MapObjectCollisionCategory.UpperLevelObjectsCollisionCategory;

            // Subscribe to contact events.
            fixture.OnCollision += onCollision;
        }
    }
}
