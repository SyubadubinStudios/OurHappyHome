using Android.Content.PM;
using Android.OS;
using Android.Runtime;
using Android.Views;
using Avalonia;
using Avalonia.Android;
using OurHappyHome.Core;
using OurHappyHome.Views;

namespace OurHappyHome.Droid;

/// <summary>The Android application: unpacks the game content and starts Avalonia with <see cref="App"/>.</summary>
[global::Android.App.Application]
public sealed class AndroidApp(IntPtr javaReference, JniHandleOwnership transfer)
    : AvaloniaAndroidApplication<App>(javaReference, transfer)
{
    public override void OnCreate()
    {
        NativeLibraries.MapLibAndroid();
        AppPlatform.IsMobile = true;
        GameSettings.DefaultQuality = GraphicsQuality.Medium;
        AppPlatform.Log = message => global::Android.Util.Log.Info("OHH", message);
        AppPlatform.ContentRoot = AssetInstaller.Install(this);
        AppPlatform.OpenAudio = AndroidAudioOutput.Open;
        AppPlatform.CloseAudio = AndroidAudioOutput.Close;
        base.OnCreate();
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) =>
        base.CustomizeAppBuilder(builder)
            .WithInterFont()
            .With(new AndroidPlatformOptions
            {
                // CPU drawing of the UI, so Avalonia's compositor does not compete with ThreeNet for the GPU.
                RenderingMode = [AndroidRenderingMode.Software],
            });
}

/// <summary>The single game screen: landscape, fullscreen, screen kept on while playing.</summary>
[global::Android.App.Activity(
    Label = "Our Happy Home",
    Theme = "@style/OurHappyHome.Theme",
    Icon = "@mipmap/ic_launcher",
    RoundIcon = "@mipmap/ic_launcher_round",
    MainLauncher = true,
    Exported = true,
    LaunchMode = LaunchMode.SingleTask,
    ScreenOrientation = ScreenOrientation.SensorLandscape,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Keyboard
        | ConfigChanges.KeyboardHidden | ConfigChanges.Navigation | ConfigChanges.Density)]
public sealed class MainActivity : AvaloniaMainActivity
{
    /// <summary>
    /// Render the 3D scene into a native surface under the UI (<see cref="GameSurface"/>) instead of through
    /// ThreeNetView's readback. Off: the renderer presents to the surface, but the scene does not show up under
    /// Avalonia's layer yet (the screen stays white with either the EGL or the software UI renderer).
    /// </summary>
    private const bool UseNativeSurface = false;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        GameSurface? surface = null;
        if (UseNativeSurface)
        {
            // The UI checks for the surface when it attaches (inside base.OnCreate), so it must exist first.
            surface = new GameSurface(this);
            AppPlatform.GameSurface = surface;
        }

