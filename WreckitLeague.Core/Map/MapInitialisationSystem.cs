using Microsoft.Xna.Framework;
using MonoGame.Extended.ECS.Systems;
using MonoGame.Extended.Tilemaps;
using nkast.Aether.Physics2D.Dynamics;
using System;
using WreckitLeague.Core.Levels;
using WreckitLeague.Core.Map.Collisions;
using WreckitLeague.Core.Physics;
using World = MonoGame.Extended.ECS.World;

namespace WreckitLeague.Core.Map;

/// <summary>
/// ECS system that initialises the map for a screen: loads the tilemap and builds the physics boundary around 
/// it. Note that this system is only intended to be used once per screen, and should be disposed of after use. It
/// should not contain any draw or update logic, that should be handled by other systems.
/// </summary>
internal class MapInitialisationSystem(LevelService levelService, MapService mapService, PhysicsService physicsService) : ISystem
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

        // Add collision objects on the ground level
        AddPhysicsCollisionObjects(
            mapService.GroundLevelCollisionObjects,
            MapObjectCollisionCategory.GroundLevelObjectsCollisionCategory,
            Category.All & ~MapObjectCollisionCategory.UpperLevelObjectsCollisionCategory);

        // Add collision objects on the upper level
        AddPhysicsCollisionObjects(
            mapService.UpperLevelCollisionObjects,
            MapObjectCollisionCategory.UpperLevelObjectsCollisionCategory,
            Category.All & ~MapObjectCollisionCategory.GroundLevelObjectsCollisionCategory);
    }

    /// <summary>
    /// Adds collision objects for the supported tilemap object types.
    /// </summary>
    /// <param name="objects">The tilemap objects to add as collision objects.</param>
    /// <param name="collisionCategory">The collision category assigned to each collision object.</param>
    /// <param name="collidesWith">The collision categories each collision object can collide with.</param>
    /// <exception cref="NotImplementedException">An object has a type that is not supported.</exception>
    private void AddPhysicsCollisionObjects(TilemapObject[] objects, Category collisionCategory, Category collidesWith)
    {
        foreach (var collisionObject in objects)
        {
            switch (collisionObject)
            {
                case TilemapRectangleObject rectangle:
                    AddPhysicsRectangleCollisionObject(
                        rectangle,
                        collisionCategory,
                        collidesWith);
                    break;

                case TilemapPolygonObject polygon:
                    AddPhysicsPolygonCollisionObject(
                        polygon,
                        collisionCategory,
                        collidesWith);
                    break;

                default: throw new NotImplementedException();
            }
        }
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

    /// <summary>
    /// Adds a static polygon collision object for a map polygon.
    /// </summary>
    /// <param name="polygon">The map polygon whose vertices define the collision object.</param>
    /// <param name="collisionCategory">The category assigned to the collision object.</param>
    /// <param name="collidesWith">The collision categories with which the object can collide.</param>
    private void AddPhysicsPolygonCollisionObject(TilemapPolygonObject polygon, Category collisionCategory, Category collidesWith)
    {
        // Get the position of the polygon in world coordinates, and then iterate through its points
        // to create edges between each pair of consecutive points, wrapping around to the first point
        // at the end. Each edge is converted to physics sim units and a fixture is created for it with
        // the specified collision category and collidesWith settings.
        var position = polygon.Position;

        for (var i = 0; i < polygon.Points.Length; i++)
        {
            var startPoint = position + polygon.Points[i];
            var endPoint = position + polygon.Points[(i + 1) % polygon.Points.Length];
            var startSimUnits = physicsService.ToSimUnits(startPoint);
            var endSimUnits = physicsService.ToSimUnits(endPoint);

            // We're creating an edge fixture instead of a polygon fixture because the polygon may not be
            // convex, and edge fixtures are more flexible for arbitrary shapes, so this is ok for our use case.
            var fixture = physicsService.CreateEdgeWithFixture(startSimUnits, endSimUnits);

            // Set the fixture's tag and collision settings.
            fixture.Tag = new MapObjectPhysicsBodyTag();
            fixture.CollisionCategories = collisionCategory;
            fixture.CollidesWith = collidesWith;
            fixture.Restitution = 0.0f; // No bounce for map collision objects.
        }
    }

    /// <summary>
    /// Creates a static rectangular collision object for a tilemap rectangle.
    /// </summary>
    /// <param name="rectangle">The tilemap rectangle that defines the collision object's position and size.</param>
    /// <param name="collisionCategory">The collision category assigned to the collision object.</param>
    /// <param name="collidesWith">The collision categories with which the collision object can collide.</param>
    private void AddPhysicsRectangleCollisionObject(TilemapRectangleObject rectangle, Category collisionCategory, Category collidesWith)
    {
        var x = rectangle.Position.X + rectangle.Size.X / 2;
        var y = rectangle.Position.Y + rectangle.Size.Y / 2;

        var body = physicsService.CreateBody(BodyType.Static);
        body.Position = physicsService.ToSimUnits(new Vector2(x, y));

        var fixture = body.CreateRectangle(
            width: physicsService.ToSimUnits(rectangle.Size.X),
            height: physicsService.ToSimUnits(rectangle.Size.Y),
            density: 0.25f,
            offset: Vector2.Zero);

        fixture.Tag = new MapObjectPhysicsBodyTag();
        fixture.CollisionCategories = collisionCategory;
        fixture.CollidesWith = collidesWith;
        fixture.Restitution = 0.0f; // No bounce for map collision objects.
    }
}
