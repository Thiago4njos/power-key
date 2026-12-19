using System.Windows.Media;

namespace PowerKey.Popup;

/// <summary>Cores do vidro transparente aprovado no protótipo.</summary>
public sealed record GlassTheme(
    Color TintTop, Color TintBottom, Color Ink, Color Number,
    Color RimTop, Color RimLine, Color RimBottom, Color Edge, double InkShadow, double Shadow)
{
    private static Color C(double a, byte r, byte g, byte b) => Color.FromArgb((byte)Math.Round(a * 255), r, g, b);

    public static readonly GlassTheme Dark = new(
        C(.22, 30, 30, 34), C(.32, 14, 14, 18), Colors.White, C(.9, 255, 255, 255),
        C(.5, 255, 255, 255), C(.14, 255, 255, 255), C(.24, 255, 255, 255), C(.45, 0, 0, 0), .85, .34);

    public static readonly GlassTheme Light = new(
        C(.22, 255, 255, 255), C(.14, 240, 240, 244), C(1, 22, 22, 24), C(.9, 22, 22, 24),
        C(.95, 255, 255, 255), C(.4, 255, 255, 255), C(.6, 255, 255, 255), C(.16, 0, 0, 0), 0, .24);

    /// <summary>
    /// Letras claras sobre fundo escuro e escuras sobre fundo claro. Se parte do fundo contraria a maioria
    /// (ex.: metade janela clara, metade escura), reforça a tinta só o bastante para as letras não sumirem.
    /// </summary>
    public static GlassTheme For(byte[] bgra, double opacity)
    {
        var histogram = new int[256];
        for (int i = 0; i < bgra.Length; i += 4) histogram[(int)(.072 * bgra[i] + .715 * bgra[i + 1] + .213 * bgra[i + 2])]++;
        int total = bgra.Length / 4;

        int Percentile(double p)
        {
            int seen = 0, v = 0;
            while (v < 255 && (seen += histogram[v]) < total * p) v++;
            return v;
        }

        double mean = 0;
        for (int v = 0; v < 256; v++) mean += (double)v * histogram[v] / total;
        return mean > 150 ? Light.WithOpacity(opacity).Reinforced(Percentile(.1), 150) : Dark.WithOpacity(opacity).Reinforced(Percentile(.9), 140);
    }

    private GlassTheme WithOpacity(double o)
    {
        // O vidro claro precisa de menos tinta que o escuro para o mesmo efeito; os dois chegam a opaco em 100%.
        double a = TintBottom.G > 128 ? o * (.66 + .34 * o) : o, spread = (TintBottom.G > 128 ? .05 : -.06) * (1 - o) * Math.Min(1, o * 4);
        static Color Set(Color c, double v) => Color.FromArgb((byte)(Math.Clamp(v, 0, 1) * 255), c.R, c.G, c.B);
        return this with { TintTop = Set(TintTop, a + spread), TintBottom = Set(TintBottom, a - spread) };
    }

    private GlassTheme Reinforced(double worst, double target)
    {
        double tint = TintBottom.G;
        bool enough = tint < target ? worst <= target : worst >= target;
        if (enough) return this;
        byte alpha = (byte)(Math.Clamp((worst - target) / (worst - tint), 0, .6) * 255);
        Color Raise(Color c) => Color.FromArgb(Math.Max(c.A, alpha), c.R, c.G, c.B);
        return this with { TintTop = Raise(TintTop), TintBottom = Raise(TintBottom) };
    }
}
