using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using System;
using WreckitLeague.Core.Map;
using WreckitLeague.Core.Physics;

namespace WreckitLeague.Core.Player;

/// <summary>
/// ECS system that keeps the orthographic camera following the player entity.
/// Smoothly interpolates the tracked position each frame and adjusts zoom based on
/// the player's forward speed, so the view pulls back as the vehicle accelerates, then
/// zooms back in when the vehicle slows down.
/// </summary>
internal class CameraSystem(OrthographicCamera camera, MapService mapService) : EntityProcessingSystem(Aspect.All(
    typeof(PlayerComponent),
    typeof(Transform2)))
{
    private Vector2 _positionToTrack;
    private ComponentMapper<RigidBodyComponent> _rigidBodyMapper = default!;
    private ComponentMapper<Transform2> _transformMapper = default!;

    /// <summary>
    /// Resolves component mappers and configures the camera: world bounds, zoom
    /// clamping, and min/max zoom limits. Seeds the tracked position with the
    /// camera's current position so tracking starts from where the camera is.
    /// </summary>
    public override void Initialize(IComponentMapperService mapperService)
    {
        // Get component mapper services.
        _rigidBodyMapper = mapperService.GetMapper<RigidBodyComponent>();
        _transformMapper = mapperService.GetMapper<Transform2>();

        // Configure world bounds from the map service so the camera doesn't go outside the playable area.
        var worldBounds = new Rectangle(0, 0, mapService.WidthInPixels, mapService.HeightInPixels);
        camera.EnableWorldBounds(worldBounds);

        // Enable zoom as well, so that zooming in/out never exceeds the world bounds.
        camera.IsZoomClampedToWorldBounds = true;

        // Set zoom limits just in case.
        camera.MinimumZoom = 0.5f; // Restrict zoom out to 50%
        camera.MaximumZoom = 2f;   // Restrict zoom in to 200%

        // The player may not exist yet, so initialise the position to track to
        // the camera's current position for now.
        _positionToTrack = camera.Position;
    }

    /// <summary>
    /// Runs once per entity per frame: lerps the tracked position toward the
    /// player's transform for smooth following, then eases the camera zoom toward
    /// a speed-based target (zoomed in when slow, out when fast) with a capped
    /// rate of change to avoid abrupt zoom jumps.
    /// </summary>
    public override void Process(GameTime gameTime, int entityId)
    {
        var rigidBodyComponent = _rigidBodyMapper.Get(entityId);
        var transformComponent = _transformMapper.Get(entityId);

        // Interpolate the camera position for smooth movement between position
        // changes, using a simple linear interpolation (lerp). This gives us a
        // kind of an acceleration/deccelaration effect for the camera movement
        // as it tracks towards the players position.        
        _positionToTrack = Vector2.Lerp(_positionToTrack, transformComponent.Position, 0.25f);

        // Update camera position to follow player.
        var pixelAlignedPosition = new Vector2(MathF.Round(_positionToTrack.X), MathF.Round(_positionToTrack.Y));
        camera.LookAt(pixelAlignedPosition);

        // Calculate a smooth zoom based on player speed.
        var minZoomIn = 2.0f; // Closest zoom in (default, when moving slowest).
        var maxZoomOut = 1.25f; // Furthest zoom out (when moving fastest).
        var minSpeed = 0.0f; // Speed at which zoom is minZoom.
        var maxSpeed = 10.0f; // Speed at which zoom is maxZoom.

        var speed = rigidBodyComponent.Body.LinearVelocity.Length();
        var dt = MathHelper.Clamp((speed - minSpeed) / (maxSpeed - minSpeed), 0f, 1f);
        var targetZoom = MathHelper.Lerp(minZoomIn, maxZoomOut, dt);

        // Limit the maximum zoom change per second.
        var maxZoomChangePerSecond = 0.5f;
        var maxZoomChange = maxZoomChangePerSecond * gameTime.GetElapsedSeconds();

        // Calculate the difference and clamp it to our limits.
        var zoomDelta = targetZoom - camera.Zoom;
        zoomDelta = MathHelper.Clamp(zoomDelta, -maxZoomChange, maxZoomChange);

        camera.Zoom += zoomDelta;
    }
}
