using System.Runtime.InteropServices;

namespace PowerKey.Keyboard;

/// <summary>Troca a letra digitada: Backspace e o caractere escolhido, num único envio.</summary>
internal static class KeySender
{
    /// <summary>Assinatura das nossas teclas, para o hook ignorá-las.</summary>
    public const nint Marker = 0x504B4559; // "PKEY"

    [StructLayout(LayoutKind.Sequential)] private struct KeybdInput { public ushort Vk, Scan; public uint Flags, Time; public nint Extra; }
    [StructLayout(LayoutKind.Explicit, Size = 40)] private struct Input { [FieldOffset(0)] public uint Type; [FieldOffset(8)] public KeybdInput Key; }

    [DllImport("user32.dll")] private static extern uint SendInput(uint n, Input[] inputs, int size);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vk);

    public static void ReplaceLast(string text)
    {
        var list = new List<Input>();
        void Add(ushort vk, ushort scan, uint flags) =>
            list.Add(new Input { Type = 1, Key = new KeybdInput { Vk = vk, Scan = scan, Flags = flags, Extra = Marker } });

        // Com Shift preso, Backspace tem outro sentido em alguns apps: solta e devolve depois.
        ushort[] shifts = [.. new ushort[] { 0xA0, 0xA1 }.Where(v => (GetAsyncKeyState(v) & 0x8000) != 0)];
        foreach (ushort s in shifts) Add(s, (ushort)(s == 0xA0 ? 0x2A : 0x36), 2);
        Add(0x08, 0x0E, 0);
        Add(0x08, 0x0E, 2);
        foreach (char c in text) { Add(0, c, 4); Add(0, c, 4 | 2); }
        foreach (ushort s in shifts) Add(s, (ushort)(s == 0xA0 ? 0x2A : 0x36), 0);
        SendInput((uint)list.Count, [.. list], 40);
    }
}
