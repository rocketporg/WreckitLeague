using Microsoft.Xna.Framework;
using MonoGame.Extended.ECS.Systems;

namespace WreckitLeague.Core.Map.Bridges;

/// <summary>
/// ECS system that draws the bridge tile layer of the current map and keeps
/// the tilemap renderer up to date each frame.
/// </summary>
internal class BridgeDrawingSystem(MapService mapService) : DrawSystem, IUpdateSystem
{
    /// <summary>
    /// Draws the bridge tile layer of the current map.
    /// </summary>
    /// <param name="gameTime">The game time.</param>
    public override void Draw(GameTime gameTime)
    {
        mapService.Draw(mapService.BridgesTileLayer);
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
