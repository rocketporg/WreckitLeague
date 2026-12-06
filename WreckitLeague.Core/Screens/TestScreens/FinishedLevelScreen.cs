using Microsoft.Xna.Framework;
using MonoGame.Extended.Screens;
using System.Threading.Tasks;
using WreckitLeague.Core.Levels;

namespace WreckitLeague.Core.Screens.TestScreens;

/// <summary>
/// Displays the finished level screen before advancing to the next level.
/// </summary>
/// <remarks>The screen automatically closes after a short delay and returns the player to gameplay.</remarks>
/// <param name="game">The game that owns the screen.</param>
/// <param name="levelService">The service used to advance to the next level.</param>
/// <param name="screenManager">The manager used to close the finished level screen.</param>
internal class FinishedLevelScreen(GameMain game, LevelService levelService, ScreenManager screenManager) : GameScreen(game)
{
    public override void Draw(GameTime gameTime)
    {
        //throw new System.NotImplementedException();
    }

    public override void Initialize()
    {
        // Simulate a delay before moving to the next level, so the player can
        // see the finished level screen for a few seconds.
        Task.Run(async () =>
        {
            // Wait 3 seconds then move to the next level.
            await Task.Delay(1000 * 3);

            // Close this screen and return to the gameplay screen.
            levelService.MoveToNextLevel();
            screenManager.CloseScreen();
        });
    }

    public override void Update(GameTime gameTime)
    {
        //throw new System.NotImplementedException();
    }
}
