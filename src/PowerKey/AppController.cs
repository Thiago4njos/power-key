using System.Windows.Threading;
using Microsoft.Win32;
using PowerKey.Keyboard;
using PowerKey.Native;
using PowerKey.Popup;
using PowerKey.Settings;

namespace PowerKey;

/// <summary>Liga hook, lógica e pop-up. A lógica roda sempre sob <see cref="_lock"/>.</summary>
internal sealed class AppController : IHoldHost, IDisposable
{
    private readonly Lock _lock = new();
    private readonly ConfigStore _config;
    private readonly Dispatcher _ui = Dispatcher.CurrentDispatcher;
    private readonly PopupWindow _popup = new();
    private readonly HoldEngine _engine;
    private readonly KeyboardHook _hook;
    private readonly Timer _timer;
    private int _timerToken;
    private bool _paused;
    private (nint Window, string Exe) _foreground;
    private PxRect _anchor;
    private bool _canvas;

    public AppController(ConfigStore config)
    {
        _config = config;
        _engine = new HoldEngine(this);
        _timer = new Timer(_ => { lock (_lock) _engine.HoldElapsed(_timerToken); });
        _popup.Picked += i => { lock (_lock) _engine.Pick(i); };
        _popup.Hovered += i => { lock (_lock) _engine.Hover(i); };
        _hook = new KeyboardHook(k => { lock (_lock) return _engine.OnKey(k); }, OnForeground, OnMouseDown);
        SystemEvents.SessionSwitch += OnSession;
        SystemEvents.PowerModeChanged += OnPower;
        GlassRenderer.WarmUp();
        CaretLocator.WarmUp();
    }

    public bool HookInstalled => _hook.Installed;

    public bool Paused
    {
        get => _paused;
        set { lock (_lock) { _paused = value; _engine.Reset(); } }
    }

    private void OnForeground() { lock (_lock) { _foreground = default; _engine.Reset(); } }
    private void OnMouseDown(int x, int y) { if (!_popup.PanelBounds.Contains(x, y)) lock (_lock) _engine.Reset(); }
    private void OnSession(object s, SessionSwitchEventArgs e) => _hook.Reinstall();
    private void OnPower(object s, PowerModeChangedEventArgs e) { if (e.Mode == PowerModes.Resume) _hook.Reinstall(); }

    bool IHoldHost.IsActive()
    {
        if (_paused) return false;
        nint window = Win32.GetForegroundWindow();
        if (_foreground.Window != window) _foreground = (window, ForegroundApp.ExeOf(window));
        foreach (string app in _config.Current.IgnoredApps) if (ForegroundApp.Matches(app, _foreground.Exe)) return false;
        return true;
    }

    string[]? IHoldHost.VariantsOf(char letter) => _config.Current.Variants.GetValueOrDefault(letter.ToString());

    void IHoldHost.StartTimer(int token)
    {
        _timerToken = token;
        _timer.Change(_config.Current.HoldMs, Timeout.Infinite);
    }

    void IHoldHost.Locate(int token)
    {
        var (window, exe) = _foreground;
        Task.Run(() =>
        {
            bool allowed = false, canvas = false;
            PxRect anchor = default;
            try
            {
                if (!ForegroundApp.IsExclusiveFullScreen())
                {
                    string title = ForegroundApp.TitleOf(window);
                    canvas = ForegroundApp.IsCanvas(exe, title);
                    // Em jogos, segurar uma letra é andar ou agir: só um cursor de texto do Windows abre o painel.
                    bool game = !canvas && ForegroundApp.IsGame(ForegroundApp.PathOf(window));
                    bool caretOnly = game || !canvas && ForegroundApp.IsBorderlessFullScreen(window) || _config.Current.CaretOnlyApps.Any(a =>
                        ForegroundApp.Matches(a, exe) || title.Contains(a, StringComparison.OrdinalIgnoreCase));
                    // Um app travado não pode segurar o pop-up.
                    var find = Task.Run(() => CaretLocator.Find(window, caretOnly, !game && !ForegroundApp.IsAdobe(exe)));
                    var (caret, notText) = find.Wait(caretOnly ? 800 : 400) ? find.Result : (null, false);
                    allowed = canvas && !caretOnly || !notText && (caret is not null || !caretOnly);
                    anchor = caret ?? MouseAnchor();
                }
            }
            catch (Exception e) when (e is AggregateException or System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { }
            lock (_lock)
            {
                _anchor = anchor;
                _canvas = canvas;
                _engine.Located(token, allowed);
            }
        });
    }

    private static PxRect MouseAnchor()
    {
        CaretLocator.GetCursorPos(out var p);
        return new PxRect { Left = p.X, Top = p.Y - 8, Right = p.X + 1, Bottom = p.Y + 24 };
    }

    void IHoldHost.Open(int token, string[] options)
    {
        var anchor = _anchor;
        _hook.WatchMouse(true);
        _ui.BeginInvoke(DispatcherPriority.Send, () =>
        {
            bool current;
            lock (_lock) current = _engine.IsOpen(token);
            if (current) _popup.Open(options, anchor, _config.Current.Style);
        });
    }

    void IHoldHost.Select(int index) => _ui.BeginInvoke(DispatcherPriority.Send, () => _popup.Select(index));

    void IHoldHost.Close()
    {
        _hook.WatchMouse(false);
        _ui.BeginInvoke(DispatcherPriority.Send, _popup.Dismiss);
    }

    // Fora do hook: SendInput dentro dele chamaria o próprio hook.
    void IHoldHost.Replace(string text)
    {
        bool canvas = _canvas;
        ThreadPool.UnsafeQueueUserWorkItem(_ => KeySender.ReplaceLast(text, canvas), null);
    }

    public void Dispose()
    {
        SystemEvents.SessionSwitch -= OnSession;
        SystemEvents.PowerModeChanged -= OnPower;
        _hook.Dispose();
        _timer.Dispose();
        _popup.Close();
    }
}
