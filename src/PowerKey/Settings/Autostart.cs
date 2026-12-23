using Microsoft.Win32;

namespace PowerKey.Settings;

/// <summary>Início com o Windows, só para o usuário atual (não pede administrador).</summary>
public static class Autostart
{
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run", Name = "PowerKey";
    private static string Command => $"\"{Environment.ProcessPath}\"";

    public static bool Enabled
    {
        get { if (StorePackage.Active) return StorePackage.AutostartEnabled; using var k = Registry.CurrentUser.OpenSubKey(Key); return k?.GetValue(Name) as string == Command; }
        set
        {
            if (StorePackage.Active) { StorePackage.SetAutostart(value); return; }
            using var k = Registry.CurrentUser.CreateSubKey(Key);
            if (value) k.SetValue(Name, Command); else k.DeleteValue(Name, false);
        }
    }
}
