using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended;
using MonoGame.Extended.ECS.Systems;
using MonoGame.Extended.Input;
using MonoGame.Extended.Screens;
using MonoGame.Extended.Tilemaps.Rendering;
using MonoGame.Extended.ViewportAdapters;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using WreckitLeague.Core.Entities;
using WreckitLeague.Core.Extensions;
using WreckitLeague.Core.Localization;
using WreckitLeague.Core.Screens.TestScreens;
using WreckitLeague.Core.Shared;

namespace WreckitLeague.Core;

/// <summary>
/// 
/// Wreckit League (working title - a little play on the name 'Rocket League' of course ;-)
/// 
/// Game influenced by classic old 16 bit style games such as Nitro, super sprint etc...
/// Code influenced by https://www.youtube.com/watch?v=DVHcOS1E5OQ
/// 
/// Planned features:-
/// 
/// Vehicles:
///     Tyre tracks left behind on different surfaces
///     Handbrake turns
///     Different size/mass vehicles with different handling
///     Turbo boost
///     Tyre smoke when skidding
/// 
/// Audio:
///     Engine sounds
///     Skidding/drifting sounds
///     
/// Upgrades:
///     Tyres/traction - better, tighter turning
///     Repair damage
///     Speed
///     Acceleration
///     Shop to purchase items
/// 
/// Powerups:
///     Nitro/turbo boost
///     Extra fuel
///     Floating credits/money (upgrade at end of level)
///     
/// Weapons:
///     Missiles
///     Machine guns
///     Oil trail
///     Smoke cloud
///     Wheel spinning blades?
///     
/// Maps:
///     Tiled maps (spawn points, collision layers, jumps)
///     Normal roads
///     Sand/gravel
///     Sticky patches
///     Ice patches
///     Oil patches
///     Rugged terrain
///     Multiple routes to drive
///     Multiple road heights e.g. bridges over lower roads
///     Hidden bonus items (points, collectables, etc..)
///     Bridges/Tunnels
///     Jumps
///     Water hazards (rivers to cross and/or jump)
///     Holes
///     Night races
///     Obstacles (crates/boxes/rocks etc...)
///     
/// Graphics:
///     Smooth gradual camera movement (interpolated)
///     Faster car movement camera zooms out further to give more view of the road
///     Dynamic 2d lighting and shadows (normal maps? street lamps)
///     Particle effects for sparks, damage, smoke etc...
///     
/// NPC's, Enemies & AI:
///     Destructable enemies and NPC's, hit them enough times to destroy them
///     Enemies can take shortcuts and/or alternate routes to try and get ahead of the player
///     Pedestrian based enemies (some are innocent, others try to kill you e.g. shooting, firing etc)
///     Mutant monsters on certain stages
///     Zombies (grave yards)
///          
/// Physics:
///     Car damage, slows down car and affects handling
///     Physics objects e.g. boxes, balls, other cars, pedestrians, balls, knock down railings, trains?
///     Different handling on different road surfaces
/// 
/// UI:-
///     On screen icons for fuel level, damage level
///     On screen minimap showing players
///     Split screen play (or same screen play with 'flip' players offscreen back onscreen?)
///     Points
///     
/// Gameplay:-
///     Win race by destroying others, or coming first
///     Characters/backstory for each enemy vehicle
///     Bonus for killing enemies using special car moves (crushing against walls etc...)
///     Limited fuel tank
///     Shop to purchase upgrades
/// 
/// Future:-
///     Online multiplayer races
///     Online player leaderboard
///     Leagues and divisions
///     Map editor
///     Steam integration (cloud saves etc...)
///     
/// </summary>
public class GameMain : Game
{
    // Since we're using 16 bit pixel style graphics we'll use a kind
    // of 16 bit style 'virtual' resolution which we'll scale later to
    // whatever screen size using RenderTarget2D.
    private const int _virtualResolutionWidth = 800, _virtualResolutionHeight = 600;

    private readonly GraphicsDeviceManager _graphicsDeviceManager;
    private readonly ScreenManager _screenManager;
    private IServiceProvider _serviceProvider = default!;

    /// <summary>
    /// Indicates if the game is running on a mobile platform.
    /// </summary>
    public readonly static bool IsMobile = OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();

    /// <summary>
    /// Indicates if the game is running on a desktop platform.
    /// </summary>
    public readonly static bool IsDesktop = OperatingSystem.IsMacOS() || OperatingSystem.IsLinux() || OperatingSystem.IsWindows();

    /// <summary>
    /// Initializes a new instance of the game. Configures platform-specific settings, 
    /// initializes services like settings and leaderboard managers, and sets up the 
    /// screen manager for screen transitions.
    /// </summary>
    public GameMain()
    {
        _graphicsDeviceManager = new GraphicsDeviceManager(this);
        IsMouseVisible = true;

        // Share GraphicsDeviceManager as a service.
        Services.AddService(_graphicsDeviceManager);

        Content.RootDirectory = "Content";

        // Configure screen orientations.
        _graphicsDeviceManager.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;
        _graphicsDeviceManager.PreferredBackBufferWidth = 1920;
        _graphicsDeviceManager.PreferredBackBufferHeight = 1080;
        _graphicsDeviceManager.ApplyChanges();

        // Add the Monogame.Extended screen manager as per normal...
        _screenManager = new ScreenManager();
        Components.Add(_screenManager);
    }

