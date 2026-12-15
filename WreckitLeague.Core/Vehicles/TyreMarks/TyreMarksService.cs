using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.Graphics;
using MonoGame.Extended.Particles;
using MonoGame.Extended.Particles.Data;
using MonoGame.Extended.Particles.Modifiers;
using MonoGame.Extended.Particles.Modifiers.Interpolators;
using MonoGame.Extended.Particles.Profiles;
using WreckitLeague.Core.Shared;

namespace WreckitLeague.Core.Vehicles.TyreMarks;

internal class TyreMarksService : IGameService
{
    private readonly Texture2D _skidMarkTexture;

    public TyreMarksService(GraphicsDevice graphicsDevice)
    {
        // Create a simple 1x1 white texture for our particles - TODO: dispose of this!
        var pixel = new Color[] { Color.Gray };
        _skidMarkTexture = new Texture2D(graphicsDevice, 1, 1);
        _skidMarkTexture.SetData(pixel);
    }

    ~TyreMarksService()
    {
        _skidMarkTexture?.Dispose();
    }

    public ParticleEffect CreateParticleEmitter(string name, float scale)
    {
        // Create the main effect container
        var particleEffect = new ParticleEffect(name);

        // Create the emitter that actually makes the particles
        var emitter = new ParticleEmitter(5000)
        {
            Name = "Emitter",

            // Each particle created by this emitter lives for...
            LifeSpan = 10.0f,
            TextureRegion = new Texture2DRegion(_skidMarkTexture),

            // Just simple point emission
            Profile = Profile.Point(),

            // Set up how particles look when they're created
            Parameters = new ParticleReleaseParameters
            {
                // Release between A & B number of particles each time
                Quantity = new ParticleInt32Parameter(5, 5),

                // We don't want our skid marks to move, so set a speed of zero
                Speed = new ParticleFloatParameter(0.0f, 0.0f),

                // Set the colour using HSL values (Hue=0°, Saturation = 100%, Lightness=60%)                
                Color = new ParticleColorParameter(new Vector3(1.0f, 1.0f, 1.0f)),

                // Set the scale
                Scale = new ParticleVector2Parameter(new Vector2(scale, scale))
            }
        };

        // Make particles fade out as they age
        emitter.Modifiers.Add(new AgeModifier
        {
            Interpolators =
            {
                new OpacityInterpolator
                {
                    // Start fully visible
                    StartValue = 1.0f,

                    // Fade to transparent over lifetime
                    EndValue = 0.0f
                }
            }
        });

        // Add the emitter to our effect
        particleEffect.Emitters.Add(emitter);

        return particleEffect;
    }
}
