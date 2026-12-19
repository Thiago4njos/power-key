using System.Runtime.InteropServices;
using PowerKey.Native;

namespace PowerKey.Keyboard;

/// <summary>
/// Hooks globais numa thread só deles, para a digitação nunca esperar a interface.
/// O hook do mouse existe apenas enquanto o pop-up está aberto.
/// </summary>
internal sealed class KeyboardHook : IDisposable
{
    private const int WH_KEYBOARD_LL = 13, WH_MOUSE_LL = 14;
    private const uint WM_QUIT = 0x12, WM_MOUSE_ON = 0x8001, WM_MOUSE_OFF = 0x8002, WM_REHOOK = 0x8003;

    [StructLayout(LayoutKind.Sequential)] private struct KbdData { public int Vk, Scan, Flags; public uint Time; public nint Extra; }
    [StructLayout(LayoutKind.Sequential)] private struct Msg { public nint Hwnd; public uint Message; public nint W, L; public uint Time; public int X, Y; }
    private delegate void WinEventProc(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time);

    [DllImport("user32.dll", EntryPoint = "GetMessageW")] private static extern int GetMessage(out Msg m, nint h, uint min, uint max);
    [DllImport("user32.dll", EntryPoint = "PeekMessageW")] private static extern bool PeekMessage(out Msg m, nint h, uint min, uint max, uint remove);
    [DllImport("user32.dll", EntryPoint = "PostThreadMessageW")] private static extern bool PostThreadMessage(uint thread, uint msg, nint w, nint l);
    [DllImport("user32.dll", EntryPoint = "DispatchMessageW")] private static extern nint DispatchMessage(in Msg m);
    [DllImport("user32.dll")] private static extern nint SetWinEventHook(uint min, uint max, nint mod, WinEventProc proc, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(nint h);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] private static extern short GetKeyState(int vk);
    [DllImport("user32.dll")] private static extern nint GetKeyboardLayout(uint thread);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint h, nint pid);
    [DllImport("user32.dll")] private static extern int ToUnicodeEx(int vk, int scan, byte[] state, nint buf, int size, uint flags, nint layout);
    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW")] private static extern nint GetModuleHandle(nint name);

    private readonly Func<KeyInput, bool> _onKey;
    private readonly Action<int, int> _onMouseDown;
    private readonly Win32.HookProc _keyProc, _mouseProc;
    private readonly WinEventProc _winEvent;
    private readonly Thread _thread;
    private readonly ManualResetEventSlim _ready = new();
    private readonly Dictionary<nint, HashSet<int>> _deadKeys = [];
    private uint _threadId;
    private nint _keyHook, _mouseHook;

    public bool Installed => _keyHook != 0;

    public KeyboardHook(Func<KeyInput, bool> onKey, Action onForeground, Action<int, int> onMouseDown)
    {
        (_onKey, _onMouseDown) = (onKey, onMouseDown);
        (_keyProc, _mouseProc) = (OnKeyboard, OnMouse);
        _winEvent = (_, _, _, _, _, _, _) => onForeground();
        _thread = new Thread(Loop) { IsBackground = true, Priority = ThreadPriority.Highest, Name = "PowerKey hook" };
        _thread.Start();
        _ready.Wait();
    }

    public void WatchMouse(bool on) => PostThreadMessage(_threadId, on ? WM_MOUSE_ON : WM_MOUSE_OFF, 0, 0);

    /// <summary>O Windows pode descartar hooks ao suspender ou bloquear; refaz por garantia.</summary>
    public void Reinstall() => PostThreadMessage(_threadId, WM_REHOOK, 0, 0);

    public void Dispose()
    {
        PostThreadMessage(_threadId, WM_QUIT, 0, 0);
        _thread.Join(1000);
    }

    private void Loop()
    {
        _threadId = Win32.GetCurrentThreadId();
        nint module = GetModuleHandle(0);
        PeekMessage(out _, 0, 0, 0, 0); // cria a fila antes do primeiro PostThreadMessage
        _keyHook = Win32.SetWindowsHookEx(WH_KEYBOARD_LL, _keyProc, module, 0);
        nint events = SetWinEventHook(3, 3, 0, _winEvent, 0, 0, 0); // EVENT_SYSTEM_FOREGROUND
        _ready.Set();
        while (GetMessage(out var m, 0, 0, 0) > 0)
        {
            switch (m.Message)
            {
                case WM_MOUSE_ON when _mouseHook == 0:
                    _mouseHook = Win32.SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, module, 0);
                    break;
                case WM_MOUSE_OFF when _mouseHook != 0:
                    Win32.UnhookWindowsHookEx(_mouseHook);
                    _mouseHook = 0;
                    break;
                case WM_REHOOK:
                    Win32.UnhookWindowsHookEx(_keyHook);
                    _keyHook = Win32.SetWindowsHookEx(WH_KEYBOARD_LL, _keyProc, module, 0);
                    break;
                default:
                    DispatchMessage(m);
                    break;
            }
        }
        Win32.UnhookWindowsHookEx(_keyHook);
        if (_mouseHook != 0) Win32.UnhookWindowsHookEx(_mouseHook);
        UnhookWinEvent(events);
    }

    private nint OnKeyboard(int code, nint w, nint l)
    {
        if (code == 0)
        {
            try
            {
                var d = Marshal.PtrToStructure<KbdData>(l);
                if (d.Extra != KeySender.Marker && _onKey(Describe(d))) return 1;
            }
            catch { /* um erro aqui nunca pode travar o teclado: a tecla passa */ }
        }
        return Win32.CallNextHookEx(0, code, w, l);
    }

    private nint OnMouse(int code, nint w, nint l)
    {
        // Botões esquerdo, direito, do meio, extras e roda
        if (code == 0 && (int)w is 0x201 or 0x204 or 0x207 or 0x20B or 0x20A)
        {
            try { _onMouseDown(Marshal.ReadInt32(l), Marshal.ReadInt32(l, 4)); } catch { }
        }
        return Win32.CallNextHookEx(0, code, w, l);
    }

    private KeyInput Describe(KbdData d)
    {
        static bool Held(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;
        if ((d.Flags & 0x80) != 0) return new KeyInput(d.Vk, false, d.Time);
        bool shift = Held(0x10);
        return new KeyInput(d.Vk, true, d.Time, d.Scan, (d.Flags & 1) != 0, shift,
            (GetKeyState(0x14) & 1) != 0, Held(0x11) || Held(0x12) || Held(0x5B) || Held(0x5C), IsDead(d.Vk, shift));
    }

    /// <summary>Consulta uma tabela pronta por layout, sem tocar na composição em andamento.</summary>
    private bool IsDead(int vk, bool shift)
    {
        nint layout = GetKeyboardLayout(GetWindowThreadProcessId(Win32.GetForegroundWindow(), 0));
        if (!_deadKeys.TryGetValue(layout, out var set))
        {
            _deadKeys[layout] = set = [];
            nint buf = Marshal.AllocHGlobal(64);
            for (int s = 0; s < 2; s++)
            {
                var state = new byte[256];
                if (s == 1) state[0x10] = 0x80;
                // 0x4: não altera o estado do teclado
                for (int v = 0x30; v < 0xE3; v++)
                    if (ToUnicodeEx(v, 0, state, buf, 8, 0x4, layout) < 0) set.Add(v | s << 8);
            }
            Marshal.FreeHGlobal(buf);
        }
        return set.Contains(vk | (shift ? 1 << 8 : 0));
    }
}
