# AGENTS.md

Guidance for AI coding agents working in this repository.

## Project Overview

Wreckit League is a 16-bit style arcade racing game (influenced by Nitro, Super Sprint) built with MonoGame 3.8 and MonoGame.Extended 6.1 on .NET 10. Gameplay logic uses an ECS architecture, and services are injected via Microsoft.Extensions.DependencyInjection. Uses a vertical slice style architecture, with related features sharing the same folder.

## Solution Structure

| Project | Purpose |
|---|---|
| `WreckitLeague.Core` | All game logic: screens, ECS systems, physics, vehicles, sprites, localization. Class library. |
| `WreckitLeague.Content` | MonoGame content pipeline builder (Exe). Compiles assets from `Content\Assets`. |
| `WreckitLeague.ContentReaders` | Custom content readers (e.g., vehicle configuration files), shared by Core and the Content builder. |
| `WreckitLeague.DesktopVK` / `DesktopGL` / `WindowsDX12` | Platform launchers (WinExe, AssemblyName `WreckitLeague`). Each imports `BuildContent.targets`, so content is built before compile. |

The solution file uses the new `.slnx` XML format (`WreckitLeague.slnx`). There are currently no test projects in the solution.

## Build & Run

- Build: `dotnet build WreckitLeague.DesktopVK\WreckitLeague.DesktopVK.csproj` (or DesktopGL / WindowsDX12)
- Run: `dotnet run --project WreckitLeague.DesktopVK\WreckitLeague.DesktopVK.csproj`
- Building any platform project automatically runs the content pipeline first via `BuildContent.targets` (`BeforeCompile`). Content sources live in `WreckitLeague.Content\Assets`.
- There are no tests to run.

## Architecture Notes

- **Entry point**: `GameMain` (Core) — a MonoGame `Game` subclass. Configures DI, the screen manager, and an 800x600 virtual resolution scaled via `BoxingViewportAdapter` + `CustomRenderTarget`.
- **DI**: Uses Microsoft.Extensions.DependencyInjection (not MonoGame's container). Services are auto-registered in `GameMain.ConfigureServices()` with `AddAllImplementationsAsSelf<T>` for `ISystem`, `ECSSystemCollection`, `Screen`, `IGameService`, and `IFactory` — new implementations of these interfaces are picked up automatically. Do not add manual registrations for them.
- **Screens**: Subclasses of MonoGame.Extended's `GameScreen` in `Core\Screens`. The starting screen is shown in `GameMain.LoadContent()`. Dispose the ECS `World` in `UnloadContent()` to avoid stale entities.
- **ECS**: MonoGame.Extended ECS. Each screen builds its own `World` with a `WorldBuilder`; systems are injected via constructor (primary constructors). System ordering matters: physics first, spawn before input, drawing last.
- **Physics**: Aether.Physics2D.MG wrapped in `Core\Physics` (`PhysicsService`, `PhysicsSystem`, `RigidBodyComponent`).
- **Content readers**: Custom asset types go in `WreckitLeague.ContentReaders`. Both Core and the Content builder reference this project, so reader code must stay compatible with both.

## Code Conventions

- .NET 10, nullable enabled, file-scoped namespaces.
- Primary constructors for DI-injected classes (e.g., `DrivingTestScreen`).
- Method and constructor parameters must be declared in alphabetical order, unless the method/constructor's doc comment explicitly states a different ordering is required.
- Screens and game services are `internal`; the marker interfaces `IGameService` / `IFactory` in `Core\Shared` drive auto-registration.
- XML doc comments on public members.
- Localization: user-facing strings go through `LocalizationManager` + resx resources (default English, plus `es-ES`, `fr-FR`).
- Comments should end with full stop.
- Public members and fields should be listed first at the top of a class, struct or enum, in alphabetical order. Below those should be private members and fields, again, in alphabetical order. Below all members and fields should be public methods, in alphabetical order. Lastly, private methods, again, in alphabetical order.

## Gotchas

- The large summary comment on `GameMain.cs` is the game's feature roadmap — treat it as a rough design document, not stale docs to delete.
- Don't add manual DI registrations for new systems/screens/services; auto-registration via marker interfaces handles that.
- Content changes: edit files under `WreckitLeague.Content\Assets`; the pipeline rebuilds when a platform project is built.
