namespace OurHappyHome;

/// <summary>
/// The few things that differ between the desktop build and the Android build.
/// Each head (desktop <c>Program</c>, Android <c>MainActivity</c>) fills these in before the app starts.
/// </summary>
public static class AppPlatform
{
    /// <summary>True on phones and tablets: shows touch controls and hides desktop-only options.</summary>
    public static bool IsMobile { get; set; }

    /// <summary>Folder that holds <c>Assets/Models</c> and <c>Assets/Voice</c>.</summary>
    public static string ContentRoot { get; set; } = AppContext.BaseDirectory;

    /// <summary>Closes the app (desktop: the window; Android: the activity).</summary>
    public static Action Quit { get; set; } = () => { };

    /// <summary>Switches fullscreen on or off; null where the platform has no such choice.</summary>
    public static Action<bool>? SetFullscreen { get; set; }

    /// <summary>Command line <c>--screenshots &lt;folder&gt;</c> (desktop only).</summary>
    public static string? ScreenshotFolder { get; set; }

    /// <summary>
    /// Opens the audio engine. Desktop: ThreeNet's own output device. Android: an offline engine that the
    /// head streams into an <c>AudioTrack</c> (ThreeNet's device backend cannot start inside a .NET app there).
    /// </summary>
    public static Func<ThreeNet.AudioEngine> OpenAudio { get; set; } = ThreeNet.AudioEngine.Open;

    /// <summary>Stops whatever <see cref="OpenAudio"/> started besides the engine (Android's audio thread).</summary>
    public static Action? CloseAudio { get; set; }

    /// <summary>
    /// Priority for "when the UI has a moment" work. Avalonia on Android runs Background-priority jobs only when
    /// the UI thread is completely idle (seconds apart while the game renders), so use Input priority there.
    /// </summary>
    public static Avalonia.Threading.DispatcherPriority IdlePriority =>
        IsMobile ? Avalonia.Threading.DispatcherPriority.Input : Avalonia.Threading.DispatcherPriority.Background;

    /// <summary>
    /// A native surface under the UI that the 3D scene renders straight into (Android). Null on desktop, where
    /// <c>ThreeNetView</c> draws the scene into the window itself.
    /// </summary>
    public static INativeGameSurface? GameSurface { get; set; }

    /// <summary>Diagnostic log line (Android: logcat tag OHH).</summary>
    public static Action<string> Log { get; set; } = message => System.Diagnostics.Debug.WriteLine(message);

    public static string ModelsFolder => Path.Combine(ContentRoot, "Assets", "Models");

    public static string VoiceFolder => Path.Combine(ContentRoot, "Assets", "Voice");
}

/// <summary>
/// A platform surface behind the (transparent) UI. Reading every frame back from the GPU and handing it to the
/// UI as a bitmap costs more than the frame itself on phone GPUs; presenting to a surface of its own does not.
/// </summary>
public interface INativeGameSurface
{
    /// <summary>The <c>ANativeWindow*</c>, or 0 while the surface does not exist.</summary>
    nint Window { get; }

    /// <summary>Size of the surface's buffers in pixels (what the renderer draws).</summary>
    int Width { get; }

    int Height { get; }

    /// <summary>Size of the view on screen in pixels; the buffers are scaled up to it by the compositor.</summary>
    int ViewWidth { get; }

    int ViewHeight { get; }

    /// <summary>Raised when the surface is created, resized or destroyed. A renderer on the old window must be
    /// disposed inside the handler when <see cref="Window"/> changed.</summary>
    event Action? Changed;

    /// <summary>Renders at a fraction of the screen resolution; the system compositor scales it up for free.</summary>
    void SetBufferScale(double scale);
}
