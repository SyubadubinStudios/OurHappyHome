using OurHappyHome.Core;
using OurHappyHome.Core.Simulation;
using OurHappyHome.UI;
using ThreeNet;
using ThreeNet.Avalonia;

namespace OurHappyHome.Views;

/// <summary>
/// Mobile rendering: the scene goes straight into the platform's native surface under the UI
/// (<see cref="AppPlatform.GameSurface"/>) instead of through <see cref="ThreeNetView"/>, which reads every frame
/// back from the GPU and uploads it again as a bitmap. On a Mali tablet that round trip, and the GPU contention
/// with the UI compositor it causes, cost several times the frame itself.
/// </summary>
public sealed partial class GameScreen
{
    private ThreeNet.Renderer? _surfaceRenderer;
    private nint _surfaceWindow;
    private readonly System.Diagnostics.Stopwatch _surfaceClock = new();
    private TimeSpan _lastSurfaceFrame;

    /// <summary>Statistics of whichever renderer draws the scene.</summary>
    private FrameStats FrameStats => _surfaceRenderer?.Stats ?? _view.Stats;

    private void AttachSurface()
    {
        if (AppPlatform.GameSurface is not { } surface)
        {
            return;
        }

        // The view stays for layout and input (pointer positions are relative to it) but draws nothing, so the
        // surface under the UI shows through.
        _view.Opacity = 0;
        surface.Changed += OnSurfaceChanged;
        surface.SetBufferScale(RenderScaleFor(_window.Settings.Quality));
        _surfaceClock.Restart();
    }

    private void DetachSurface()
    {
        if (AppPlatform.GameSurface is { } surface)
        {
            surface.Changed -= OnSurfaceChanged;
        }

        ResetSurfaceRenderer();
    }

    private void OnSurfaceChanged()
    {
        if (AppPlatform.GameSurface is not { } surface)
        {
            return;
        }

        if (surface.Window != _surfaceWindow)
        {
            // New or destroyed window: the renderer belongs to the old one.
            ResetSurfaceRenderer();
            return;
        }

        if (_surfaceRenderer is { } renderer && surface.Width > 0 && (renderer.Width != surface.Width || renderer.Height != surface.Height))
        {
            renderer.Resize(surface.Width, surface.Height);
        }
    }

    private void ResetSurfaceRenderer()
    {
        _surfaceRenderer?.Dispose();
        _surfaceRenderer = null;
        _surfaceWindow = 0;
        if (AppPlatform.GameSurface is { } surface && _renderer is not null)
        {
            surface.SetBufferScale(RenderScaleFor(_window.Settings.Quality));
        }
    }

    private void RenderToSurface()
    {
        if (_renderer is null || AppPlatform.GameSurface is not { } surface || surface.Window == 0 || surface.Width <= 0)
        {
            return;
        }

        try
        {
            if (_surfaceRenderer is null)
            {
                _surfaceRenderer = ThreeNet.Renderer.CreateForAndroid(surface.Window, QualityOptions(_window.Settings.Quality) with
                {
                    Width = surface.Width,
                    Height = surface.Height,
                    BgraOutput = false,
                });
                _surfaceWindow = surface.Window;
            }

            TimeSpan now = _surfaceClock.Elapsed;
            float dt = _lastSurfaceFrame == TimeSpan.Zero ? 1f / MobileFrameRate : (float)(now - _lastSurfaceFrame).TotalSeconds;
            _lastSurfaceFrame = now;
            OnFrame(_view, new FrameEventArgs(_surfaceRenderer, dt, now.TotalSeconds));
            if (_renderer is not null && _surfaceRenderer is not null)
            {
                _surfaceRenderer.Render(_renderer.Scene, _renderer.CameraNode);
            }
        }
        catch (ThreeNetException ex)
        {
            AppPlatform.Log("surface render failed: " + ex.Message);
            Notify(Loc.T($"Grafis gagal: {ex.Message}", $"Graphics failed: {ex.Message}"), "⚠", NoticeKind.Danger);
            _frameTimer?.Stop();
        }
    }
}
