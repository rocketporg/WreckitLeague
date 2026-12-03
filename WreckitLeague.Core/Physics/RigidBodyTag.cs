using MonoGame.Extended.ECS;

namespace WreckitLeague.Core.Physics;

/// <summary>
/// This is the tag that is attached to a physics body. It allows us to store
/// custom information about the entity that owns the body.
/// </summary>
internal class RigidBodyTag
{
    public string EntityType = string.Empty;
    public string Name = string.Empty;    
    public Entity ParentEntity = default!;
}
