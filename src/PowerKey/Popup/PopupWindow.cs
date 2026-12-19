using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PowerKey.Native;

namespace PowerKey.Popup;

/// <summary>Painel de acentos. Nunca recebe foco; quem abre decide quando fechar.</summary>
public sealed class PopupWindow : Window
{
    private readonly nint _hwnd;
    private CaretLocator.Pt _mouse;
    private PopupView? _view;

    /// <summary>Área do painel na tela, sem a sombra. Lida também pela thread do hook.</summary>
    public PxRect PanelBounds { get; private set; }
    public event Action<int>? Picked;
    public event Action<int>? Hovered;

    // Guardado em campo para o coletor de lixo não apagar o callback enquanto o Windows o usa.
    private readonly Win32.HookProc _vetoActivation;

    public PopupWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        UseLayoutRounding = true;

        _hwnd = new WindowInteropHelper(this).EnsureHandle();
        long ex = Win32.GetWindowLongPtr(_hwnd, Win32.GWL_EXSTYLE);
        Win32.SetWindowLongPtr(_hwnd, Win32.GWL_EXSTYLE,
            (nint)(ex | Win32.WS_EX_NOACTIVATE | Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_TOPMOST));
        HwndSource.FromHwnd(_hwnd)!.AddHook((nint _, int msg, nint _, nint _, ref bool handled) =>
        {
            if (msg != Win32.WM_MOUSEACTIVATE) return 0;
            handled = true;
            return Win32.MA_NOACTIVATE;
        });

        // WS_EX_NOACTIVATE não basta: ao trocar de monitor com outro DPI, o WPF reposiciona a janela ativando-a.
        _vetoActivation = (code, w, l) =>
            code == Win32.HCBT_ACTIVATE && w == _hwnd ? 1 : Win32.CallNextHookEx(0, code, w, l);
        nint hook = Win32.SetWindowsHookEx(Win32.WH_CBT, _vetoActivation, 0, Win32.GetCurrentThreadId());
        Closed += (_, _) => Win32.UnhookWindowsHookEx(hook);
    }

    /// <param name="letter">Retângulo da letra digitada, em pixels da tela.</param>
    public void Open(IReadOnlyList<string> options, PxRect letter, PopupStyle style)
    {
        if (IsVisible) { Dismiss(); Win32.DwmFlush(); } // não capturar o próprio pop-up

        double k = style.Scale;
        var (panelW, panelH, radius, padX) = PopupView.Measure(options.Count, k);
        var (work, s) = Win32.MonitorFor(letter);
        int Px(double v) => (int)Math.Round(v * s);
        int w = Px(panelW), h = Px(panelH), edge = Px(8), gap = Px(Math.Max(4, 6 * k)), m = Px(40 * Math.Max(1, k));
        int x = Math.Max(work.Left + edge, Math.Min(letter.Left - Px(padX), work.Right - w - edge));
        int y = letter.Top - h - gap;
        bool below = y < work.Top + edge;
        if (below) y = letter.Bottom + gap;
        PanelBounds = new PxRect { Left = x, Top = y, Right = x + w, Bottom = y + h };
        CaretLocator.GetCursorPos(out _mouse);

        // Entra no monitor certo antes de montar, para o WPF adotar o DPI dele.
        Win32.SetWindowPos(_hwnd, Win32.HWND_TOPMOST, x - m, y - m, w + m * 2, h + m * 2, Win32.SWP_NOACTIVATE);

        byte[]? back = Win32.CaptureScreen(x, y, w, h);
        var theme = back is null ? GlassTheme.Dark : GlassTheme.For(back, style.Opacity);
        Brush glass = back is null
            ? new SolidColorBrush(Color.FromRgb(44, 44, 48))
            : new ImageBrush(GlassRenderer.Render(back, w, h, radius, s, k, theme)) { Stretch = Stretch.Fill };

        _view = new PopupView(options, glass, theme, k) { RenderTransformOrigin = new Point(Math.Min(.5, 24 * k / panelW), below ? 0 : 1) };
        for (int i = 0; i < options.Count; i++) Connect(_view.Columns[i], i);
        Content = new Grid { Children = { _view } };
        Show();
        Win32.SetWindowPos(_hwnd, Win32.HWND_TOPMOST, x - m, y - m, w + m * 2, h + m * 2, Win32.SWP_NOACTIVATE);
        Animate(_view);
    }

    private void Connect(UIElement column, int index)
    {
        // Só conta como hover se o mouse andou; senão, abrir sob o mouse já selecionaria algo.
        column.MouseMove += (_, _) =>
        {
            CaretLocator.GetCursorPos(out var p);
            if (p.X == _mouse.X && p.Y == _mouse.Y) return;
            _mouse = p;
            Hovered?.Invoke(index);
        };
        column.MouseLeftButtonDown += (_, e) => { e.Handled = true; Picked?.Invoke(index); };
    }

    public void Dismiss()
    {
        if (!IsVisible) return;
        Content = null; // evita um quadro antigo na próxima abertura
        UpdateLayout();
        Hide();
    }

    public void Select(int index) => _view?.Select(index);

    private static void Animate(UIElement e)
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        var time = TimeSpan.FromMilliseconds(120);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var scale = new ScaleTransform(1, 1);
        e.RenderTransform = scale;
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(.95, 1, time) { EasingFunction = ease });
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(.95, 1, time) { EasingFunction = ease });
        e.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, time) { EasingFunction = ease });
    }
}
