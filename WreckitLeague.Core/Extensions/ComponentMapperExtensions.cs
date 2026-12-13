using MonoGame.Extended.ECS;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Vehicles.Jumping;

namespace WreckitLeague.Core.Extensions;

/// <summary>
/// Provides extension methods for querying entity state components.
/// </summary>
internal static class ComponentMapperExtensions
{
    /// <summary>
    /// Determines whether an entity is in the dead state.
    /// </summary>
    /// <param name="mapper">The component mapper containing entity state components.</param>
    /// <param name="entityId">The identifier of the entity.</param>
    /// <returns><see langword="true"/> when the entity has a dead state; otherwise, <see langword="false"/>.</returns>
    public static bool IsDead(this ComponentMapper<EntityStateComponent> mapper, int entityId)
    {
        if (mapper.Has(entityId))
            return mapper.Get(entityId).State == EntityState.Dead;

        return false;
    }

    /// <summary>
    /// Determines whether an entity is in the dying state.
    /// </summary>
    /// <param name="mapper">The component mapper used to access entity state components.</param>
    /// <param name="entityId">The identifier of the entity.</param>
    /// <returns><see langword="true"/> if the entity exists and is dying; otherwise, <see langword="false"/>.</returns>
    public static bool IsDying(this ComponentMapper<EntityStateComponent> mapper, int entityId)
    {
        if (mapper.Has(entityId))
            return mapper.Get(entityId).State == EntityState.Dying;

        return false;
    }

    /// <summary>
    /// Determines whether the specified entity is jumping.
    /// </summary>
    /// <param name="mapper">The component mapper containing jump component data.</param>
    /// <param name="entityId">The identifier of the entity to evaluate.</param>
    /// <returns><see langword="true"/> when the entity has a jump component and is above the ground; otherwise, <see
    /// langword="false"/>.</returns>
    public static bool IsJumping(this ComponentMapper<JumpComponent> mapper, int entityId)
    {
        if (mapper.Has(entityId))
            return mapper.Get(entityId).HeightOffTheGround > 0;

        return false;
    }

    /// <summary>
    /// Determines whether an entity is currently respawning.
    /// </summary>
    /// <param name="mapper">The component mapper used to inspect the entity state.</param>
    /// <param name="entityId">The identifier of the entity to inspect.</param>
    /// <returns><see langword="true"/> if the entity has an entity state component set to respawning; otherwise, <see
    /// langword="false"/>.</returns>
    public static bool IsRespawning(this ComponentMapper<EntityStateComponent> mapper, int entityId)
    {
        if (mapper.Has(entityId))
            return mapper.Get(entityId).State == EntityState.Respawning;

        return false;
    }
}
