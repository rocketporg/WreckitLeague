using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended;
using System.Collections.Generic;
using WreckitLeague.Core.Shared;

namespace WreckitLeague.Core.Debugging;

/// <summary>
/// Provides runtime debug rendering for lines and rectangles.
/// </summary>
/// <param name="camera">The orthographic camera used to transform debug geometry.</param>
/// <param name="spriteBatch">The sprite batch used to render debug geometry.</param>
internal class DebuggingService(OrthographicCamera camera, SpriteBatch spriteBatch) : IGameService
{
    public bool IsEnabled => _enabled;

    private bool _enabled = true;
    private readonly List<DebugLine> _lines = [];
    private readonly List<DebugRectangle> _rectangles = [];

    /// <summary>
    /// Disables the debugging service.
    /// </summary>
    public void Disable() => _enabled = false;

    /// <summary>
    /// Draws all pending debug lines and rectangles, then clears them for the next frame.
    /// </summary>
    /// <remarks>Drawing occurs only when debugging is enabled.</remarks>
    public void Draw()
    {
        if (_enabled)
        {
            spriteBatch.Begin(transformMatrix: camera.GetViewMatrix());

            // Draw all lines
            foreach (var line in _lines)
                spriteBatch.DrawLine(line.Start, line.End, line.Colour, line.Thickness);

            // Draw all rectangles
            foreach (var rect in _rectangles)
                spriteBatch.DrawRectangle(rect.Rectangle, rect.Color, rect.Thickness);

            spriteBatch.End();
        }

        // Remove incase they're not drawn/required in the next frame...
        _lines.Clear();
        _rectangles.Clear();
    }

    /// <summary>
    /// Draws a straight line between two points using the specified color and thickness.
    /// </summary>
    /// <remarks>
    /// The line is rendered using the current camera's view matrix. This method should 
    /// be called within the drawing phase of the game loop.
    /// </remarks>
    /// <param name="start">The starting point of the line, in world coordinates.</param>
    /// <param name="end">The ending point of the line, in world coordinates.</param>
    /// <param name="colour">The colour to use when rendering the line.</param>
    /// <param name="thickness">The thickness of the line, in pixels. Must be greater than zero. The default value is 1.</param>
    public void DrawLine(Vector2 start, Vector2 end, Color colour, float thickness = 1)
    {
        _lines.Add(new DebugLine { Start = start, End = end, Colour = colour, Thickness = thickness });
    }

    /// <summary>
    /// Draw a rectangle, outlined, not filled.
    /// </summary>
    /// <param name="rectangle">The rectangle to draw.</param>
    /// <param name="colour">The colour to use when rendering the rectangle.</param>
    /// <param name="thickness">The thickness of the rectangle outline, in pixels. Must be greater than zero. The default value is 1.</param>
    public void DrawRectangle(RectangleF rectangle, Color colour, float thickness = 1)
    {
        _rectangles.Add(new DebugRectangle { Rectangle = rectangle, Color = colour, Thickness = thickness });
    }

    /// <summary>
    /// Enable debugging operations
    /// </summary>
    public void Enable() => _enabled = true;
}
