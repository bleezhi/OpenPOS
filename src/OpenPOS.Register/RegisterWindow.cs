using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace OpenPOS.Register;

public sealed class RegisterWindow : Window
{
    public RegisterWindow()
    {
        Title = "OpenPOS Register";
        Width = 1280;
        Height = 800;
        MinWidth = 1024;
        MinHeight = 680;
        Background = Brush.Parse("#101820");
        Foreground = Brushes.White;

        var header = new Border
        {
            Background = Brush.Parse("#17324D"),
            Padding = new Thickness(18, 12),
            Child = new DockPanel
            {
                Children =
                {
                    new TextBlock
                    {
                        Text = "OPENPOS  /  REGISTER 01",
                        FontSize = 22,
                        FontWeight = FontWeight.Bold,
                        VerticalAlignment = VerticalAlignment.Center
                    },
                    new TextBlock
                    {
                        Text = "CASHIER: NOT LOGGED IN     |     LANE: 01     |     OFFLINE",
                        FontSize = 14,
                        VerticalAlignment = VerticalAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Right
                    }
                }
            }
        };

        var scanBox = new TextBox
        {
            Watermark = "Scan barcode or enter PLU...",
            FontSize = 24,
            Height = 64,
            VerticalContentAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 14)
        };

        var receipt = new Border
        {
            Background = Brush.Parse("#F0F1E9"),
            Padding = new Thickness(18),
            Child = new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    new TextBlock { Text = "ITEM                         QTY       PRICE", Foreground = Brushes.Black, FontFamily = FontFamily.Monospace, FontSize = 17 },
                    new Border { Height = 1, Background = Brush.Parse("#89918B") },
                    new TextBlock { Text = "No items scanned", Foreground = Brush.Parse("#4A554F"), FontSize = 20, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 80) },
                    new Border { Height = 1, Background = Brush.Parse("#89918B") },
                    new TextBlock { Text = "TOTAL                                      0.00 PLN", Foreground = Brushes.Black, FontFamily = FontFamily.Monospace, FontSize = 24, FontWeight = FontWeight.Bold }
                }
            }
        };

        var actions = new UniformGrid { Columns = 3, Rows = 4, Margin = new Thickness(14, 0, 0, 0) };
        string[] labels = ["QUANTITY", "PRICE CHECK", "VOID ITEM", "DISCOUNT", "SUSPEND", "RECALL", "CASH", "CARD", "SPLIT", "NO SALE", "MANUAL DRAWER", "TOTAL"];
        foreach (var label in labels)
        {
            actions.Children.Add(new Button
            {
                Content = label,
                FontSize = 17,
                FontWeight = FontWeight.Bold,
                Margin = new Thickness(4),
                MinHeight = 76
            });
        }

        var body = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("3*,2*"),
            Margin = new Thickness(18),
            Children =
            {
                new StackPanel
                {
                    Spacing = 10,
                    Children = { scanBox, receipt }
                },
                actions
            }
        };
        Grid.SetColumn(actions, 1);

        Content = new DockPanel
        {
            Children =
            {
                header,
                new Border { Padding = new Thickness(18, 10), Child = body }
            }
        };
        DockPanel.SetDock(header, Dock.Top);
    }
}
