using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace WreckitLeague.Core.Shared;

/// <summary>
/// Renders game output to a virtual-resolution render target and scales it to fit the display.
/// </summary>
/// <remarks>
/// There seems to be some issue currently with using this with the Vulkan backend, where the 
/// render target is not displayed correctly and is shifted to the right side of the screen, so 
/// for now just use the GL or DX12 platforms. Not sure if this is a MonoGame issue or a Vulkan 
/// issue, or an issue with some of the code in this project.
/// <param name="_graphicsDevice">Provides graphics device access and viewport scaling.</param>
/// <param name="_spriteBatch">Draws the render target to the screen.</param>
internal class CustomRenderTarget(GraphicsDevice _graphicsDevice, SpriteBatch _spriteBatch)
{
    private Color? _clearScreenColour = Color.AliceBlue;
    private Rectangle _destinationRectangle;
    private RenderTarget2D _renderTarget = default!;

    /// <summary>
    /// Begins rendering to the custom render target and clears it when a clear color is configured.
    /// </summary>
    public void Begin()
    {
        _graphicsDevice.SetRenderTarget(_renderTarget);

        if (_clearScreenColour is not null)
            _graphicsDevice.Clear(_clearScreenColour.Value);
    }

    /// <summary>
    /// Draws the render target to the screen.
    /// </summary>
    public void Draw()
    {
        // We're done using render target to draw.
        _graphicsDevice.SetRenderTarget(null);

        // Now, we draw the render target to the 'real' screen.
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _spriteBatch.Draw(_renderTarget, _destinationRectangle, Color.White);
        _spriteBatch.End();
    }

    /// <summary>
    /// Initializes the virtual render target and calculates the destination rectangle for aspect-preserving scaling.
    /// </summary>
    /// <param name="virtualScreenWidth">The width of the virtual render target.</param>
    /// <param name="virtualScreenHeight">The height of the virtual render target.</param>
    /// <param name="clearScreenColour">The optional color used to clear the screen.</param>
    public void InitialiseRenderDestination(int virtualScreenWidth, int virtualScreenHeight, Color? clearScreenColour = null)
    {
        // Create our 'virtual' render target.
        _renderTarget = new RenderTarget2D(_graphicsDevice, virtualScreenWidth, virtualScreenHeight);

        // Set the screen 'clear' colour (if we're clearing the screen at all).
        if (clearScreenColour is not null)
            _clearScreenColour = clearScreenColour.Value;

        // Now setup scaling so everything looks right no matter the real resolution.
        var viewportSize = _graphicsDevice.Viewport.Bounds.Size;

        var scaleX = (float)viewportSize.X / _renderTarget.Width;
        var scaleY = (float)viewportSize.Y / _renderTarget.Height;
        var scale = Math.Min(scaleX, scaleY);

        var destinationWidth = (int)(_renderTarget.Width * scale);
        var destinationHeight = (int)(_renderTarget.Height * scale);

        var destinationX = (viewportSize.X - destinationWidth) / 2;
        var destinationY = (viewportSize.Y - destinationHeight) / 2;

        _destinationRectangle = new Rectangle(destinationX, destinationY, destinationWidth, destinationHeight);
    }
}
