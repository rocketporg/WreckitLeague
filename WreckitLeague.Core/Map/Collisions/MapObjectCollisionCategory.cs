using nkast.Aether.Physics2D.Dynamics;

namespace WreckitLeague.Core.Map.Collisions;

internal class MapObjectCollisionCategory
{
    /// <summary>
    /// Gets the collision category for ground-level objects.
    /// </summary>
    public const Category GroundLevelObjectsCollisionCategory = Category.Cat4;

    /// <summary>
    /// Gets the collision category for objects on upper levels.
    /// </summary>
    public const Category UpperLevelObjectsCollisionCategory = Category.Cat5;
}
