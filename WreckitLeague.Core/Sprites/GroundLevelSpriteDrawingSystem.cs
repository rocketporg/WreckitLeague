using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using MonoGame.Extended.Graphics;
using WreckitLeague.Core.Entities;

namespace WreckitLeague.Core.Sprites;

/// <summary>
/// ECS system that draws ground level sprites (e.g. vehicles) and updates their
/// animations each frame.
/// </summary>
internal class GroundLevelSpriteDrawingSystem(SpriteBatch spriteBatch, OrthographicCamera camera) : EntityDrawSystem(Aspect.All(
    typeof(EntityStateComponent),
    typeof(SpriteComponent),
    typeof(Transform2))), IUpdateSystem
{
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<SpriteComponent> _spriteMapper = default!;
    private ComponentMapper<Transform2> _transformMapper = default!;

    /// <summary>
    /// Draws all alive ground level sprites using the camera view matrix.
    /// </summary>
    /// <param name="gameTime">The game time.</param>
    public override void Draw(GameTime gameTime)
    {
        spriteBatch.Begin(
            sortMode: SpriteSortMode.Immediate,
            blendState: null,
            samplerState: SamplerState.PointClamp,
            depthStencilState: null,
            rasterizerState: null,
            effect: null,
            transformMatrix: camera.GetViewMatrix());

        foreach (var entityId in ActiveEntities)
        {
            // Skip if this entity is NOT a ground level sprite...
            var spriteComponent = _spriteMapper.Get(entityId);
            if (!spriteComponent.IsGroundLevel)
                continue;

            // Skip if this entity is not 'alive'...
            var entityStateComponent = _entityStateMapper.Get(entityId);
            if (!entityStateComponent.IsAlive)
                continue;

            // Otherwise, get the position and draw it.
            var transformComponent = _transformMapper.Get(entityId);
            spriteBatch.Draw(spriteComponent.Sprite, transformComponent);
        }

        spriteBatch.End();
    }

    /// <summary>
    /// Gets the component mappers for entity state, sprite and transform components.
    /// </summary>
    /// <param name="mapperService">The component mapper service.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _spriteMapper = mapperService.GetMapper<SpriteComponent>();
        _transformMapper = mapperService.GetMapper<Transform2>();
    }

    /// <summary>
    /// Updates the animation of any animated ground level sprites.
    /// </summary>
    /// <param name="gameTime">The game time.</param>
    public void Update(GameTime gameTime)
    {
        foreach (var entityId in ActiveEntities)
        {
            // Get references for our components.
            var spriteComponent = _spriteMapper.Get(entityId);

            // If its NOT a ground level sprite, skip it...
            if (!spriteComponent.IsGroundLevel)
                continue;

            // Update animation if its an animated sprite.
            if (spriteComponent.Sprite is AnimatedSprite sprite)
                sprite.Update(gameTime);
        }
    }
}
