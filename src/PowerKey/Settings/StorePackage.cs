using System.IO;
#if LOJA
using Windows.ApplicationModel;
using Windows.Storage;
#endif

namespace PowerKey.Settings;

/// <summary>O que muda quando o app vem da Microsoft Store. Fora dela, nada aqui faz efeito.</summary>
public static class StorePackage
{
#if LOJA
    private const int NoPackage = 15700; // APPMODEL_ERROR_NO_PACKAGE

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref int length, char[]? name);

    public static bool Active { get; } = IsPackaged();

    private static bool IsPackaged() { int n = 0; return GetCurrentPackageFullName(ref n, null) != NoPackage; }

    /// <summary>
    /// Pasta própria do pacote. Em %APPDATA% o Windows gravaria uma cópia escondida, que o Bloco de Notas não acha.
    /// Quem já usava a versão do GitHub mantém as preferências.
    /// </summary>
    public static string? ConfigFile()
    {
        if (!Active) return null;
        string file = Path.Combine(ApplicationData.Current.LocalFolder.Path, "config.json");
        string old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PowerKey", "config.json");
        try { if (!File.Exists(file) && File.Exists(old)) File.Copy(old, file); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return file;
    }

    private static StartupTask Task => StartupTask.GetAsync("PowerKey").AsTask().GetAwaiter().GetResult();

    public static bool AutostartEnabled => Task.State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;

    /// <summary>Se a pessoa desligou no Windows, só ela pode religar: abre a tela certa das Configurações.</summary>
    public static void SetAutostart(bool on)
    {
        var task = Task;
        if (!on) { task.Disable(); return; }
        var state = task.RequestEnableAsync().AsTask().GetAwaiter().GetResult();
        if (state == StartupTaskState.DisabledByUser)
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:startupapps") { UseShellExecute = true });
    }
#else
    public static bool Active => false;
    public static string? ConfigFile() => null;
    public static bool AutostartEnabled => false;
    public static void SetAutostart(bool on) { }
#endif
}
