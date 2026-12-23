using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PowerKey.Settings;

/// <summary>Conteúdo do config.json. Os nomes em português são os que aparecem no arquivo.</summary>
public sealed class AppConfig
{
    [JsonPropertyName("tempoParaSegurarMs")] public int HoldMs { get; set; } = 350;

    /// <summary>100 = tamanho do macOS.</summary>
    [JsonPropertyName("tamanhoPorcento")] public int SizePercent { get; set; } = 50;

    [JsonPropertyName("opacidadePorcento")] public int OpacityPercent { get; set; } = 25;

    [JsonIgnore] public Popup.PopupStyle Style => new(SizePercent / 100.0, OpacityPercent / 100.0);

    [JsonPropertyName("variacoes")] public Dictionary<string, string[]> Variants { get; set; } = new()
    {
        ["a"] = ["á", "ã", "à", "â", "ª", "ä", "å", "æ"],
        ["e"] = ["é", "ê", "è", "ë", "ē"],
        ["i"] = ["í", "î", "ì", "ï"],
        ["o"] = ["ó", "õ", "ô", "ò", "º", "ö", "ø", "œ"],
        ["u"] = ["ú", "ü", "ù", "û"],
        ["c"] = ["ç", "ć", "č"],
        ["n"] = ["ñ"],
    };

    /// <summary>Executáveis em que o app não faz nada.</summary>
    [JsonPropertyName("appsIgnorados")] public List<string> IgnoredApps { get; set; } = [];

    /// <summary>Executável ou trecho do título. Neles, o painel só abre com cursor de texto confirmado.</summary>
    [JsonPropertyName("soComCursorDeTexto")] public List<string> CaretOnlyApps { get; set; } = [];

    /// <summary>Padrão da versão 1.0.0, que impedia o painel de abrir nesses programas.</summary>
    private static readonly string[] OldCaretOnly =
        ["Adobe Premiere Pro.exe", "Photoshop.exe", "Illustrator.exe", "AfterFX.exe", "InDesign.exe", "Figma"];

    /// <summary>Corrige o que veio do arquivo: limites, letras fora de a-z e listas vazias.</summary>
    public AppConfig Normalized() => new()
    {
        HoldMs = Math.Clamp(HoldMs, 150, 1500),
        SizePercent = Math.Clamp(SizePercent, 40, 150),
        OpacityPercent = Math.Clamp(OpacityPercent, 0, 100),
        Variants = (Variants ?? [])
            .Where(v => v.Key.Trim().Length == 1 && char.ToLowerInvariant(v.Key.Trim()[0]) is >= 'a' and <= 'z')
            .GroupBy(v => v.Key.Trim().ToLowerInvariant())
            .ToDictionary(g => g.Key, g => Clean(g.SelectMany(v => v.Value ?? [])).ToArray())
            .Where(v => v.Value.Length > 0).ToDictionary(),
        IgnoredApps = Clean(IgnoredApps).ToList(),
        CaretOnlyApps = Clean(CaretOnlyApps).ToList() is var list && list.SequenceEqual(OldCaretOnly) ? [] : list,
    };

    private static IEnumerable<string> Clean(IEnumerable<string>? items) =>
        (items ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Distinct();
}

/// <summary>Lê e grava o config.json e avisa quando ele tem erro. Edições manuais valem na hora.</summary>
public sealed class ConfigStore : IDisposable
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true, AllowTrailingCommas = true, ReadCommentHandling = JsonCommentHandling.Skip,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly FileSystemWatcher _watcher;
    private readonly Timer _debounce;

    public string FilePath { get; }
    public AppConfig Current { get; private set; } = new();
    public event Action<string>? Failed;

    public ConfigStore(string? file = null)
    {
        FilePath = file ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PowerKey", "config.json");
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        _debounce = new Timer(_ => Load());
        _watcher = new FileSystemWatcher(Path.GetDirectoryName(FilePath)!, Path.GetFileName(FilePath));
        _watcher.Changed += (_, _) => _debounce.Change(300, Timeout.Infinite);
        _watcher.Created += (_, _) => _debounce.Change(300, Timeout.Infinite);
        _watcher.Renamed += (_, _) => _debounce.Change(300, Timeout.Infinite);
    }

    public void Start()
    {
        if (File.Exists(FilePath)) Load(); else Save(new AppConfig());
        _watcher.EnableRaisingEvents = true;
    }

    public void Save(AppConfig config)
    {
        Current = config.Normalized();
        File.WriteAllText(FilePath, JsonSerializer.Serialize(Current, Json));
    }

    /// <summary>Arquivo inválido não é sobrescrito: vale a última configuração boa.</summary>
    private void Load()
    {
        try { Current = (JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(FilePath), Json) ?? new()).Normalized(); }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { Failed?.Invoke(e.Message); }
    }

    public void Dispose() { _watcher.Dispose(); _debounce.Dispose(); }
}
