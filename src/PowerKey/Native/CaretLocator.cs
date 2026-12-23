using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Automation.Text;

namespace PowerKey.Native;

/// <summary>Acha o cursor de texto da janela em uso, do método mais barato ao mais caro.</summary>
internal static class CaretLocator
{
    [StructLayout(LayoutKind.Sequential)]
    private struct GuiThreadInfo { public int Size, Flags; public nint Active, Focus, Capture, MenuOwner, MoveSize, Caret; public PxRect Rect; }

    [StructLayout(LayoutKind.Sequential)] public struct Pt { public int X, Y; }

    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint h, nint pid);
    [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint thread, ref GuiThreadInfo i);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(nint h, ref Pt p);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out Pt p);
    [DllImport("oleacc.dll")]
    private static extern int AccessibleObjectFromWindow(nint h, uint id, in Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object? o);

    private static readonly Guid IAccessibleId = new("618736E0-3C3D-11CF-810C-00AA00389B71");

    /// <summary>A primeira consulta do UI Automation é lenta; melhor pagar isso ao abrir o app.</summary>
    public static void WarmUp() => Task.Run(Automation);

    /// <param name="strict">Confirma que o elemento em foco aceita texto, mesmo se houver um cursor informado.</param>
    /// <param name="useAutomation">Falso pula o UI Automation, que é lento em alguns programas.</param>
    /// <returns>Retângulo aproximado da letra recém-digitada (ou null) e se o foco certamente não é um campo de texto.</returns>
    public static (PxRect? Letter, bool NotText) Find(nint window, bool strict, bool useAutomation = true)
    {
        var info = new GuiThreadInfo { Size = Marshal.SizeOf<GuiThreadInfo>() };
        GetGUIThreadInfo(GetWindowThreadProcessId(window, 0), ref info);

        if (info.Caret != 0 && info.Rect.Height > 0)
        {
            Pt a = new() { X = info.Rect.Left, Y = info.Rect.Top }, b = new() { X = info.Rect.Right, Y = info.Rect.Bottom };
            if (ClientToScreen(info.Caret, ref a) && ClientToScreen(info.Caret, ref b)
                && Valid(window, new PxRect { Left = a.X, Top = a.Y, Right = b.X, Bottom = b.Y }) is { } r) return (Letter(r), false);
        }
        // O Chromium continua informando o cursor antigo (com largura 0) depois que o campo perde o foco.
        PxRect? caret = Accessible(info.Focus != 0 ? info.Focus : window) is { } acc ? Valid(window, acc) : null;
        if (caret is { Width: > 0 } live && !strict) return (Letter(live), false);

        if (!useAutomation) return (null, false);
        var (editable, rect) = Automation();
        if (editable is null && caret is not null)
        {
            Thread.Sleep(120); // o navegador só monta a árvore de acessibilidade depois da primeira consulta
            (editable, rect) = Automation();
        }
        if (editable == false) return (null, true);
        if (caret is { } c && (editable == true || !strict)) return (Letter(c), false);
        return (rect is { } u ? Valid(window, u) : null, false);
    }

    // Chromium e Electron publicam o cursor por aqui.
    private static PxRect? Accessible(nint focus)
    {
        try
        {
            if (AccessibleObjectFromWindow(focus, 0xFFFFFFF8, IAccessibleId, out object? o) != 0 || o is not Accessibility.IAccessible acc) return null;
            acc.accLocation(out int x, out int y, out int w, out int h, 0);
            Marshal.ReleaseComObject(o);
            return h > 0 ? new PxRect { Left = x, Top = y, Right = x + w, Bottom = y + h } : null;
        }
        catch (Exception e) when (e is COMException or InvalidCastException or NotImplementedException or ArgumentException) { return null; }
    }

    /// <returns>Se o elemento em foco aceita texto (null = não sei) e onde está a letra.</returns>
    private static (bool? Editable, PxRect? Letter) Automation()
    {
        try
        {
            var focus = AutomationElement.FocusedElement;
            bool? editable = null;
            var type = focus.Current.ControlType;
            if (focus.TryGetCurrentPattern(ValuePattern.Pattern, out object v)) editable = !((ValuePattern)v).Current.IsReadOnly;
            else if (type == ControlType.Edit) editable = true;
            if (editable == false && type != ControlType.Document && type != ControlType.Edit) editable = null;

            if (editable == false || !focus.TryGetCurrentPattern(TextPattern.Pattern, out object p)
                || ((TextPattern)p).GetSelection() is not [var range, ..]) return (editable, null);
            range.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Character, -1); // inclui a letra digitada
            if (range.GetBoundingRectangles() is not [.., var r] || r.Height <= 0) return (editable, null);
            return (editable, new PxRect { Left = (int)r.Left, Top = (int)r.Top, Right = (int)r.Right, Bottom = (int)r.Bottom });
        }
        catch (Exception e) when (e is ElementNotAvailableException or COMException or InvalidOperationException or ArgumentException or TimeoutException) { return (null, null); }
    }

    // Alguns apps mantêm um cursor fantasma fora da janela.
    private static PxRect? Valid(nint window, PxRect r) =>
        Win32.GetWindowRect(window, out var w) && r.Left >= w.Left - 2 && r.Left <= w.Right && r.Top >= w.Top - 2 && r.Bottom <= w.Bottom + 2 && r.Height < 400 ? r : null;

    // O cursor fica depois da letra; recua uma largura típica para alinhar com ela.
    private static PxRect Letter(PxRect caret) => caret with { Left = caret.Left - (int)(caret.Height * .42) };
}
