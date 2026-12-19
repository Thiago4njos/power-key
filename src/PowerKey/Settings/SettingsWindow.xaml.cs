using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PowerKey.Popup;

namespace PowerKey.Settings;

public partial class SettingsWindow : Window
{
    private static readonly char[] Spaces = [' ', '\t', ','];
    private readonly ConfigStore _store;

    public SettingsWindow(ConfigStore store)
    {
        InitializeComponent();
#pragma warning disable WPF0001 // tema Fluent do .NET: segue claro/escuro do Windows
        ThemeMode = ThemeMode.System;
#pragma warning restore WPF0001
        _store = store;
        var c = store.Current;
        SizeSlider.Value = c.SizePercent;
        Tint.Value = c.OpacityPercent;
        Hold.Value = c.HoldMs;
        Variants.Text = string.Join("\n", c.Variants.Select(v => $"{v.Key}: {string.Join(' ', v.Value)}"));
        Ignored.Text = string.Join("\n", c.IgnoredApps);
        CaretOnly.Text = string.Join("\n", c.CaretOnlyApps);
    }

    private void PreviewChanged(object sender, RoutedEventArgs e)
    {
        if (_store is null || Preview.ActualWidth < 1) return;
        double s = VisualTreeHelper.GetDpi(this).DpiScaleX, width = Preview.ActualWidth, height = Preview.ActualHeight;
        int bw = (int)Math.Ceiling(width * s), bh = (int)Math.Ceiling(height * s);

        // Fundo de exemplo: cores e texto, para julgar transparência e leitura ao mesmo tempo.
        var drawing = new DrawingVisual();
        using (var d = drawing.RenderOpen())
        {
            d.DrawRectangle(new LinearGradientBrush([new(Color.FromRgb(59, 26, 143), 0), new(Color.FromRgb(224, 68, 124), .55), new(Color.FromRgb(255, 176, 74), 1)], 20), null, new Rect(0, 0, width, height));
            d.DrawEllipse(new SolidColorBrush(Color.FromRgb(25, 195, 216)), null, new Point(width * .62, height * .45), 44, 44);
            var text = new FormattedText("Preciso revisar o arquivo\nantes da reunião de hoje", System.Globalization.CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI"), 20, Brushes.White, s) { LineHeight = 34 };
            d.DrawText(text, new Point(24, 36));
        }
        var backdrop = new RenderTargetBitmap(bw, bh, 96 * s, 96 * s, PixelFormats.Pbgra32);
        backdrop.Render(drawing);

        string[] options = [.. _store.Current.Variants.GetValueOrDefault("a", ["á", "ã", "à", "â"]).Take(8)];
        double k = SizeSlider.Value / 100;
        var (w, h, radius, _) = PopupView.Measure(options.Length, k);
        int pw = Math.Min(bw, (int)Math.Round(w * s)), ph = Math.Min(bh, (int)Math.Round(h * s));
        int x = Math.Clamp((int)(24 * s), 0, bw - pw), y = (bh - ph) / 2;
        var pixels = new byte[pw * ph * 4];
        backdrop.CopyPixels(new Int32Rect(x, y, pw, ph), pixels, pw * 4, 0);
        var theme = GlassTheme.For(pixels, Tint.Value / 100);
        var view = new PopupView(options, new ImageBrush(GlassRenderer.Render(pixels, pw, ph, radius, s, k, theme)) { Stretch = Stretch.Fill }, theme, k);
        view.Select(1);
        Canvas.SetLeft(view, x / s);
        Canvas.SetTop(view, y / s);
        Preview.Children.Clear();
        Preview.Children.Add(new Image { Source = backdrop, Width = width, Height = height });
        Preview.Children.Add(view);
    }

    private static string[] Lines(string text) => text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private void Save(object sender, RoutedEventArgs e)
    {
        var variants = new Dictionary<string, string[]>();
        foreach (string line in Lines(Variants.Text))
        {
            int colon = line.IndexOf(':');
            string letter = colon < 0 ? "" : line[..colon].Trim().ToLowerInvariant();
            string[] options = colon < 0 ? [] : line[(colon + 1)..].Split(Spaces, StringSplitOptions.RemoveEmptyEntries);
            if (letter.Length != 1 || letter[0] is < 'a' or > 'z' || options.Length == 0 || !variants.TryAdd(letter, options))
            {
                MessageBox.Show(this, $"Não entendi esta linha de Variações:\n\n{line}\n\nUse uma linha por letra de a a z, por exemplo:  c: ç ć č", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                Variants.Focus();
                return;
            }
        }
        try
        {
            _store.Save(new AppConfig { HoldMs = (int)Hold.Value, SizePercent = (int)SizeSlider.Value, OpacityPercent = (int)Tint.Value, Variants = variants, IgnoredApps = [.. Lines(Ignored.Text)], CaretOnlyApps = [.. Lines(CaretOnly.Text)] });
            Close();
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Não foi possível salvar em {_store.FilePath}:\n\n{ex.Message}", Title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Cancel(object sender, RoutedEventArgs e) => Close();

    private void OpenFile(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo("notepad.exe", $"\"{_store.FilePath}\"") { UseShellExecute = true });
}
