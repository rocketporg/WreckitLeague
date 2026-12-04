using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.Input;
using MonoGame.Extended.Screens;

namespace WreckitLeague.Core.Screens;

internal class PauseScreen(GameMain game, ScreenManager screenManager) : GameScreen(game)
{
    public override void Draw(GameTime gameTime)
    {
        // TODO: draw some pause screen stuff
    }

    public override void Update(GameTime gameTime)
    {
        var keyboardState = KeyboardExtended.GetState();

        // If the pause toggle was pressed, we unpause and return to the gameplay screen.
        if (keyboardState.WasKeyPressed(Keys.Space))
            screenManager.CloseScreen();
    }
}
