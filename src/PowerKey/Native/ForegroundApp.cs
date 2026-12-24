using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace PowerKey.Native;

/// <summary>Perguntas sobre a janela em uso.</summary>
internal static class ForegroundApp
{
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("kernel32.dll")] private static extern nint OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(nint h);
    [DllImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageName(nint p, uint flags, StringBuilder name, ref int size);
    [DllImport("user32.dll", EntryPoint = "GetWindowTextW", CharSet = CharSet.Unicode)] private static extern int GetWindowText(nint h, StringBuilder s, int max);
    [DllImport("shell32.dll")] private static extern int SHQueryUserNotificationState(out int state);

    public static string ExeOf(nint window) => Path.GetFileName(PathOf(window));

    public static string PathOf(nint window)
    {
        GetWindowThreadProcessId(window, out uint pid);
        nint p = OpenProcess(0x1000, false, pid); // PROCESS_QUERY_LIMITED_INFORMATION
        if (p == 0) return "";
        var sb = new StringBuilder(1024);
        int size = sb.Capacity;
        bool ok = QueryFullProcessImageName(p, 0, sb, ref size);
        CloseHandle(p);
        return ok ? sb.ToString() : "";
    }

    public static string TitleOf(nint window)
    {
        var sb = new StringBuilder(512);
        GetWindowText(window, sb, sb.Capacity);
        return sb.ToString();
    }

    public static bool Matches(string entry, string exe) =>
        entry.Equals(exe, StringComparison.OrdinalIgnoreCase) || (entry + ".exe").Equals(exe, StringComparison.OrdinalIgnoreCase);

    private static readonly string[] AdobeApps = ["Photoshop.exe", "Illustrator.exe", "InDesign.exe", "AfterFX.exe"];

    /// <summary>Não informam o texto por UI Automation, e a consulta pode levar mais de um segundo.</summary>
    public static bool IsAdobe(string exe) =>
        AdobeApps.Any(a => a.Equals(exe, StringComparison.OrdinalIgnoreCase))
        || exe.StartsWith("Adobe Premiere", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Programas que desenham o próprio texto e nem sempre informam o cursor. Fora do texto, Backspace apagaria
    /// a camada ou o clipe selecionado. No navegador, o Figma termina o
    /// título da aba com "– Figma" ou "– FigJam"; só conter a palavra não basta (ex.: uma busca).
    /// </summary>
    public static bool IsCanvas(string exe, string title) =>
        IsAdobe(exe) || exe.Equals("Figma.exe", StringComparison.OrdinalIgnoreCase)
        || title.Contains("– Fig", StringComparison.Ordinal);

    private static readonly string[] GameFolders =
        [@"\steamapps\common\", @"\Epic Games\", @"\Riot Games\", @"\XboxGames\", @"\GOG Galaxy\Games\", @"\Ubisoft Game Launcher\games\", @"\EA Games\", @"\Roblox\Versions\"];

    /// <summary>Jogo, mesmo em janela: está na lista do próprio Windows ou na pasta de uma loja de jogos.</summary>
    public static bool IsGame(string path) => IsGame(path, WindowsGames());

    public static bool IsGame(string path, IEnumerable<string> known) => path != ""
        && (GameFolders.Any(f => path.Contains(f, StringComparison.OrdinalIgnoreCase)) || known.Contains(path, StringComparer.OrdinalIgnoreCase));

    // Lista que a Barra de Jogos do Windows mantém. Lida na hora, porque muda quando um jogo novo é aberto.
    private static IEnumerable<string> WindowsGames()
    {
        using var games = Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore\Children");
        foreach (string name in games?.GetSubKeyNames() ?? [])
        {
            using var game = games!.OpenSubKey(name);
            if (game?.GetValue("MatchedExeFullPath") is string path) yield return path;
        }
    }

    /// <summary>Jogo em tela cheia exclusiva.</summary>
    public static bool IsExclusiveFullScreen() => SHQueryUserNotificationState(out int s) == 0 && s == 3;

    /// <summary>Janela sem moldura cobrindo o monitor: jogo, vídeo ou navegador em F11.</summary>
    public static bool IsBorderlessFullScreen(nint window)
    {
        if (!Win32.GetWindowRect(window, out var r)) return false;
        var m = Win32.MonitorBounds(r);
        bool covers = r.Left <= m.Left && r.Top <= m.Top && r.Right >= m.Right && r.Bottom >= m.Bottom;
        return covers && ((long)Win32.GetWindowLongPtr(window, -16) & 0xC00000) != 0xC00000; // WS_CAPTION
    }
}
