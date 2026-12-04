using Microsoft.Xna.Framework;
using MonoGame.Extended;
using MonoGame.Extended.ECS;
using MonoGame.Extended.ECS.Systems;
using System;
using WreckitLeague.Core.Map;
using WreckitLeague.Core.Player;

namespace WreckitLeague.Core.Levels;

/// <summary>
/// Update system for level completion, checks for when the player completes 
/// a level and sets up the actions for moving to the next level...
/// </summary>
internal class LevelCompletionSystem(LevelService levelService, MapService mapService) : EntityProcessingSystem(Aspect.All(
    typeof(PlayerComponent)))
{
    private RectangleF[] _finishLines = default!;
    private ComponentMapper<Transform2> _transformMapper = default!;

    /// <summary>
    /// Initializes component mappers and retrieves the finish lines from the map.
    /// </summary>
    /// <param name="mapperService">The service used to obtain component mappers.</param>
    public override void Initialize(IComponentMapperService mapperService)
    {
        // Get component mappers.
        _transformMapper = mapperService.GetMapper<Transform2>();

        // Get the list of finish lines from the map service.
        _finishLines = mapService.FinishLines;

        if (_finishLines is null || _finishLines.Length == 0)
        {
            throw new InvalidOperationException("No finish lines were found in the map. Please ensure that the map has at least one finish line defined.");
        }
    }

    /// <summary>
    /// Checks whether the specified player entity has reached a finish line and completes the level.
    /// </summary>
    /// <param name="gameTime">Provides timing information for the current game update.</param>
    /// <param name="entityId">Identifies the player entity to process.</param>
    public override void Process(GameTime gameTime, int entityId)
    {
        // If the level is already completed, we don't need to do anything here.
        if (levelService.LevelCompleted)
            return;

        // Otherwise, we need to check if the player is on a finish line. Get the
        // player's transform component to check their position.
        var transformComponent = _transformMapper.Get(entityId);

        // Now check to see if the player is currently on (or in) a finish line, if
        // they are we want to show the level completion screen and then move to the
        // next level.
        foreach (var line in _finishLines)
        {
            // If the player's position is within the (or a) finish line rectangle, we
            // can mark the level as completed.
            if (line.Contains(transformComponent.Position))
            {
                // Mark the level as completed, this will trigger the level completion
                // screen to show.
                levelService.CompleteLevel();
                break;
            }
        }
    }
}