        base.OnCreate(savedInstanceState);
        if (surface is not null)
        {
            AttachGameSurface(surface);
        }
        AppPlatform.Quit = FinishAndRemoveTask;
        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        HideSystemBars();
    }

    /// <summary>Puts the 3D surface under Avalonia's view (see <see cref="GameSurface"/>).</summary>
    private void AttachGameSurface(GameSurface surface)
    {
        if (FindViewById<ViewGroup>(global::Android.Resource.Id.Content) is not { } content || content.ChildCount == 0)
        {
            AppPlatform.GameSurface = null;
            return;
        }

        View avalonia = content.GetChildAt(0)!;
        GameSurface.MakeTranslucent(avalonia);
        content.AddView(surface.View, 0, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
    }

    /// <summary>
    /// Avalonia ignores pointers whose tool type is Unknown. Real fingers report Finger, but injected input
    /// (adb, UI automation, some accessibility services) reports Unknown; treat those as a finger too.
    /// </summary>
    public override bool DispatchTouchEvent(MotionEvent? e)
    {
        if (e is null || e.PointerCount == 0 || e.GetToolType(0) != MotionEventToolType.Unknown)
        {
            return base.DispatchTouchEvent(e);
        }

        int count = e.PointerCount;
        MotionEvent.PointerProperties[] properties = new MotionEvent.PointerProperties[count];
        MotionEvent.PointerCoords[] coords = new MotionEvent.PointerCoords[count];
        for (int i = 0; i < count; i++)
        {
            properties[i] = new MotionEvent.PointerProperties();
            e.GetPointerProperties(i, properties[i]);
            if (properties[i].ToolType == MotionEventToolType.Unknown)
            {
                properties[i].ToolType = MotionEventToolType.Finger;
            }

            coords[i] = new MotionEvent.PointerCoords();
            e.GetPointerCoords(i, coords[i]);
        }

        using MotionEvent finger = MotionEvent.Obtain(e.DownTime, e.EventTime, e.Action, count, properties, coords,
            e.MetaState, e.ButtonState, e.XPrecision, e.YPrecision, e.DeviceId, e.EdgeFlags, e.Source, e.Flags)!;
        return base.DispatchTouchEvent(finger);
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus)
        {
            HideSystemBars();
        }
        else
        {
            GameHost.Current?.ReleaseKeys();
        }
    }

    protected override void OnPause()
    {
        // Android may close a backgrounded app at any time: save now.
        GameHost.Current?.Suspend();
        AndroidAudioOutput.Pause();
        base.OnPause();
    }

    protected override void OnResume()
    {
        base.OnResume();
        AndroidAudioOutput.Resume();
    }

    private void HideSystemBars()
    {
        if (Window is not { } window)
        {
            return;
        }

        if (Build.VERSION.SdkInt >= BuildVersionCodes.R)
        {
            window.SetDecorFitsSystemWindows(false);
            if (window.InsetsController is { } insets)
            {
                insets.Hide(WindowInsets.Type.SystemBars());
                insets.SystemBarsBehavior = (int)WindowInsetsControllerBehavior.ShowTransientBarsBySwipe;
            }
        }
        else
        {
#pragma warning disable CS0618, CA1422 // Immersive flags are the only way before Android 11.
            window.DecorView.SystemUiVisibility = (StatusBarVisibility)(SystemUiFlags.ImmersiveSticky | SystemUiFlags.Fullscreen
                | SystemUiFlags.HideNavigation | SystemUiFlags.LayoutFullscreen | SystemUiFlags.LayoutHideNavigation | SystemUiFlags.LayoutStable);
#pragma warning restore CS0618, CA1422
        }
    }
}

/// <summary>
/// Avalonia.Android P/Invokes <c>[DllImport("android")]</c> (Choreographer frame callbacks, native windows).
/// The runtime here only probes the bare name <c>android</c>, never <c>libandroid.so</c>, so those calls fail:
/// with no Choreographer the UI thread spins at 100% and touches are never handled. Map the name explicitly.
/// </summary>
internal static class NativeLibraries
{
    [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "setenv")]
    private static extern int SetEnv(string name, string value, int overwrite);

    /// <summary>
    /// Switches ThreeNet's wgpu core from Vulkan to GLES. Not used: on the Mali-G51 test tablet the GLES backend
    /// runs without errors but every frame comes out empty (all zero pixels, also in ThreeNet's own HEAD), so its
    /// frame times look fast but mean nothing. WGPU_BACKEND is read with libc getenv, so it is set natively.
    /// </summary>
    public static void UseGlesBackend() => SetEnv("WGPU_BACKEND", "gl", 0);

    public static void MapLibAndroid()
    {
        // Only Avalonia.Android: ThreeNet registers its own resolver and fails if one is already set.
        try
        {
            System.Runtime.InteropServices.NativeLibrary.SetDllImportResolver(typeof(AvaloniaMainActivity).Assembly, Resolve);
        }
        catch (InvalidOperationException)
        {
            // Already has a resolver.
        }
    }

    private static nint Resolve(string name, System.Reflection.Assembly assembly, System.Runtime.InteropServices.DllImportSearchPath? path)
    {
        if (name is "android" or "libandroid")
        {
            return System.Runtime.InteropServices.NativeLibrary.Load("libandroid.so");
        }

        return System.Runtime.InteropServices.NativeLibrary.TryLoad(name, assembly, path, out nint handle) ? handle : nint.Zero;
    }
}
