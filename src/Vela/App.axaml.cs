using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Vela.Core;
using Vela.Platform;
using Vela.Views;

namespace Vela;

public class App : Application
{
    public static Settings Settings = null!;
    public static string[] Args = [];

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public static void ApplyTheme() => Current!.RequestedThemeVariant = Settings.Theme switch
    {
        "light" => ThemeVariant.Light, "system" => ThemeVariant.Default, _ => ThemeVariant.Dark,
    };

    public override void OnFrameworkInitializationCompleted()
    {
        ApplyTheme();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
        {
            var w = new MainWindow(Settings);
            d.MainWindow = w;
            d.ShutdownMode = Avalonia.Controls.ShutdownMode.OnMainWindowClose;
            w.HandleArgs(Args);
            w.Opened += async (_, _) =>
            {
                await Task.Delay(5000); // 不影响启动和开始播放
                if (Settings.LastUpdateCheck != default) await Task.Run(Updater.CleanUp);
                Ui.Fire(w.CheckUpdate(false));
            };
            if (Settings.SingleInstance) SingleInstance.Listen(a => Dispatcher.UIThread.Post(() => { w.HandleArgs(a); w.BringToFront(); }));
        }
        base.OnFrameworkInitializationCompleted();
    }
}
