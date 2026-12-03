using MonoGame.Extended.ECS.Systems;
using MonoGame.Extended.Screens;
using WreckitLeague.Core.Map;
using WreckitLeague.Core.Physics;
using WreckitLeague.Core.Extensions;

namespace WreckitLeague.Core.Shared;

/// <summary>
/// Marker interface for cross-cutting game services (e.g., <see cref="PhysicsService"/>,
/// <see cref="MapService"/>) that provide shared functionality to multiple screens and systems.
/// </summary>
/// <remarks>
/// Why it exists: the game uses Microsoft.Extensions.DependencyInjection with constructor injection,
/// but we use this so that new services can be picked up automatically without manual registrations in
/// <c><see cref="GameMain.ConfigureServices()"/></c>. Implementing this marker interface is all that's
/// required for a service to be discovered and registered as a singleton (self-registered under its own
/// concrete type) via <c><see cref="ServiceCollectionExtensions.AddAllImplementationsAsSelf"/>&lt;IGameService&gt;</c>, 
/// so consumers can simply depend on the concrete service type in their constructor. It has no members by design — it 
/// only marks a type for auto-registration, distinguishing game services from ECS systems (<see cref="ISystem"/>)
/// and screens (<see cref="Screen"/>), which are registered separately.
/// </remarks>
internal interface IGameService
{
}
