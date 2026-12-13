using Microsoft.Xna.Framework;
using MonoGame.Extended;
using nkast.Aether.Physics2D.Dynamics;
using WreckitLeague.Core.Map.Collisions;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Shared;

namespace WreckitLeague.Core.Map.Hazards;

/// <summary>
/// Creates hazard physics bodies in a physics world.
/// </summary>
/// <param name="physicsService">Provides physics world operations and unit conversion.</param>
internal class HazardFactory(PhysicsService physicsService) : IFactory
{
    /// <summary>
    /// Create a hazard as a physical 'sensor' and returns the created physics rigid body.
    /// </summary>
    /// <param name="rectangle">The hazard details to create the physical sensor.</param>
    /// <param name="hazardType">The type of hazard e.g. water.</param>
    /// <param name="onCollision">Event handler called when something hits this hazard.</param>
    /// <param name="onSeparation">Event handler called when a body collides then separates from this hazard.</param>
    public void CreateHazard(RectangleF rectangle, HazardType hazardType, OnCollisionEventHandler onCollision,
        OnSeparationEventHandler onSeparation)
    {
        // Dynamic body to "sense" overlaps.        
        var width = physicsService.ToSimUnits(rectangle.Width);
        var height = physicsService.ToSimUnits(rectangle.Height);
        var originOffset = new Vector2(width / 2, height / 2);

        // Create the physics body.
        var hazardBody = physicsService.World.CreateBody(physicsService.ToSimUnits(rectangle.Position)
            + originOffset);

        // Could also be Kinematic/Dynamic depending on your use
        hazardBody.BodyType = BodyType.Static;

        var hazardFixture = hazardBody.CreateRectangle(
            width: width,
            height: height,
            density: 1f,
            offset: Vector2.Zero);

        // Save the details in the fixtures tag for later use.
        hazardFixture.Tag = new HazardBodyTag
        {
            HazardType = hazardType
        };

        // Set the collision categories.
        hazardFixture.IsSensor = true;
        hazardFixture.CollisionCategories = MapObjectCollisionCategory.GroundLevelObjectsCollisionCategory;
        hazardFixture.CollidesWith = Category.All & ~MapObjectCollisionCategory.UpperLevelObjectsCollisionCategory;

        // Subscribe to contact events.
        hazardFixture.OnCollision += onCollision;
        hazardFixture.OnSeparation += onSeparation;
    }
}
