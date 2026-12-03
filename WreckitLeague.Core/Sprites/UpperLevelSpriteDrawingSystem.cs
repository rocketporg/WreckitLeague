using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using MonoGame.Extended.Graphics;
using WreckitLeague.Core.Entities;

namespace WreckitLeague.Core.Sprites;

/// <summary>
/// Draws all upper level (non ground level) sprites in the world, and updates any that are animated.
/// </summary>
internal class UpperLevelSpriteDrawingSystem(OrthographicCamera camera, SpriteBatch spriteBatch) : EntityDrawSystem(Aspect.All(
    typeof(EntityStateComponent),
    typeof(SpriteComponent),
    typeof(Transform2))), IUpdateSystem
{
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<SpriteComponent> _spriteMapper = default!;
    private ComponentMapper<Transform2> _transformMapper = default!;

    /// <summary>
    /// Draws all alive, non ground level sprites using the camera view matrix.
    /// </summary>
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
            // Skip if this entity is a ground level sprite...
            var spriteComponent = _spriteMapper.Get(entityId);
            if (spriteComponent.IsGroundLevel)
                continue;

            // Skip if this entity is not 'alive'...
            var entityStateComponent = _entityStateMapper.Get(entityId);
            if (!entityStateComponent.IsAlive)
                continue;

            // Otherwise, draw the sprite.
            var transformComponent = _transformMapper.Get(entityId);
            spriteBatch.Draw(spriteComponent.Sprite, transformComponent);
        }

        spriteBatch.End();
    }

    /// <summary>
    /// Initializes the component mappers used to access entity components during drawing and updating.
    /// </summary>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _spriteMapper = mapperService.GetMapper<SpriteComponent>();
        _transformMapper = mapperService.GetMapper<Transform2>();
    }

    /// <summary>
    /// Updates any animated sprites on alive, non ground level entities.
    /// </summary>
    public void Update(GameTime gameTime)
    {
        foreach (var entityId in ActiveEntities)
        {
            // Get references for our components.
            var spriteComponent = _spriteMapper.Get(entityId);

            // Skip if its ground level sprite.
            if (spriteComponent.IsGroundLevel)
                continue;

            // Update if its an animated sprite.
            if (spriteComponent.Sprite is AnimatedSprite sprite)
                sprite.Update(gameTime);
        }
    }
}
