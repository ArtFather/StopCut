using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace StopCut;

/// <summary>A modal popup showing a new leftover's ID, closed only with its Confirm button.</summary>
public static class LeftoverPopup
{
    public static void Show(string tag, string text)
    {
        var confirm = new Button
        {
            Content = "Confirm - leftover marked",
            FontSize = 20,
            Padding = new Thickness(24, 10, 24, 10),
            Margin = new Thickness(0, 18, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            IsDefault = true,
        };
        var panel = new StackPanel { Margin = new Thickness(28) };
        panel.Children.Add(new TextBlock { Text = "NEW LEFTOVER", FontSize = 16, FontWeight = FontWeights.Bold,
            Foreground = Brushes.DimGray, HorizontalAlignment = HorizontalAlignment.Center });
        panel.Children.Add(new TextBlock { Text = tag, FontSize = 54, FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x63, 0xB5)), TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center });
        panel.Children.Add(new TextBlock { Text = text, FontSize = 18, TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 8, 0, 0) });
        panel.Children.Add(confirm);

        var owner = Application.Current?.MainWindow;
        var window = new Window
        {
            Title = "Leftover",
            Content = panel,
            Width = 520,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = owner is { IsVisible: true } ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
            Owner = owner is { IsVisible: true } ? owner : null,
            ShowInTaskbar = false,
        };
        var confirmed = false;
        confirm.Click += (_, _) => { confirmed = true; window.Close(); };
        // Only the Confirm button closes it; the title-bar X and Esc do nothing.
        window.Closing += (_, e) => e.Cancel = !confirmed;
        window.ShowDialog();
    }
}
