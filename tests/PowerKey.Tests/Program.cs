using PowerKey.Keyboard;
using PowerKey.Native;

Console.OutputEncoding = System.Text.Encoding.UTF8;
int failed = 0;
void Test(string name, Action<Rig> body)
{
    try { body(new Rig()); Console.WriteLine($"ok      {name}"); }
    catch (Exception e) { failed++; Console.WriteLine($"FALHOU  {name}: {e.Message}"); }
}

Test("toque rápido só digita", r => { r.Tap('A'); r.Elapse(); r.Expect("a", open: false); });
Test("segurar bloqueia repetição e abre", r => { r.Hold('A'); r.Expect("a", open: true); r.Options("á ã à"); });
Test("número escolhe", r => { r.Hold('A'); r.Up('A'); r.Tap('2'); r.Expect("<ã", open: false, raw: "a<ã"); });
Test("número segurado não vaza", r => { r.Hold('A'); r.Down('2'); r.Down('2'); r.Down('2'); r.Up('2'); r.Expect("", raw: "a<ã"); });
Test("numpad escolhe", r => { r.Hold('A'); r.Tap(0x61); r.Expect("", raw: "a<á"); });
Test("numpad com Shift escolhe", r => { r.Hold('A', shift: true); r.Down(0x23, scan: 0x4F, shift: true); r.Expect("", raw: "A<Á"); });
Test("End de verdade fecha e passa", r => { r.Hold('A'); r.Down(0x23, scan: 0x4F, extended: true); r.Expect("", open: false, raw: "a[23]"); });
Test("número sem opção fecha e digita", r => { r.Hold('N'); r.Tap('5'); r.Expect("", open: false, raw: "n5"); });
Test("setas e Enter", r => { r.Hold('A'); r.Tap(0x27); r.Tap(0x27); r.Tap(0x0D); r.Expect("", raw: "a<ã"); });
Test("seta esquerda começa do fim", r => { r.Hold('A'); r.Tap(0x25); r.Tap(0x0D); r.Expect("", raw: "a<à"); });
Test("Enter sem seleção passa", r => { r.Hold('A'); r.Tap(0x0D); r.Expect("", open: false, raw: "a[D]"); });
Test("Esc fecha sem mudar e sem voltar a repetir", r => { r.Hold('A'); r.Tap(0x1B); r.Down('A'); r.Expect("", open: false, raw: "a"); });
Test("outra letra fecha e digita", r => { r.Hold('A'); r.Up('A'); r.Tap('B'); r.Expect("", open: false, raw: "ab"); });
Test("outra letra com variações também pode abrir", r => { r.Hold('A'); r.Up('A'); r.Hold('N'); r.Expect("", open: true, raw: "an"); r.Options("ñ"); });
Test("digitação rápida encavalada", r => { r.Down('A'); r.Down('N'); r.Up('A'); r.Elapse(); r.Expect("", open: true, raw: "an"); r.Options("ñ"); });
Test("Shift dá maiúsculas", r => { r.Hold('A', shift: true); r.Options("Á Ã À"); });
Test("Caps dá maiúsculas", r => { r.Hold('A', caps: true); r.Options("Á Ã À"); });
Test("Caps com Shift dá minúsculas", r => { r.Hold('A', shift: true, caps: true); r.Options("á ã à"); });
Test("ordinal não muda com Shift", r => { r.Hold('O', shift: true); r.Options("Ó º"); });
Test("Ctrl+A repete normal", r => { r.Down(0xA2); r.Down('A', command: true); r.Down('A', command: true); r.Elapse(); r.Expect("", open: false, raw: "[A2]aa"); });
Test("Ctrl fecha o pop-up", r => { r.Hold('A'); r.Down(0xA2); r.Expect("", open: false, raw: "a[A2]"); });
Test("Shift não fecha", r => { r.Hold('A'); r.Down(0xA0); r.Expect("", open: true, raw: "a[A0]"); });
Test("tecla morta: letra seguinte não abre", r => { r.Down(0xDE, dead: true); r.Up(0xDE); r.Down('A'); r.Down('A'); r.Elapse(); r.Expect("", open: false, raw: "[DE]aa"); });
Test("tecla morta + Shift + letra", r => { r.Down(0xDE, dead: true); r.Down(0xA0); r.Down('A', shift: true); r.Elapse(); r.Expect("", open: false, raw: "[DE][A0]A"); });
Test("depois da composição volta ao normal", r => { r.Down(0xDE, dead: true); r.Tap('A'); r.Hold('A'); r.Expect("", open: true, raw: "[DE]aa"); });
Test("app ignorado repete normal", r => { r.Active = false; r.Down('A'); r.Down('A'); r.Elapse(); r.Expect("", open: false, raw: "aa"); });
Test("sem cursor de texto volta a repetir", r => { r.Allowed = false; r.Hold('A'); r.Down('A'); r.Expect("", open: false, raw: "aa"); });
Test("letra sem variações repete", r => { r.Down('B'); r.Down('B'); r.Expect("", open: false, raw: "bb"); });
Test("soltar perdido não trava a tecla", r => { r.Hold('A'); r.Engine.Reset(); r.Clock += 5000; r.Down('A'); r.Expect("", raw: "aa"); });
Test("programas de design trocam por seleção", _ =>
{
    (string Exe, string Title, bool Canvas)[] cases =
    [
        ("Figma.exe", "Figma", true), ("chrome.exe", "Pôster – Figma - Google Chrome", true), ("chrome.exe", "Quadro – FigJam - Google Chrome", true),
        ("photoshop.exe", "", true), ("Adobe Premiere Pro.exe", "", true), ("Adobe Premiere Pro (Beta).exe", "", true),
        ("chrome.exe", "figma - Pesquisa Google - Google Chrome", false), ("WINWORD.EXE", "Dicas de Figma.docx - Word", false), ("notepad.exe", "", false),
    ];
    foreach (var (exe, title, canvas) in cases)
        if (ForegroundApp.IsCanvas(exe, title) != canvas) throw new($"{exe} \"{title}\"");
});
Test("jogos em janela são reconhecidos", _ =>
{
    string[] known = [@"C:\Jogos\MeuJogo\jogo.exe"];
    (string Path, bool Game)[] cases =
    [
        (@"D:\SteamLibrary\steamapps\common\Counter-Strike Global Offensive\game\bin\win64\cs2.exe", true),
        (@"C:\Program Files\Roblox\Versions\version-1\RobloxPlayerBeta.exe", true), (@"C:\Riot Games\VALORANT\live\VALORANT.exe", true),
        (@"c:\jogos\meujogo\JOGO.exe", true), (@"C:\Jogos\MeuJogo\editor.exe", false),
        (@"C:\Program Files\Google\Chrome\Application\chrome.exe", false), (@"C:\Windows\System32\notepad.exe", false), ("", false),
    ];
    foreach (var (path, game) in cases) if (ForegroundApp.IsGame(path, known) != game) throw new(path);
});
Test("trocar de janela cancela a espera", r => { r.Down('A'); r.Engine.Reset(); r.Elapse(); r.Expect("", open: false, raw: "a"); });
Test("clique do mouse escolhe", r => { r.Hold('A'); r.Engine.Pick(2); r.Expect("", open: false, raw: "a<à"); });

