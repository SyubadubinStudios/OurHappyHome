using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using OurHappyHome.Audio;
using OurHappyHome.Core;
using OurHappyHome.Core.Simulation;
using OurHappyHome.UI;

namespace OurHappyHome.Views;

/// <summary>Screens that want keyboard input.</summary>
public interface IKeyHandler
{
    bool KeyDown(KeyEventArgs e);

    void KeyUp(KeyEventArgs e);
}

/// <summary>
/// The root of the app on every platform. It owns settings and audio, and swaps
/// between the title menu, the game, and the About / credits screen. The desktop
/// <c>MainWindow</c> shows it as window content; on Android it is the single view.
/// </summary>
public sealed class GameHost : UserControl
{
    /// <summary>The layout the HUD was designed for; smaller screens are scaled down to it on mobile.</summary>
    private const double DesignWidth = 1180;
    private const double DesignHeight = 720;

    private readonly Grid _root = new();
    private readonly ContentControl _screen = new();
    private readonly Border _fade = new() { Background = Brushes.Black, Opacity = 0, IsHitTestVisible = false };
    private readonly LayoutTransformControl? _scaler;
    private readonly DispatcherTimer _menuAudio;
    private GameScreen? _game;
    private bool _started;

    public GameHost()
    {
        Current = this;
        Settings = GameSettings.Load();
        Loc.Language = Settings.Language;
        Ui.Settings = Settings;
        Audio = new AudioManager(Settings);
        Ui.Sounds = name => Audio.Play(name, gain: 0.5f);

        Background = Ui.B("#2B211C");
        Focusable = true;

        _root.Children.Add(_screen);
        _root.Children.Add(_fade);
        if (AppPlatform.IsMobile)
        {
            // Phones and tablets are smaller than a desktop window: scale the whole UI so the HUD keeps its layout.
            _scaler = new LayoutTransformControl { Child = _root };
            Content = _scaler;
            SizeChanged += (_, e) => UpdateScale(e.NewSize);
        }
        else
        {
            Content = _root;
        }

        _menuAudio = new DispatcherTimer(TimeSpan.FromMilliseconds(33), AppPlatform.IdlePriority, (_, _) =>
        {
            if (_game is null)
            {
                Audio.Update(0.033f, null, null);
            }
        });
        _menuAudio.Start();

        AddHandler(KeyDownEvent, OnKeyDownTunnel, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, OnKeyUpTunnel, Avalonia.Interactivity.RoutingStrategies.Tunnel);

        AttachedToVisualTree += (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is { } top)
            {
                top.BackRequested += OnBackRequested;
                if (AppPlatform.GameSurface is not null)
                {
                    // The 3D scene is on a native surface under the UI (the Android activity adds it, after this
                    // host is built): keep the UI see-through.
                    Background = Brushes.Transparent;
                    top.Background = Brushes.Transparent;
                    top.TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
                }
            }

            if (_started)
            {
                return;
            }

            _started = true;
            ShowMenu();
            if (AppPlatform.ScreenshotFolder is { } folder)
            {
                _ = new ScreenshotDirector(this, folder).RunAsync();
            }
        };
        DetachedFromVisualTree += (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is { } top)
            {
                top.BackRequested -= OnBackRequested;
            }
        };
    }

    /// <summary>The running host, for platform lifecycle hooks (Android pause / focus).</summary>
    public static GameHost? Current { get; private set; }

    public GameSettings Settings { get; }

    public AudioManager Audio { get; }

    public GameScreen? Game => _game;

    public Control? CurrentScreen => _screen.Content as Control;

    /// <summary>The control screenshots render: the scaled root on mobile, the host itself on desktop.</summary>
    public Control Surface => this;

    private void UpdateScale(Size size)
    {
        if (_scaler is null || size.Width <= 0 || size.Height <= 0)
        {
            return;
        }

        double scale = Math.Min(1.0, Math.Min(size.Width / DesignWidth, size.Height / DesignHeight));
        scale = Math.Max(0.45, scale);
        _scaler.LayoutTransform = new ScaleTransform(scale, scale);
    }

    /// <summary>Android back button / gesture: behaves like Escape (close panel, pause), quits from the menu.</summary>
    private void OnBackRequested(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        KeyEventArgs escape = new() { Key = Key.Escape, RoutedEvent = KeyDownEvent, Source = this };
        if (_screen.Content is IKeyHandler handler && handler.KeyDown(escape))
        {
            e.Handled = true;
            return;
        }

        if (_screen.Content is AboutScreen)
        {
            ShowMenu();
            e.Handled = true;
        }
    }

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11 && AppPlatform.SetFullscreen is { } setFullscreen)
        {
            Settings.Fullscreen = !Settings.Fullscreen;
            setFullscreen(Settings.Fullscreen);
            e.Handled = true;
            return;
        }

        if (_screen.Content is IKeyHandler handler && handler.KeyDown(e))
        {
            e.Handled = true;
        }
    }

    private void OnKeyUpTunnel(object? sender, KeyEventArgs e)
    {
        if (_screen.Content is IKeyHandler handler)
        {
            handler.KeyUp(e);
        }
    }

    /// <summary>Lets go of held keys (window lost focus, app went to the background).</summary>
    public void ReleaseKeys() => _game?.ReleaseKeys();

    /// <summary>Saves settings and the running game, e.g. when Android sends the app to the background.</summary>
    public void Suspend()
    {
        _game?.ReleaseKeys();
        if (_game is { } game && game.Session.State is not null)
        {
            game.Save(autosave: true);
        }

        Settings.Save();
    }

    /// <summary>Releases the renderer and audio; the app is closing.</summary>
    public void Shutdown()
    {
        _menuAudio.Stop();
        _game?.Shutdown();
        Settings.Save();
        Audio.Dispose();
    }

    public void Close() => AppPlatform.Quit();

    public async void Transition(Action swap)
    {
        _fade.IsHitTestVisible = true;
        for (int i = 0; i <= 8; i++)
        {
            _fade.Opacity = i / 8.0;
            await Task.Delay(16);
        }

        swap();
        await Task.Delay(30);
        for (int i = 8; i >= 0; i--)
        {
            _fade.Opacity = i / 8.0;
            await Task.Delay(20);
        }

        _fade.IsHitTestVisible = false;
    }

    public void ShowMenu()
    {
        _game?.Shutdown();
        _game = null;
        _screen.Content = new MenuScreen(this);
        Audio.SetMood(MusicMood.Cozy);
        Audio.SetAmbience("birds", 0.35f);
        Audio.SetAmbience("rain", 0f);
        Audio.SetAmbience("wind", 0f);
        Audio.SetAmbience("crickets", 0f);
        Audio.SetAmbience("fire", 0f);
        Audio.SetAmbience("ocean", 0f);
        Audio.SetAmbience("town", 0f);
    }

    public void ShowAbout() => Transition(() => _screen.Content = new AboutScreen(this));

    public void StartGame(GameSession session) => Transition(() =>
    {
        _game?.Shutdown();
        _game = new GameScreen(this, session);
        _screen.Content = _game;
        Audio.SetAmbience("birds", 0f);
    });

    /// <summary>Applies changed settings everywhere (language, text size, colours).</summary>
    public void ApplySettings()
    {
        Loc.Language = Settings.Language;
        Ui.Settings = Settings;
        Settings.Save();
        if (_screen.Content is MenuScreen)
        {
            _screen.Content = new MenuScreen(this);
        }

        _game?.ApplySettings();
    }
}
