namespace PowerKey.Keyboard;

/// <param name="Command">Ctrl, Alt ou Win pressionados.</param>
/// <param name="Dead">A tecla é morta no layout atual (por exemplo ' no internacional).</param>
/// <param name="Time">Relógio do evento em ms.</param>
public readonly record struct KeyInput(
    int Vk, bool Down, uint Time, int Scan = 0, bool Extended = false,
    bool Shift = false, bool Caps = false, bool Command = false, bool Dead = false);

/// <summary>O que a lógica pede ao resto do app. Nenhuma chamada pode bloquear: roda dentro do hook.</summary>
public interface IHoldHost
{
    /// <summary>Falso se o app está pausado ou a janela atual é ignorada.</summary>
    bool IsActive();
    string[]? VariantsOf(char letter);
    void StartTimer(int token);
    /// <summary>Descobre onde abrir e responde com <see cref="HoldEngine.Located"/>.</summary>
    void Locate(int token);
    void Open(int token, string[] options);
    void Select(int index);
    void Close();
    void Replace(string text);
}

/// <summary>Regras de segurar uma letra. Sem dependência do Windows, para poder ser testada.</summary>
public sealed class HoldEngine(IHoldHost host)
{
    private enum State { Idle, Holding, Locating, Open }

    // Entre duas repetições passa no máximo 1 s; acima disso, perdemos o "soltar" (ex.: tela do UAC).
    private const uint StaleMs = 1200;

    private readonly Dictionary<int, uint> _swallowed = [];
    private State _state;
    private int _token, _held, _selected = -1;
    private uint _heldTime;
    private bool _block, _deadPending;
    private string[] _options = [];

    public bool IsOpen(int token) => _state == State.Open && token == _token;

    /// <returns>Verdadeiro se a tecla deve ser engolida.</returns>
    public bool OnKey(KeyInput k)
    {
        if (!k.Down)
        {
            if (k.Vk == _held)
            {
                _held = 0;
                if (_state == State.Holding) Reset();
            }
            return _swallowed.Remove(k.Vk);
        }

        if (k.Vk is 0x10 or 0xA0 or 0xA1 or 0x14) return false; // Shift e Caps Lock não interferem

        if (k.Vk == _held && k.Time - _heldTime <= StaleMs)
        {
            _heldTime = k.Time;
            return _block && !k.Command;
        }

        bool heldSwallowed = _swallowed.TryGetValue(k.Vk, out uint last) && k.Time - last <= StaleMs;
        if (_state == State.Open && !k.Command && HandlePopupKey(k, heldSwallowed)) return Swallow(k);
        if (heldSwallowed) return Swallow(k); // ex.: o "2" da escolha continua pressionado
        _swallowed.Remove(k.Vk);

        Reset();
        _held = k.Vk; // toda tecla é acompanhada, para a repetição nunca parecer um novo toque
        _heldTime = k.Time;
        _block = false;
        bool afterDead = _deadPending;
        _deadPending = k.Dead && !afterDead && !k.Command;

        bool command = k.Command || k.Vk is 0x11 or 0x12 or 0x5B or 0x5C or (>= 0xA2 and <= 0xA5);
        if (command || afterDead || k.Vk is < 'A' or > 'Z') return false;
        if (host.VariantsOf((char)(k.Vk + 32)) is not { Length: > 0 } options || !host.IsActive()) return false;

        _options = k.Shift != k.Caps ? [.. options.Select(Upper)] : options;
        _block = true;
        _state = State.Holding;
        host.StartTimer(++_token);
        return false;
    }

    public void HoldElapsed(int token)
    {
        if (_state != State.Holding || token != _token) return;
        _state = State.Locating;
        host.Locate(token);
    }

    /// <param name="allowed">Falso devolve a repetição normal à tecla, sem pop-up.</param>
    public void Located(int token, bool allowed)
    {
        if (_state != State.Locating || token != _token) return;
        if (!allowed)
        {
            _state = State.Idle;
            _block = false;
            return;
        }
        _state = State.Open;
        _selected = -1;
        host.Open(token, _options);
    }

    public void Pick(int index)
    {
        if (_state != State.Open || index < 0 || index >= _options.Length) return;
        string text = _options[index];
        Reset();
        host.Replace(text);
    }

    public void Hover(int index)
    {
        if (_state != State.Open) return;
        _selected = index;
        host.Select(index);
    }

    /// <summary>Fecha ou cancela. A letra ainda pressionada continua sem repetir.</summary>
    public void Reset()
    {
        if (_state == State.Open) host.Close();
        _state = State.Idle;
        _token++;
    }

    private bool HandlePopupKey(KeyInput k, bool repeated)
    {
        int digit = Digit(k);
        if (digit >= 1 && digit <= _options.Length)
        {
            if (!repeated) Pick(digit - 1);
            return true;
        }
        switch (k.Vk)
        {
            case 0x27: Hover((_selected + 1) % _options.Length); return true;
            case 0x25: Hover(_selected <= 0 ? _options.Length - 1 : _selected - 1); return true;
            case 0x0D when _selected >= 0: Pick(_selected); return true;
            case 0x1B: Reset(); return true;
            default: return false;
        }
    }

    private bool Swallow(KeyInput k) { _swallowed[k.Vk] = k.Time; return true; }

    private static int Digit(KeyInput k)
    {
        if (k.Vk is >= 0x31 and <= 0x39) return k.Vk - 0x30;
        if (k.Vk is >= 0x61 and <= 0x69) return k.Vk - 0x60;
        // Com Shift ou sem Num Lock, o numpad chega como End, seta etc., mas sem a marca "estendida".
        if (k.Extended || k.Vk is not (0x0C or (>= 0x21 and <= 0x28))) return -1;
        return k.Scan switch { 0x4F => 1, 0x50 => 2, 0x51 => 3, 0x4B => 4, 0x4C => 5, 0x4D => 6, 0x47 => 7, 0x48 => 8, 0x49 => 9, _ => -1 };
    }

    private static string Upper(string s) => s is "ª" or "º" ? s : s.ToUpperInvariant();
}
