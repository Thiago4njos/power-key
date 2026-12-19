using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PowerKey.Popup;

/// <summary>
/// Transforma o fundo capturado em vidro: leve desfoque, lente convexa na borda, saturação e tinta.
/// Roda na CPU uma única vez por abertura; a área é pequena.
/// </summary>
public static class GlassRenderer
{
    private const double Band = 18, Power = 26, BlurSigma = 1.8, Saturation = 1.5;

    public static BitmapSource Render(byte[] bgra, int w, int h, double radius, double scale, double k, GlassTheme theme)
    {
        float[] src = Blur(bgra, w, h, BlurSigma * scale * Math.Max(.6, k));
        var dst = new byte[w * h * 4];
        double r = radius * scale, band = Band * scale * k, power = Power * scale * k;

        double Sdf(double x, double y)
        {
            double qx = Math.Abs(x - w / 2.0) - (w / 2.0 - r), qy = Math.Abs(y - h / 2.0) - (h / 2.0 - r);
            double ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
            return Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0) - r;
        }

        for (int j = 0; j < h; j++)
        {
            double v = (j + .5) / h;
            double ta = Lerp(theme.TintTop.A, theme.TintBottom.A, v) / 255;
            double tb = Lerp(theme.TintTop.B, theme.TintBottom.B, v);
            double tg = Lerp(theme.TintTop.G, theme.TintBottom.G, v);
            double tr = Lerp(theme.TintTop.R, theme.TintBottom.R, v);
            for (int i = 0; i < w; i++)
            {
                double x = i + .5, y = j + .5, sx = i, sy = j;
                double t = 1 - Math.Max(0, -Sdf(x, y)) / band;
                if (t > 0)
                {
                    // Perto da borda, o pixel mostra um ponto mais para dentro, como vidro convexo.
                    double m = (1 - Math.Sqrt(Math.Max(0, 1 - t * t))) * power;
                    double gx = Sdf(x + .5, y) - Sdf(x - .5, y), gy = Sdf(x, y + .5) - Sdf(x, y - .5);
                    double len = Math.Max(Math.Sqrt(gx * gx + gy * gy), 1e-6);
                    sx -= gx / len * m;
                    sy -= gy / len * m;
                }
                var (b, g, red) = Sample(src, w, h, sx, sy);
                double lum = .213 * red + .715 * g + .072 * b;
                int o = (j * w + i) * 4;
                dst[o] = Mix(lum + (b - lum) * Saturation, tb, ta);
                dst[o + 1] = Mix(lum + (g - lum) * Saturation, tg, ta);
                dst[o + 2] = Mix(lum + (red - lum) * Saturation, tr, ta);
                dst[o + 3] = 255;
            }
        }
        var bmp = BitmapSource.Create(w, h, 96 * scale, 96 * scale, PixelFormats.Bgra32, null, dst, w * 4);
        bmp.Freeze();
        return bmp;
    }

    /// <summary>Compila o caminho de desenho antes do primeiro uso.</summary>
    public static void WarmUp() => Task.Run(() => Render(new byte[60 * 60 * 4], 60, 60, 22, 1, 1, GlassTheme.Dark));

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    private static byte Mix(double c, double tint, double a) =>
        (byte)Math.Round(Math.Clamp(c, 0, 255) * (1 - a) + tint * a);

    private static (double B, double G, double R) Sample(float[] s, int w, int h, double x, double y)
    {
        x = Math.Clamp(x, 0, w - 1); y = Math.Clamp(y, 0, h - 1);
        int x0 = (int)x, y0 = (int)y, x1 = Math.Min(x0 + 1, w - 1), y1 = Math.Min(y0 + 1, h - 1);
        double fx = x - x0, fy = y - y0;
        double At(int c) =>
            Lerp(Lerp(s[(y0 * w + x0) * 3 + c], s[(y0 * w + x1) * 3 + c], fx),
                 Lerp(s[(y1 * w + x0) * 3 + c], s[(y1 * w + x1) * 3 + c], fx), fy);
        return (At(0), At(1), At(2));
    }

    private static float[] Blur(byte[] p, int w, int h, double sigma)
    {
        int rad = (int)Math.Ceiling(sigma * 3);
        var kernel = new float[rad * 2 + 1];
        for (int i = -rad; i <= rad; i++) kernel[i + rad] = (float)Math.Exp(-i * i / (2 * sigma * sigma));
        float sum = kernel.Sum();
        for (int i = 0; i < kernel.Length; i++) kernel[i] /= sum;

        var a = new float[w * h * 3];
        var b = new float[w * h * 3];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) for (int c = 0; c < 3; c++)
        {
            float v = 0;
            for (int i = -rad; i <= rad; i++) v += p[(y * w + Math.Clamp(x + i, 0, w - 1)) * 4 + c] * kernel[i + rad];
            a[(y * w + x) * 3 + c] = v;
        }
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) for (int c = 0; c < 3; c++)
        {
            float v = 0;
            for (int i = -rad; i <= rad; i++) v += a[(Math.Clamp(y + i, 0, h - 1) * w + x) * 3 + c] * kernel[i + rad];
            b[(y * w + x) * 3 + c] = v;
        }
        return b;
    }
}
