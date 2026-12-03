using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using MonoGame.Extended.Graphics;
using WreckitLeague.Core.Entities;

namespace WreckitLeague.Core.Sprites;

/// <summary>
/// ECS system that draws sprite shadows (offset from the entity position) and updates their
/// animations each frame.
/// </summary>
internal class SpriteShadowDrawingSystem(OrthographicCamera camera, SpriteBatch spriteBatch) : EntityDrawSystem(Aspect.All(
    typeof(EntityStateComponent),
    typeof(SpriteShadowComponent),
    typeof(Transform2))), IUpdateSystem
{
    private ComponentMapper<EntityStateComponent> _entityStateMapper = default!;
    private ComponentMapper<SpriteShadowComponent> _spriteShadowMapper = default!;
    private ComponentMapper<Transform2> _transformMapper = default!;

    /// <summary>
    /// Draws all alive sprite shadows using the camera view matrix, offset from each entity's position.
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
            // Skip if this entity is not 'alive'...
            var entityStateComponent = _entityStateMapper.Get(entityId);

            if (!entityStateComponent.IsAlive)
                continue;

            // Otherwise...
            var spriteShadowComponent = _spriteShadowMapper.Get(entityId);
            var transformComponent = _transformMapper.Get(entityId);

            // Draw the shadow with an offset from the original position.
            spriteBatch.Draw(
                sprite: spriteShadowComponent.Sprite,
                position: transformComponent.Position + spriteShadowComponent.Offset,
                rotation: transformComponent.Rotation,
                scale: Vector2.One / transformComponent.Scale);
        }

        spriteBatch.End();
    }

    /// <summary>
    /// Gets the component mappers for entity state, sprite shadow and transform components.
    /// </summary>
    /// <param name="mapperService">The component mapper service.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _entityStateMapper = mapperService.GetMapper<EntityStateComponent>();
        _spriteShadowMapper = mapperService.GetMapper<SpriteShadowComponent>();
        _transformMapper = mapperService.GetMapper<Transform2>();
    }

    /// <summary>
    /// Updates the animation of any animated sprite shadows.
    /// </summary>
    /// <param name="gameTime">The game time.</param>
    public void Update(GameTime gameTime)
    {
        foreach (var entityId in ActiveEntities)
        {
            // Get references for our components.
            var spriteShadowComponent = _spriteShadowMapper.Get(entityId);

            // Update if its an animated sprite.
            if (spriteShadowComponent.Sprite is AnimatedSprite sprite)
                sprite.Update(gameTime);
        }
    }
}
