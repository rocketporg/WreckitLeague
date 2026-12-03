using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Dynamics;
using WreckitLeague.Core.Extensions;

namespace WreckitLeague.Core.Physics;

internal static class RigidBodyExtensions
{
    extension(Body body)
    {
        /// <summary>
        /// Gets the speed of the rigid body along its forward direction.
        /// </summary>
        public float ForwardSpeed => Vector2.Dot(body.LinearVelocity, body.Rotation.ForwardVector);

        /// <summary>
        /// Calculates the component of the linear velocity vector that is aligned with the 
        /// specified forward direction.
        /// </summary>
        /// <returns>
        /// A <see cref="Vector2"/> representing the portion of the linear velocity that is 
        /// in the forward direction. If the forward vector is not normalized, the magnitude 
        /// of the result will be scaled accordingly.
        /// </returns>
        public Vector2 ForwardVelocity => body.Rotation.ForwardVector
            * Vector2.Dot(body.LinearVelocity, body.Rotation.ForwardVector);

        /// <summary>
        /// Calculates the lateral speed component of a velocity vector relative to a 
        /// specified rightward direction.
        /// </summary>        
        /// <returns>
        /// The scalar value representing the magnitude of the velocity in the rightward 
        /// direction. The value is positive if the velocity is in the same direction as 
        /// the right vector, negative if in the opposite direction, and zero if 
        /// perpendicular.
        /// </returns>
        public float LateralSpeed => Vector2.Dot(body.RightVelocity, body.Rotation.RightVector);

        /// <summary>
        /// Calculates the component of the linear velocity vector in the direction of the 
        /// specified right vector.
        /// </summary>
        /// <remarks>
        /// The returned vector points in the direction of the right vector and has a magnitude 
        /// equal to the projection of the linear velocity onto that direction. Ensure that the 
        /// right vector is normalized to obtain the true component of the velocity.
        /// </remarks>        
        /// <returns>
        /// A <see cref="Vector2"/> representing the portion of the linear velocity that is 
        /// aligned with the right vector. If the right vector is not normalized, the magnitude 
        /// of the result will be scaled accordingly.
        /// </returns>
        public Vector2 RightVelocity => body.Rotation.RightVector
            * Vector2.Dot(body.LinearVelocity, body.Rotation.RightVector);
    }
}
