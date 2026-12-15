using MonoGame.Extended.Particles;

namespace WreckitLeague.Core.Vehicles.TyreMarks;

internal class TyreMarksComponent
{
    public ParticleEffect LeftTyre = default!;
    public ParticleEffect RightTyre = default!;
    public float TyreScale = 4f;
}
