using Microsoft.Xna.Framework;
using System;

namespace WreckitLeague.Core.Extensions;

/// <summary>
/// Provides extension properties for converting angles represented by floating-point values into vectors.
/// </summary>
internal static class FloatExtensions
{
    extension(float parameter)
    {
        /// <summary>
        /// Gets the unit direction vector represented by the current angle.
        /// </summary>
        /// <returns>
        /// A <see cref="Vector2"/> representing the unit direction vector 
        /// at the specified angle.
        /// </returns>
        public Vector2 ForwardVector => new(MathF.Cos(parameter), MathF.Sin(parameter));

        /// <summary>
        /// Returns a unit vector pointing to the right (perpendicular to the direction) 
        /// for the specified angle, measured in radians. The angle, in radians, for which 
        /// to calculate the rightward unit vector. The angle is measured from the positive 
        /// X-axis, with positive values indicating counterclockwise rotation.
        /// </summary>
        /// <returns>
        /// A <see cref="Vector2"/> representing the rightward unit vector at the 
        /// specified angle.
        /// </returns>
        public Vector2 RightVector => new(-MathF.Sin(parameter), MathF.Cos(parameter));
    }
}
