using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace OpenPOS.SelfCheckout;

public sealed class App : Avalonia.Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new SelfCheckoutWindow();
        else if (ApplicationLifetime is ISingleViewApplicationLifetime mobile)
            mobile.MainView = new SelfCheckoutView();
        base.OnFrameworkInitializationCompleted();
    }
}