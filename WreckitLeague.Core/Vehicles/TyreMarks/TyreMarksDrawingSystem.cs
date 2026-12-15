using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using MonoGame.Extended.Graphics;
using MonoGame.Extended.Particles;

namespace WreckitLeague.Core.Vehicles.TyreMarks;

/// <summary>
/// Draws tyre marks for entities with tyre mark components. TODO: draw 
/// ground/upper level tyre marks separately!
/// </summary>
/// <param name="camera">The camera used to calculate the drawing transform.</param>
/// <param name="spriteBatch">The sprite batch used to render tyre marks.</param>
internal class TyreMarksDrawingSystem(OrthographicCamera camera, SpriteBatch spriteBatch) : EntityDrawSystem(Aspect.All(
    typeof(TyreMarksComponent)))
{
    private ComponentMapper<TyreMarksComponent> _tyreMarksMapper = default!;

    /// <summary>
    /// Draws tyre marks for all active entities using the current camera transform.
    /// </summary>
    /// <param name="gameTime">Provides a snapshot of timing values.</param>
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
            var skidMarkComponent = _tyreMarksMapper.Get(entityId);

            spriteBatch.Draw(skidMarkComponent.LeftTyre);
            spriteBatch.Draw(skidMarkComponent.RightTyre);
        }

        spriteBatch.End();
    }

    /// <summary>
    /// Initializes the tyre marks component mapper.
    /// </summary>
    /// <param name="mapperService">The service used to obtain component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        _tyreMarksMapper = mapperService.GetMapper<TyreMarksComponent>();
    }
}
