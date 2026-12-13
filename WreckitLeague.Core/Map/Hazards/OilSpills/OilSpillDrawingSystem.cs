using Microsoft.Xna.Framework;
using MonoGame.Extended.ECS.Systems;

namespace WreckitLeague.Core.Map.Hazards.OilSpills;

/// <summary>
/// ECS system that draws the oil spill tile layer of the current map and keeps
/// the tilemap renderer up to date each frame.
/// </summary>
internal class OilSpillDrawingSystem(MapService mapService) : DrawSystem, IUpdateSystem
{
    /// <summary>
    /// Draws the oil spill tile layer of the current map.
    /// </summary>
    /// <param name="gameTime">The game time.</param>
    public override void Draw(GameTime gameTime)
    {
        mapService.Draw(mapService.OilSpillTileLayer);
    }

    /// <summary>
    /// Updates the tilemap renderer for the current frame.
    /// </summary>
    /// <param name="gameTime">The game time.</param>
    public void Update(GameTime gameTime)
    {
        mapService.Update(gameTime);
    }
}
