using Microsoft.Xna.Framework;
using nkast.Aether.Physics2D.Dynamics;

namespace WreckitLeague.Core.Physics;

internal sealed class RayHit
{
    public Fixture Fixture = default!;
    public Vector2 Point;
    public Vector2 Normal;
    public float Distance;
}
