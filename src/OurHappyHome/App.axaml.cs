using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using OurHappyHome.Views;

namespace OurHappyHome;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
#if !ANDROID
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }
        else
#endif
        if (ApplicationLifetime is ISingleViewApplicationLifetime single)
        {
            // Android: the host is the whole screen.
            single.MainView = new GameHost();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