Console.WriteLine(failed == 0 ? "\nTodos passaram." : $"\n{failed} falharam.");
return failed == 0 ? 0 : 1;

sealed class Rig : IHoldHost
{
    private static readonly Dictionary<char, string[]> Map = new() { ['a'] = ["á", "ã", "à"], ['n'] = ["ñ"], ['o'] = ["ó", "º"] };
    public readonly HoldEngine Engine;
    public bool Active = true, Allowed = true;
    public uint Clock = 1000;
    private string _out = "";
    private string[]? _open;
    private int _timer;

    public Rig() => Engine = new HoldEngine(this);

    public void Down(int vk, int scan = 0, bool extended = false, bool shift = false, bool caps = false, bool command = false, bool dead = false)
    {
        Clock += 30;
        if (Engine.OnKey(new(vk, true, Clock, scan, extended, shift, caps, command, dead))) return;
        _out += vk is >= 'A' and <= 'Z' ? ((char)(shift != caps ? vk : vk + 32)).ToString() : vk is >= '0' and <= '9' ? ((char)vk).ToString() : $"[{vk:X}]";
    }
    public void Up(int vk) { Clock += 10; Engine.OnKey(new(vk, false, Clock)); }
    public void Tap(int vk) { Down(vk); Up(vk); }
    public void Hold(int vk, bool shift = false, bool caps = false)
    {
        for (int i = 0; i < 8; i++) Down(vk, shift: shift, caps: caps);
        Elapse();
    }
    public void Elapse() => Engine.HoldElapsed(_timer);

    public void Expect(string text, bool? open = null, string? raw = null)
    {
        if ((raw ?? text) != _out) throw new($"saiu \"{_out}\", esperado \"{raw ?? text}\"");
        if (open is { } o && o != (_open is not null)) throw new($"pop-up aberto={_open is not null}");
    }
    public void Options(string expected)
    {
        if (_open is null || string.Join(' ', _open) != expected) throw new($"opções: {string.Join(' ', _open ?? [])}");
    }

    bool IHoldHost.IsActive() => Active;
    string[]? IHoldHost.VariantsOf(char c) => Map.GetValueOrDefault(c);
    void IHoldHost.StartTimer(int token) => _timer = token;
    void IHoldHost.Locate(int token) => Engine.Located(token, Allowed);
    void IHoldHost.Open(int token, string[] options) => _open = options;
    void IHoldHost.Select(int index) { }
    void IHoldHost.Close() => _open = null;
    void IHoldHost.Replace(string text) => _out += "<" + text;
}
