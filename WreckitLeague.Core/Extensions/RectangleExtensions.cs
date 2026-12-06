using Microsoft.Xna.Framework;
using MonoGame.Extended;

namespace WreckitLeague.Core.Extensions;

public static class RectangleExtensions
{
    /// <summary>
    /// Determines whether a circle intersects the rectangle.
    /// </summary>
    /// <param name="rectangle">The rectangle to test for intersection.</param>
    /// <param name="x">The horizontal coordinate of the circle center.</param>
    /// <param name="y">The vertical coordinate of the circle center.</param>
    /// <param name="radius">The radius of the circle.</param>
    /// <returns><see langword="true"/> when the circle intersects the rectangle; otherwise, <see langword="false"/>.</returns>
    public static bool IntersectsCircle(this RectangleF rectangle, int x, int y, int radius)
    {
        var corners = new[]
        {
            new Vector2(rectangle.Top, rectangle.Left),
            new Vector2(rectangle.Top, rectangle.Right),
            new Vector2(rectangle.Bottom, rectangle.Right),
            new Vector2(rectangle.Bottom, rectangle.Left)
        };

        foreach (var corner in corners)
        {
            var vector2 = new Vector2(corner.X - x, corner.Y - y);

            if (vector2.Length() <= radius)
                return true;
        }

        // We want to know if the left, top, right or bottom edges overlap.
        if (x - radius > rectangle.Right || x + radius < rectangle.Left)
            return false;

        if (y - radius > rectangle.Bottom || y + radius < rectangle.Top)
            return false;

        return true;
    }
}