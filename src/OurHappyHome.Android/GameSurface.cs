using System.Runtime.InteropServices;
using Android.Content;
using Android.Graphics;
using Android.Runtime;
using Android.Views;

namespace OurHappyHome.Droid;

/// <summary>
/// A <see cref="SurfaceView"/> placed under Avalonia's view. The game renders the 3D scene straight into it with
/// <c>Renderer.CreateForAndroid</c>; Avalonia's surface is made translucent and stacked above it, so the HUD
/// draws over the scene without the scene ever passing through the CPU.
/// </summary>
internal sealed class GameSurface : Java.Lang.Object, ISurfaceHolderCallback, INativeGameSurface
{
    private readonly SurfaceView _view;
    private double _scale = 0.5;

    public GameSurface(Context context)
    {
        _view = new SurfaceView(context);
        _view.Holder!.AddCallback(this);
    }

    public View View => _view;

    public nint Window { get; private set; }

    public int Width { get; private set; }

    public int Height { get; private set; }

    public int ViewWidth => _view.Width;

    public int ViewHeight => _view.Height;

    public event Action? Changed;

    public void SetBufferScale(double scale)
    {
        _scale = Math.Clamp(scale, 0.1, 1.0);
        ApplyBufferSize();
    }

    private void ApplyBufferSize()
    {
        if (_view.Width <= 0 || _view.Height <= 0)
        {
            return;
        }

        int w = Math.Max(1, (int)Math.Round(_view.Width * _scale));
        int h = Math.Max(1, (int)Math.Round(_view.Height * _scale));
        if (w != Width || h != Height)
        {
            // The holder reports the new size through SurfaceChanged.
            _view.Holder!.SetFixedSize(w, h);
        }
    }

    public void SurfaceCreated(ISurfaceHolder holder)
    {
        Window = ANativeWindow_fromSurface(JNIEnv.Handle, holder.Surface!.Handle);
        _view.Post(ApplyBufferSize);
    }

    public void SurfaceChanged(ISurfaceHolder holder, [GeneratedEnum] Format format, int width, int height)
    {
        Width = width;
        Height = height;
        Changed?.Invoke();
    }

    public void SurfaceDestroyed(ISurfaceHolder holder)
    {
        nint window = Window;
        Window = 0;
        Width = 0;
        Height = 0;
        // The renderer must let go of the window before it is released.
        Changed?.Invoke();
        if (window != 0)
        {
            ANativeWindow_release(window);
        }
    }

    /// <summary>Stacks Avalonia's surface over this one and gives it an alpha channel.</summary>
    public static void MakeTranslucent(View avaloniaRoot)
    {
        foreach (SurfaceView surface in SurfaceViews(avaloniaRoot))
        {
            surface.SetZOrderOnTop(true);
            surface.Holder?.SetFormat(Format.Translucent);
        }
    }

    private static IEnumerable<SurfaceView> SurfaceViews(View view)
    {
        if (view is SurfaceView surface)
        {
            yield return surface;
        }
        else if (view is ViewGroup group)
        {
            for (int i = 0; i < group.ChildCount; i++)
            {
                if (group.GetChildAt(i) is { } child)
                {
                    foreach (SurfaceView found in SurfaceViews(child))
                    {
                        yield return found;
                    }
                }
            }
        }
    }

    [DllImport("android")]
    private static extern nint ANativeWindow_fromSurface(nint env, nint surface);

    [DllImport("android")]
    private static extern void ANativeWindow_release(nint window);
}
