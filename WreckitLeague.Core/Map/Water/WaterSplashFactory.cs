using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using MonoGame.Extended;
using MonoGame.Extended.Animations;
using MonoGame.Extended.ECS;
using MonoGame.Extended.Graphics;
using System;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Shared;
using WreckitLeague.Core.Sprites;

namespace WreckitLeague.Core.Map.Water;

internal class WaterSplashFactory(ContentManager contentManager) : IFactory
{
    private const string SplashingAnimationName = "Splashing";

    public Entity CreateWaterSplash(Entity entity, Vector2 position)
    {
        // Load the texture atlas.
        var spriteAtlas = contentManager.Load<Texture2DAtlas>("Water/water-atlas");

        // Now create a sprite sheet from the atlas.
        var waterSplashSpriteSheet = new SpriteSheet("WaterSplashSpriteSheet", spriteAtlas);

        // Define the animations.
        TimeSpan duration = TimeSpan.FromSeconds(0.1);

        waterSplashSpriteSheet.DefineAnimation(SplashingAnimationName, builder =>
        {
            builder.IsLooping(false)
                .AddFrame(0, duration)
                .AddFrame(1, duration)
                .AddFrame(2, duration)
                .AddFrame(3, duration);
        });

        // Create an animated sprite for the water splash.
        var animatedSprite = new AnimatedSprite(waterSplashSpriteSheet);
        animatedSprite.Origin = animatedSprite.Size.ToVector2() / 2f;
        animatedSprite.SetAnimation(SplashingAnimationName).OnAnimationEvent += (sender, trigger) =>
        {
            // Just destroy the splash entity when the animation has completed.
            if (trigger == AnimationEventTrigger.AnimationCompleted)
                entity.Destroy();
        };

        // Add our state component.
        entity.Attach(new EntityStateComponent());

        // Attach the animated sprite component.
        entity.Attach(new SpriteComponent
        {
            Sprite = animatedSprite
        });

        // Add a transform component so we can specify the position.
        entity.Attach(new Transform2
        {
            Position = position
        });

        return entity;
    }
}
