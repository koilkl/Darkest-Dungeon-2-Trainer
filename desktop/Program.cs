using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace DD2Trainer;

internal sealed class App : Application
{
    [STAThread]
    public static void Main(string[] args)
    {
        var app = AppBuilder.Configure<App>().UseSkia();
        if (OperatingSystem.IsMacOS()) app.UseAvaloniaNative();
        else app.UseWin32();
        app.StartWithClassicDesktopLifetime(args);
    }

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = ThemeVariant.Dark;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime life) life.MainWindow = new TrainerWindow();
        base.OnFrameworkInitializationCompleted();
    }
}
