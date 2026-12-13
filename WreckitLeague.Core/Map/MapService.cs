using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using MonoGame.Extended.Tilemaps;
using MonoGame.Extended.Tilemaps.Rendering;
using System.Collections.Generic;
using System.Linq;
using WreckitLeague.Core.Shared;

namespace WreckitLeague.Core.Map;

/// <summary>
/// Loads, renders and provides access to the current tilemap.
/// </summary>
/// <remarks>
/// The service owns the active <see cref="Tilemap"/> instance and keeps it in sync with the
/// <see cref="TilemapSpriteBatchRenderer"/>. Call <see cref="LoadMap(string)"/> to switch maps,
/// then use <see cref="Draw(TilemapTileLayer?)"/> during rendering and <see cref="Update(GameTime)"/>
/// each frame. Map dimensions, corners and spawn positions are exposed as read-only properties
/// derived from the loaded tilemap.
/// </remarks>
/// <param name="camera">The camera used when rendering map layers.</param>
/// <param name="contentManager">The content manager used to load and unload map assets.</param>
/// <param name="spriteBatch">The sprite batch passed to the tilemap renderer.</param>
/// <param name="tilemapRenderer">The renderer that draws the loaded tilemap.</param>
internal class MapService(
    OrthographicCamera camera,
    ContentManager contentManager,
    SpriteBatch spriteBatch,
    TilemapSpriteBatchRenderer tilemapRenderer) : IGameService
{
    /// <summary>
    /// Bottom left corner of the map in pixels.
    /// </summary>
    public Vector2 BottomLeft => new(0, HeightInPixels);

    /// <summary>
    /// Bottom right corner of the map in pixels.
    /// </summary>
    public Vector2 BottomRight => new(WidthInPixels, HeightInPixels);

    /// <summary>
    /// Box positions available on the current map.
    /// </summary>
    public Vector2[] Boxes => GetMapObjectPositionsFromLayerAsVector2("Boxes");

    /// <summary>
    /// Bridges layer of the current map.
    /// </summary>
    public TilemapTileLayer BridgesTileLayer => _map.Layers.GetLayer<TilemapTileLayer>("Bridges");

    /// <summary>
    /// Gets the positions of finish lines.
    /// </summary>
    public RectangleF[] FinishLines => GetMapObjectsFromLayerAsRectangleF("FinishLines");

    /// <summary>
    /// Gets the ground-level collision objects.
    /// </summary>
    public TilemapObject[] GroundLevelCollisionObjects => GetMapObjectsFromLayer("GroundLevelCollisionObjects");

    /// <summary>
    /// Ground level layer of the current map.
    /// </summary>
    public TilemapTileLayer GroundLevelTileLayer => _map.Layers.GetLayer<TilemapTileLayer>("GroundLevel");

    /// <summary>
    /// Height of the map in pixels.
    /// </summary>
    public int HeightInPixels => _map.Height * _map.TileHeight;

    /// <summary>
    /// Jumps layer of the current map.
    /// </summary>
    public TilemapTileLayer JumpRampsTileLayer => _map.Layers.GetLayer<TilemapTileLayer>("Jumps");

    /// <summary>
    /// Gets the positions of jump collision objects.
    /// </summary>
    public TilemapObject[] JumpCollisionObjects => GetMapObjectsFromLayer("JumpCollisionObjects");

    /// <summary>
    /// Gets the oil spill collision objects.
    /// </summary>
    public RectangleF[] OilSpillCollisionObjects => GetMapObjectsFromLayerAsRectangleF("OilSpillCollisionObjects");

    /// <summary>
    /// Gets the tilemap layer containing oil spills.
    /// </summary>
    public TilemapTileLayer OilSpillTileLayer => _map.Layers.GetLayer<TilemapTileLayer>("OilSpills");

    /// <summary>
    /// Player or NPC spawn positions available on the current map.
    /// </summary>
    public Vector2[] SpawnPositions => GetMapObjectPositionsFromLayerAsVector2("SpawnPositions");

    /// <summary>
    /// Gets the sticky patch collision objects.
    /// </summary>
    public RectangleF[] StickyPatchCollisionObjects => GetMapObjectsFromLayerAsRectangleF("StickyPatchCollisionObjects");

    /// <summary>
    /// Gets the tilemap layer containing sticky patches.
    /// </summary>
    public TilemapTileLayer StickyPatchTileLayer => _map.Layers.GetLayer<TilemapTileLayer>("StickyPatches");

    /// <summary>
    /// Top right corner of the map in pixels.
    /// </summary>
    public Vector2 TopRight => new(WidthInPixels, 0);

    /// <summary>
    /// Traffic cone positions available on the current map.
    /// </summary>
    public Vector2[] TrafficCones => GetMapObjectPositionsFromLayerAsVector2("TrafficCones");

    /// <summary>
    /// Gets the positions of triggers to transition to ground-level.
    /// </summary>
    public RectangleF[] TransitionToGroundLevelTriggers => GetMapObjectsFromLayerAsRectangleF("UnderTriggers");

    /// <summary>
    /// Gets the positions of triggers to transition to upper-level.
    /// </summary>
    public RectangleF[] TransitionToUpperLevelTriggers => GetMapObjectsFromLayerAsRectangleF("OverTriggers");

    /// <summary>
    /// Gets the upper-level collision objects.
    /// </summary>
    public TilemapObject[] UpperLevelCollisionObjects => GetMapObjectsFromLayer("UpperLevelCollisionObjects");

    /// <summary>
    /// Upper level layer of the current map.
    /// </summary>
    public TilemapTileLayer UpperLevelTileLayer => _map.Layers.GetLayer<TilemapTileLayer>("UpperLevel");

    /// <summary>
    /// Gets the water trap collision objects.
    /// </summary>
    public TilemapObject[] WaterTrapCollisionObjects => GetMapObjectsFromLayer("WaterTrapCollisionObjects");

    /// <summary>
    /// Water traps layer of the current map.
    /// </summary>
    public TilemapTileLayer WaterTrapsTileLayer => _map.Layers.GetLayer<TilemapTileLayer>("WaterTraps");

    /// <summary>
    /// Way points available on the current map.
    /// </summary>
    public Vector2[] WayPoints => GetMapObjectPositionsFromLayerAsVector2("WayPoints");

    /// <summary>
    /// Width of the map in pixels.
    /// </summary>
    public int WidthInPixels => _map.Width * _map.TileWidth;

    private string _currentMapAssetName = string.Empty;
    private Tilemap _map = default!;

    /// <summary>
    /// Draws the specified map layer or all layers if none is specified.
    /// </summary>
    /// <remarks>
    /// This method temporarily sets the graphics device's blend state to enable alpha blending for
    /// proper transparency during rendering. The previous blend state is restored after drawing 
    /// completes. If no layer is specified, all layers of the map will be drawn. If you are
    /// drawing a layer, make sure to call <see cref="BeginDrawLayers()"/> before this method
    /// and <see cref="EndDrawLayers()"/> afterwards to ensure proper rendering.
    /// </remarks>
    /// <param name="layer">Optional. The layer to draw.</param>    
    public void Draw(TilemapTileLayer? layer = null)
    {
        // Draw all layers if none specified, otherwise draw the specified layer.
        if (layer is null)
        {
            // Draw all layers using the map renderer.
            tilemapRenderer.Draw(spriteBatch, camera);
        }
        else
        {
            // Draw only the specified layer using the map renderer.
            tilemapRenderer.DrawLayer(spriteBatch, camera, layer.Name);
        }
    }

    /// <summary>
    /// Load the specified map content. Make sure your map is included in the content 
    /// pipeline and that the asset name matches the provided mapName parameter. This 
    /// method will unload any previously loaded map before loading the new one. After 
    /// loading, it sets up the tilemap renderer with appropriate blend and sampler
    /// states for rendering pixel art with transparency.
    /// </summary>
    /// <param name="mapName">The name of the map to load.</param>
    public void LoadMap(string mapName)
    {
        // Unload any previously loaded map.
        if (_currentMapAssetName != string.Empty)
            contentManager.UnloadAsset(_currentMapAssetName);

        // Load the new map.
        _map = contentManager.Load<Tilemap>(mapName);
        _currentMapAssetName = mapName;

        // Setup the map renderer with the correct blend and sampler
        // states for proper rendering (we're using point sampling for
        // pixel art and alpha blending for transparency).
        tilemapRenderer.BlendState = BlendState.AlphaBlend;
        tilemapRenderer.SamplerState = SamplerState.PointClamp;

        // Finally, load the map.
        tilemapRenderer.LoadTilemap(_map);
    }

    /// <summary>
    /// Advances the tilemap renderer by the specified game time.
    /// </summary>
    /// <param name="gameTime">The current game time.</param>
    public void Update(GameTime gameTime)
    {
        tilemapRenderer.Update(gameTime);
    }

    /// <summary>
    /// Get map objects from the specified layer and return their 
    /// positions as an array of <see cref="RectangleF"/> objects.
    /// </summary>
    /// <param name="objectLayerName">Name of the Tiled layer.</param>
    /// <returns>An array of type <see cref="RectangleF"/>.</returns>
    private RectangleF[] GetMapObjectsFromLayerAsRectangleF(string objectLayerName)
    {
        // If the layer is not defined in this map, just return empty...
        if (_map.Layers[objectLayerName] is not TilemapObjectLayer layer)
            return Enumerable.Empty<RectangleF>().ToArray();

        // Otherwise create RectangleF's from all the objects.
        var list = new List<RectangleF>();

        foreach (var mapObject in layer.Objects)
            list.Add(new RectangleF(mapObject.Position.X, mapObject.Position.Y, mapObject.Bounds.Width, mapObject.Bounds.Height));

        return [.. list];
    }

    /// <summary>
    /// Gets the objects from the layer with the specified name.
    /// </summary>
    /// <param name="objectLayerName">The name of the object layer.</param>
    /// <returns>The matching object layer objects, or an empty array if the layer is not found.</returns>
    private TilemapObject[] GetMapObjectsFromLayer(string objectLayerName)
    {
        // If the layer is not defined in this map, just return empty...
        if (_map.Layers[objectLayerName] is not TilemapObjectLayer layer)
            return Enumerable.Empty<TilemapObject>().ToArray();

        return [.. layer.Objects];
    }

    /// <summary>
    /// Get map objects from the specified layer and return their 
    /// positions as an array of <see cref="Vector2"/> objects.
    /// </summary>
    /// <param name="objectLayerName">Name of the Tiled layer.</param>
    /// <returns>An array of type <see cref="Vector2"/>.</returns>
    private Vector2[] GetMapObjectPositionsFromLayerAsVector2(string objectLayerName)
    {
        // If the layer is not defined in this map, just return empty...
        if (_map.Layers[objectLayerName] is not TilemapObjectLayer layer)
            return Enumerable.Empty<Vector2>().ToArray();

        // Otherwise create Vector2's from all the objects.
        var list = new List<Vector2>();

        foreach (var mapObject in layer.Objects)
            list.Add(mapObject.Position);

        return [.. list];
    }
}