    /// <summary>
    /// Configures the game's dependency injection services.
    /// </summary>
    /// <remarks>
    /// Registers MonoGame resources, screen management, rendering components, ECS systems, screens,
    /// game services, and factories.
    /// </remarks>
    /// <returns>A service provider containing the configured game services.</returns>
    private ServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        // The Monogame Extended screen manager needs the actual 'Game' object, so
        // we'll register it here so we can inject it later on.
        services.AddSingleton<GameMain>(this);

        // We're just going to use a single content manager and inject it as a service
        // whenever we need it. The content manager caches assets and so we can just
        // write a 'load' operation as normal to load textures (or other assets) for
        // example. So if we try and load an existing cached texture, we'll get the
        // cached version or the content manager will load it for us the first time ;-)
        services.AddSingleton(Content);

        // Register the graphics device too, so we can also register sprite batch
        // and the container will inject the graphics device for us ;-)
        services.AddSingleton(GraphicsDevice);

        // We're going to inject the SpriteBatch service into various other classes
        // eventually via constructor, so lets register it here. Note that we don't
        // create the sprite batch here. When it is requested, the container will
        // automatically inject the graphics device for us (as we registered it
        // above).
        services.AddSingleton<SpriteBatch>();

        // Add the Monogame Extended screen manager too, as we'll be using it to manage
        // our game screens and transitions, thus we need to register it as a service so
        // we can inject it into other classes.
        services.AddSingleton(_screenManager);

        // We'll add our custom render target service so we can use our virtual
        // resolution but this will scale the game correctly to all different
        // screen sizes easily.
        services.AddSingleton<CustomRenderTarget>(options =>
        {
            var service = new CustomRenderTarget(GraphicsDevice, options.GetRequiredService<SpriteBatch>());
            service.InitialiseRenderDestination(_virtualResolutionWidth, _virtualResolutionHeight);

            return service;
        });

        // Setup our camera and viewport, see link to documentation below.
        // https://www.monogameextended.net/docs/features/camera/orthographic-camera/
        services.AddSingleton<OrthographicCamera>(options =>
        {
            // Setup a viewport adapter to handle different screen sizes/aspect ratios.
            var viewportAdapter = new BoxingViewportAdapter(
                Window,
                GraphicsDevice,
                _virtualResolutionWidth,
                _virtualResolutionHeight);

            return new OrthographicCamera(viewportAdapter);
        });

        // Register the Monogame Extended tilemap renderer as a service.
        services.AddSingleton<TilemapSpriteBatchRenderer>();

        // This registers all our Monogame.Extended ECS systems.
        services.AddAllImplementationsAsSelf<ISystem>(ServiceLifetime.Singleton, Assembly.GetExecutingAssembly());
        services.AddAllImplementationsAsSelf<ECSSystemCollection>(ServiceLifetime.Singleton, Assembly.GetExecutingAssembly());

        // Now add all our game screens.
        services.AddAllImplementationsAsSelf<Screen>(ServiceLifetime.Singleton, Assembly.GetExecutingAssembly());

        // Register all game services and factories.
        services.AddAllImplementationsAsSelf<IGameService>(ServiceLifetime.Singleton, Assembly.GetExecutingAssembly());
        services.AddAllImplementationsAsSelf<IFactory>(ServiceLifetime.Singleton, Assembly.GetExecutingAssembly());

        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Initializes the game, including setting up localization and adding the 
    /// initial screens to the ScreenManager.
    /// </summary>
    protected override void Initialize()
    {
        // Create service collection. Note that we're not using the standard Monogame 'container' as
        // it cannot do constructor injection (only service locator pattern), so instead we're using
        // the standard Microsoft container ;-)
        _serviceProvider = ConfigureServices();

        base.Initialize();

        // Load supported languages and set the default language.
        List<CultureInfo> cultures = LocalizationManager.GetSupportedCultures();
        var languages = new List<CultureInfo>();
        for (int i = 0; i < cultures.Count; i++)
        {
            languages.Add(cultures[i]);
        }

        // TODO You should load this from a settings file or similar,
        // based on what the user or operating system selected.
        var selectedLanguage = LocalizationManager.DEFAULT_CULTURE_CODE;
        LocalizationManager.SetCulture(selectedLanguage);
    }

    /// <summary>
    /// Loads game content, such as textures and particle systems.
    /// </summary>
    protected override void LoadContent()
    {
        // Load the first screen and show it. The screen manager will then take care of everything
        // else, including updating and drawing the screen. The screen manager will also deal with
        // changing screens, so we can just focus on loading the first screen here and not worry
        // about the rest of the game flow.
        var startingScreen = _serviceProvider.GetRequiredService<OvalCircuitTestScreen>();
        _screenManager.ShowScreen(startingScreen);

        base.LoadContent();
    }

    /// <summary>
    /// Updates the game's logic, called once per frame.
    /// </summary>
    /// <param name="gameTime">
    /// Provides a snapshot of timing values used for game updates.
    /// </param>
    protected override void Update(GameTime gameTime)
    {
        KeyboardExtended.Update();

        // Exit the game if the Back button (GamePad) or Escape key (Keyboard) is pressed.
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed
            || Keyboard.GetState().IsKeyDown(Keys.Escape))
            Exit();

        // Update the screen manager, which will update the current screen and any active systems.
        base.Update(gameTime);
    }
}