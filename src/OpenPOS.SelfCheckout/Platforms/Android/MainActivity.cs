using Android.App;
using Avalonia;
using Avalonia.Android;

namespace OpenPOS.SelfCheckout;

[Activity(Label = "OpenPOS Self-Checkout", Theme = "@style/MyTheme.NoActionBar", MainLauncher = true, Exported = true)]
public class MainActivity : AvaloniaMainActivity<App>
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) => builder
        .WithInterFont()
        .LogToTrace();
}