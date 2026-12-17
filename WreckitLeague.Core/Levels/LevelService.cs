using System;
using WreckitLeague.Core.Shared;

namespace WreckitLeague.Core.Levels;

internal class LevelService : IGameService
{
    /// <summary>
    /// Gets the current level.
    /// </summary>
    public int CurrentLevel { get; private set; } = 1;

    /// <summary>
    /// Gets the file path of the current map so it can be loaded.
    /// </summary>
    public string CurrentLevelMapContentPath => _levels[CurrentLevel - 1];

    /// <summary>
    /// Gets whether the current level has been completed.
    /// </summary>
    public bool LevelCompleted { get; private set; } = false;

    /// <summary>
    /// Paths to the test level tile maps. Eventually this would be loaded 
    /// from a configuration file or database, but for now it's hard-coded.
    /// </summary>
    private string[] _levels =
    [
        "Maps/Test/test-tilemap-1",
        "Maps/Test/test-tilemap-2",
        "Maps/Test/test-tilemap-3"
    ];

    /// <summary>
    /// Marks the current level as completed.
    /// </summary>
    public void CompleteLevel() => LevelCompleted = true;

    /// <summary>
    /// Advances to the next level and resets the level completion state.
    /// </summary>
    /// <remarks>Returns to the first level when the end of the level sequence is reached.</remarks>
    public void MoveToNextLevel()
    {
        // Move to next level
        CurrentLevel++;
        LevelCompleted = false;

        // If we've done all the levels, start at level 1 again...
        if (CurrentLevel > _levels.Length)
            CurrentLevel = 1;
    }

    /// <summary>
    /// Sets the custom levels and selects the current level.
    /// </summary>
    /// <param name="levels">The custom level names.</param>
    /// <param name="currentLevel">The zero-based index of the level to set as current.</param>
    /// <exception cref="ArgumentException">Thrown when levels is null or empty.</exception>
    public void SetCustomLevels(string[] levels, int currentLevel)
    {
        if (levels == null || levels.Length == 0)
            throw new ArgumentException("Custom levels cannot be null or empty.", nameof(levels));

        _levels = levels;
        CurrentLevel = currentLevel;
        LevelCompleted = false;
    }
}
