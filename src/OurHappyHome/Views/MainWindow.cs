using Avalonia.Controls;
using Avalonia.Platform;

namespace OurHappyHome.Views;

/// <summary>The desktop window: a frame around <see cref="GameHost"/>. Not used on Android.</summary>
public sealed class MainWindow : Window
{
    public MainWindow()
    {
        Host = new GameHost();
        Title = "Our Happy Home";
        Width = 1440;
        Height = 860;
        MinWidth = 1100;
        MinHeight = 700;
        Background = Host.Background;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        try
        {
            Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://OurHappyHome/Assets/icon.ico")));
        }
        catch (Exception)
        {
            // The icon is cosmetic.
        }

        if (Host.Settings.Fullscreen)
        {
            WindowState = WindowState.FullScreen;
        }

        AppPlatform.Quit = Close;
        AppPlatform.SetFullscreen = on => WindowState = on ? WindowState.FullScreen : WindowState.Normal;
        Content = Host;

        Deactivated += (_, _) => Host.ReleaseKeys();
        Closing += (_, _) => Host.Shutdown();
    }

    public GameHost Host { get; }
}
