using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace PowerKey.Popup;

/// <param name="Scale">1 = tamanho do macOS (letra de 24 px).</param>
/// <param name="Opacity">0 = vidro sem tinta, 1 = opaco.</param>
public readonly record struct PopupStyle(double Scale, double Opacity);

/// <summary>Desenho do painel, usado pelo pop-up de verdade e pela prévia das Configurações.</summary>
public sealed class PopupView : Grid
{
    private static readonly FontFamily Display = new("Segoe UI Variable Display, Segoe UI");
    private static readonly Brush Blue = new SolidColorBrush(Color.FromRgb(0x0A, 0x84, 0xFF));

    private readonly List<(Border Chip, TextBlock Text)> _cells = [];
    private readonly GlassTheme _theme;

    public List<FrameworkElement> Columns { get; } = [];

    /// <summary>Medidas do painel: largura, altura, raio e recuo lateral.</summary>
    public static (double Width, double Height, double Radius, double PadX) Measure(int count, double k)
    {
        double padX = (count == 1 ? 5 : 12) * k, width = count * 44 * k + padX * 2;
        return (width, 61 * k + NumberSize(k) * 1.35, count == 1 ? width / 2 : 22 * k, padX);
    }

    // Abaixo de 8,5 px o número deixa de ser legível, então ele para de encolher.
    private static double NumberSize(double k) => Math.Max(8.5, 11 * k);

    public PopupView(IReadOnlyList<string> options, Brush glass, GlassTheme theme, double k)
    {
        _theme = theme;
        (Width, Height, double radius, double padX) = Measure(options.Count, k);
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;

        var corner = new CornerRadius(radius);
        // Sombra numa camada própria, para não desfocar o texto.
        Children.Add(new Border
        {
            CornerRadius = corner, Background = new SolidColorBrush(Color.FromRgb(30, 30, 32)), Margin = new Thickness(1),
            Effect = new DropShadowEffect { BlurRadius = 30 * Math.Max(.6, k), ShadowDepth = 9 * Math.Max(.5, k), Direction = 270, Opacity = theme.Shadow },
        });
        Children.Add(new Border { CornerRadius = corner, Background = glass });
        Children.Add(new Border
        {
            CornerRadius = corner, BorderThickness = new Thickness(1), IsHitTestVisible = false,
            BorderBrush = new LinearGradientBrush(
                [new(theme.RimTop, 0), new(theme.RimLine, .35), new(theme.RimLine, .7), new(theme.RimBottom, 1)], 90),
        });

        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(padX, 6 * k, padX, 0) };
        if (theme.InkShadow > 0)
            row.Effect = new DropShadowEffect { BlurRadius = 3, ShadowDepth = 1, Direction = 270, Opacity = theme.InkShadow };
        for (int i = 0; i < options.Count; i++)
        {
            var text = new TextBlock
            {
                Text = options[i], FontFamily = Display, FontSize = 24 * k, Foreground = new SolidColorBrush(theme.Ink),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            };
            var chip = new Border { Width = 40 * k, Height = 42 * k, CornerRadius = new CornerRadius(14 * k), Child = text };
            var column = new StackPanel { Width = 44 * k, Background = Brushes.Transparent, Children = { chip } };
            column.Children.Add(new TextBlock
            {
                Text = i < 9 ? (i + 1).ToString() : "", FontFamily = Display, FontSize = NumberSize(k), Margin = new Thickness(0, 2 * k, 0, 0),
                Foreground = new SolidColorBrush(theme.Number), HorizontalAlignment = HorizontalAlignment.Center,
            });
            _cells.Add((chip, text));
            Columns.Add(column);
            row.Children.Add(column);
        }
        Children.Add(row);
    }

    public void Select(int index)
    {
        for (int i = 0; i < _cells.Count; i++)
        {
            bool on = i == index;
            _cells[i].Chip.Background = on ? Blue : Brushes.Transparent;
            _cells[i].Text.Foreground = on ? Brushes.White : new SolidColorBrush(_theme.Ink);
        }
    }
}
