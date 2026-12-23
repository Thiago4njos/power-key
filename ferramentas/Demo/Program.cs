using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PowerKey.Popup;
using PowerKey.Settings;

namespace PowerKey.Demo;

/// <summary>
/// Desenha as artes do README. Os cenários são ilustrações; o painel de acentos é desenhado
/// pelo próprio código do app e a janela de Configurações é um print de verdade.
/// Uso: dotnet run --project ferramentas/Demo [pasta] [nome] (precisa do ffmpeg para os GIFs).
/// </summary>
internal static partial class Program
{
    private const int Fps = 20;
    private static readonly FontFamily Ui = new("Segoe UI Variable Display, Segoe UI");
    private static readonly FontFamily Body = new("Segoe UI");
    private static readonly AppConfig Config = new();
    private static string _out = "", _tmp = "";

    [STAThread]
    private static void Main(string[] args)
    {
        _out = Path.GetFullPath(args.FirstOrDefault() ?? "docs/imagens");
        _tmp = Path.Combine(Path.GetTempPath(), "powerkey-demo-" + Environment.ProcessId);
        Directory.CreateDirectory(_out);
        Directory.CreateDirectory(_tmp);
        _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        try
        {
            // Um segundo argumento gera só o que tiver esse nome.
            (string Name, Action Make)[] items =
            [
                ("capa", () => Save(Cover(), "capa.png")),
                ("figma", () => Save(FigmaScene(), "figma.png")),
                ("photoshop", () => Save(PhotoshopScene(), "photoshop.png")),
                ("tamanhos", () => Save(Sizes(), "tamanhos.png")),
                ("letras", () => Save(Letters(), "letras.png")),
                ("configuracoes", Settings),
                ("demo-numero", () => Gif("demo-numero", NoteStory())),
                ("demo-setas", () => Gif("demo-setas", ChatStory())),
                ("opacidade", () => Gif("opacidade", OpacityStory())),
                ("instalador", InstallerArt),
                ("loja", StoreArt),
            ];
            foreach (var (name, make) in items) if (args.Length < 2 || name.Contains(args[1])) make();
        }
        finally { Directory.Delete(_tmp, true); }
    }

    // ---------- Base ----------

    private sealed class Frame(double width, double height, double scale)
    {
        public readonly double W = width, H = height, S = scale;
        private readonly RenderTargetBitmap _bmp = new((int)(width * scale), (int)(height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        public BitmapSource Bitmap => _bmp;

        public void Draw(Action<DrawingContext> draw)
        {
            var v = new DrawingVisual();
            using (var d = v.RenderOpen()) draw(d);
            _bmp.Render(v);
        }

        /// <summary>O painel do app sobre o que já foi desenhado, como na tela: captura, vidro e letras.</summary>
        public void Popup(string[] options, double x, double y, double k, double opacity, int selected = -1, double show = 1)
        {
            var (w, h, radius, padX) = PopupView.Measure(options.Length, k);
            int pw = (int)Math.Round(w * S), ph = (int)Math.Round(h * S), px = (int)Math.Round((x - padX) * S), py = (int)Math.Round(y * S);
            var back = new byte[pw * ph * 4];
            _bmp.CopyPixels(new Int32Rect(px, py, pw, ph), back, pw * 4, 0);
            var theme = GlassTheme.For(back, opacity);
            var glass = new ImageBrush(GlassRenderer.Render(back, pw, ph, radius, S, k, theme)) { Stretch = Stretch.Fill };
            var view = new PopupView(options, glass, theme, k) { Opacity = show, RenderTransformOrigin = new Point(.1, 1) };
            view.RenderTransform = new ScaleTransform(.95 + .05 * show, .95 + .05 * show);
            view.Select(selected);
            var host = new System.Windows.Controls.Canvas { Width = W, Height = H };
            System.Windows.Controls.Canvas.SetLeft(view, px / S);
            System.Windows.Controls.Canvas.SetTop(view, py / S);
            host.Children.Add(view);
            host.Measure(new Size(W, H));
            host.Arrange(new Rect(0, 0, W, H));
            _bmp.Render(host);
        }
    }

    private static Color Rgb(uint c) => Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c);
    private static SolidColorBrush B(uint c, double a = 1) => new(Rgb(c)) { Opacity = a };

    private static FormattedText Text(string s, double size, Brush brush, FontWeight? weight = null, FontFamily? font = null) =>
        new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(font ?? Ui, FontStyles.Normal, weight ?? FontWeights.Normal, FontStretches.Normal), size, brush, 2);

    private static void Save(BitmapSource bmp, string name, string? folder = null)
    {
        var png = new PngBitmapEncoder { Frames = { BitmapFrame.Create(bmp) } };
        using var f = File.Create(Path.Combine(folder ?? _out, name));
        png.Save(f);
    }

    private static void Gif(string name, IEnumerable<BitmapSource> frames)
    {
        string dir = Path.Combine(_tmp, name);
        Directory.CreateDirectory(dir);
        int n = 0;
        foreach (var f in frames) Save(f, $"{n++:0000}.png", dir);
        var p = Process.Start(new ProcessStartInfo("ffmpeg")
        {
            ArgumentList = { "-y", "-loglevel", "error", "-framerate", $"{Fps}", "-i", Path.Combine(dir, "%04d.png"), "-filter_complex",
                "split[a][b];[a]palettegen=stats_mode=full[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle", Path.Combine(_out, name + ".gif") },
        })!;
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException("ffmpeg falhou em " + name);
        Console.WriteLine($"{name}.gif: {n} quadros");
    }

    /// <summary>Papel de parede: manchas de cor, para o vidro ter o que refratar.</summary>
    private static void Wallpaper(DrawingContext d, double w, double h)
    {
        d.DrawRectangle(new LinearGradientBrush(Rgb(0x1B1464), Rgb(0x3A0F5C), 30), null, new Rect(0, 0, w, h));
        void Glow(uint c, double x, double y, double r, double a = 1)
        {
            var col = Rgb(c);
            d.DrawEllipse(new RadialGradientBrush([new(Color.FromArgb((byte)(255 * a), col.R, col.G, col.B), 0), new(Color.FromArgb(0, col.R, col.G, col.B), 1)]), null, new Point(w * x, h * y), h * r, h * r);
        }
        Glow(0xFF3D81, .86, .12, .85, .95);
        Glow(0xFFB03A, 1.0, .75, .75, .95);
        Glow(0x19C3D8, .48, 1.02, .75, .9);
        Glow(0x3A6BFF, .08, .15, .9, .9);
        Glow(0x9B4DFF, .55, .3, .5, .5);
    }

    private static void Shadowed(DrawingContext d, Rect r, double radius, Brush fill)
    {
        for (int i = 14; i > 0; i--)
        {
            var s = r;
            s.Inflate(i * 1.6, i * 1.6);
            s.Offset(0, 8);
            d.DrawRoundedRectangle(B(0, .018), null, s, radius + i * 1.6, radius + i * 1.6);
        }
        d.DrawRoundedRectangle(fill, null, r, radius, radius);
    }

    private static void Key(DrawingContext d, double cx, double y, string label, bool down)
    {
        var t = Text(label, 17, down ? Brushes.White : B(0x1D1D1F), FontWeights.SemiBold);
        double w = Math.Max(42, t.Width + 26);
        var r = new Rect(cx - w / 2, y + (down ? 2 : 0), w, 40);
        if (!down) d.DrawRoundedRectangle(B(0xB9B9C2), null, new Rect(r.X, r.Y + 3, w, 40), 9, 9);
        d.DrawRoundedRectangle(down ? B(0x0A84FF) : B(0xFFFFFF), null, r, 9, 9);
        d.DrawText(t, new Point(cx - t.Width / 2, r.Y + (40 - t.Height) / 2));
    }

    // ---------- Imagens paradas ----------

    private static BitmapSource Icon() =>
        BitmapDecoder.Create(new Uri("pack://application:,,,/PowerKey.ico"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad)
            .Frames.OrderByDescending(x => x.PixelWidth).First();

    /// <summary>Imagens do assistente de instalação: a lateral (164×314) e o ícone do canto, em 1x e 2x.</summary>
    private static void InstallerArt()
    {
        string folder = Path.GetFullPath("instalador/imagens");
        Directory.CreateDirectory(folder);
        foreach (int s in new[] { 1, 2 })
        {
            var side = new Frame(164, 314, s);
            side.Draw(d =>
            {
                Wallpaper(d, 164, 314);
                d.DrawImage(Icon(), new Rect(50, 34, 64, 64));
                var name = Text("POWER KEY", 20, Brushes.White, FontWeights.Bold);
                d.DrawText(name, new Point((164 - name.Width) / 2, 108));
                d.DrawText(Text("Amanhã", 28, Brushes.White, FontWeights.SemiBold), new Point(16, 240));
            });
            string[] options = [.. Config.Variants["a"].Take(3)];
            var (w, _, _, padX) = PopupView.Measure(3, .8);
            side.Popup(options, (164 - w) / 2 + padX, 168, .8, .16, 1);
            Save(side.Bitmap, $"lateral-{s}x.png", folder);

            var small = new Frame(58, 58, s);
            small.Draw(d => d.DrawImage(Icon(), new Rect(3, 3, 52, 52)));
            Save(small.Bitmap, $"icone-{s}x.png", folder);
        }
    }

    /// <summary>Ícones do pacote da Microsoft Store e as imagens da página do app (1920×1080).</summary>
    private static void StoreArt()
    {
        string assets = Path.GetFullPath("loja/Assets"), page = Path.GetFullPath("loja/imagens");
        Directory.CreateDirectory(assets);
        Directory.CreateDirectory(page);
        void Tile(string name, int w, int h, double icon)
        {
            var f = new Frame(w, h, 1);
            double s = Math.Round(h * icon);
            f.Draw(d => d.DrawImage(Icon(), new Rect((w - s) / 2, (h - s) / 2, s, s)));
            Save(f.Bitmap, name + ".png", assets);
        }
        foreach (int k in new[] { 100, 200 })
        {
            Tile($"StoreLogo.scale-{k}", 50 * k / 100, 50 * k / 100, 1);
            Tile($"Square44x44Logo.scale-{k}", 44 * k / 100, 44 * k / 100, 1);
            Tile($"Square150x150Logo.scale-{k}", 150 * k / 100, 150 * k / 100, .6);
            Tile($"Wide310x150Logo.scale-{k}", 310 * k / 100, 150 * k / 100, .6);
        }
        foreach (int s in new[] { 16, 24, 32, 48, 256 })
            foreach (string form in new[] { "", "_altform-unplated", "_altform-lightunplated" })
                Tile($"Square44x44Logo.targetsize-{s}{form}", s, s, 1);

        void Page(string name, string title, Action<DrawingContext> scene, Action<Frame> popups)
        {
            var f = new Frame(1280, 720, 1.5);
            f.Draw(d =>
            {
                Wallpaper(d, 1280, 720);
                var t = Text(title, 44, Brushes.White, FontWeights.Bold);
                d.DrawText(t, new Point((1280 - t.Width) / 2, 44));
                scene(d);
            });
            popups(f);
            Save(f.Bitmap, name + ".png", page);
        }

        double before = Text("Amanh", 52, Brushes.Black, font: Body).Width;
        Page("1-segure-a-letra", "Segure uma letra e escolha o acento", d =>
        {
            Shadowed(d, new Rect(140, 150, 1000, 500), 14, B(0xFBFBFD));
            d.DrawText(Text("Anotações", 18, B(0x6E6E73), FontWeights.SemiBold), new Point(168, 166));
            d.DrawLine(new Pen(B(0xE2E2E7), 1), new Point(140, 204), new Point(1140, 204));
            d.DrawText(Text("Amanha", 52, B(0x1D1D1F), font: Body), new Point(200, 430));
        }, f => f.Popup(Config.Variants["a"], 200 + before, 424 - PopupView.Measure(8, 1.6).Height, 1.6, .25, 1));

        string[] order = ["a", "o", "e", "i", "u", "c", "n"];
        (double X, double Y) Place(int i) => i switch { 0 => (140, 170), 1 => (680, 170), 2 => (140, 350), 3 => (520, 350), 4 => (850, 350), 5 => (140, 530), _ => (520, 530) };
        Page("2-todas-as-letras", "Todos os acentos do português, e mais alguns", d =>
        {
            for (int i = 0; i < order.Length; i++) Key(d, Place(i).X + 21, Place(i).Y + 28, order[i].ToUpperInvariant(), false);
        }, f =>
        {
            for (int i = 0; i < order.Length; i++) f.Popup(Config.Variants[order[i]], Place(i).X + 74, Place(i).Y + 8, i < 2 ? .95 : 1, .25);
        });

        Settings();
        var shot = BitmapDecoder.Create(new Uri(Path.Combine(_out, "configuracoes.png")), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        Page("3-do-seu-jeito", "Do seu jeito: tamanho, opacidade e tempo", d =>
        {
            double h = 560, w = h * shot.PixelWidth / shot.PixelHeight;
            var r = new Rect((1280 - w) / 2, 125, w, h);
            Shadowed(d, r, 8, Brushes.White);
            d.PushClip(new RectangleGeometry(r, 8, 8));
            d.DrawImage(shot, r);
            d.Pop();
        }, _ => { });
    }

    private static BitmapSource Cover()
    {
        var f = new Frame(1280, 640, 1);
        f.Draw(d =>
        {
            Wallpaper(d, 1280, 640);
            d.DrawImage(Icon(), new Rect(90, 86, 84, 84));
            d.DrawText(Text("POWER KEY", 76, Brushes.White, FontWeights.Bold), new Point(198, 74));
            d.DrawText(Text("Segure uma letra. Escolha o acento.", 34, B(0xFFFFFF, .95)), new Point(92, 196));
            d.DrawText(Text("O jeito do Mac de acentuar, no Windows inteiro.", 23, B(0xFFFFFF, .82)), new Point(93, 248));
            d.DrawText(Text("Amanhã", 84, Brushes.White, FontWeights.SemiBold), new Point(88, 494));
        });
        double before = Text("Amanh", 84, Brushes.White, FontWeights.SemiBold).Width;
        f.Popup(Config.Variants["a"], 88 + before, 348, 2, .16, 1);
        return f.Bitmap;
    }

    private static BitmapSource Sizes()
    {
        var f = new Frame(1000, 330, 1.5);
        (double K, double X, string Label)[] items = [(.5, 60, "50% (padrão)"), (1, 285, "100% (igual ao Mac)"), (1.5, 645, "150%")];
        string[] options = [.. Config.Variants["e"].Take(4)];
        f.Draw(d =>
        {
            Wallpaper(d, 1000, 330);
            foreach (var (k, x, label) in items) d.DrawText(Text(label, 18, Brushes.White, FontWeights.SemiBold), new Point(x, 250));
        });
        foreach (var (k, x, _) in items) f.Popup(options, x + PopupView.Measure(4, k).PadX, 215 - PopupView.Measure(4, k).Height, k, .25, 0);
        return f.Bitmap;
    }

    private static BitmapSource Letters()
    {
        var f = new Frame(1000, 520, 1.5);
        string[] order = ["a", "o", "e", "i", "u", "c", "n"];
        (double X, double Y) Place(int i) => i switch { 0 => (40, 40), 1 => (520, 40), 2 => (40, 200), 3 => (400, 200), 4 => (700, 200), 5 => (40, 360), _ => (400, 360) };
        f.Draw(d =>
        {
            Wallpaper(d, 1000, 520);
            for (int i = 0; i < order.Length; i++)
            {
                var (x, y) = Place(i);
                Key(d, x + 21, y + 28, order[i].ToUpperInvariant(), false);
            }
        });
        for (int i = 0; i < order.Length; i++)
        {
            var (x, y) = Place(i);
            f.Popup(Config.Variants[order[i]], x + 74, y + 8, i < 2 ? .92 : 1, .25);
        }
        return f.Bitmap;
    }

    // ---------- Animações ----------

    private static IEnumerable<int> Hold(double seconds) => Enumerable.Range(0, (int)Math.Round(seconds * Fps));

    /// <summary>Um passo da história: texto na tela, tecla mostrada e painel.</summary>
    private readonly record struct Shot(string Text, string? Key = null, bool Down = false, string[]? Options = null, int Selected = -1, double Show = 1, string Caption = "");

    private static IEnumerable<Shot> Type(string from, string add, string caption = "")
    {
        for (int i = 1; i <= add.Length; i++) foreach (int _ in Hold(.08)) yield return new(from + add[..i], Caption: caption);
    }

    private static IEnumerable<Shot> OpenPopup(string text, string key, string[] options, string caption)
    {
        foreach (int _ in Hold(.35)) yield return new(text, key, true, Caption: caption);
        foreach (int i in Hold(.15)) yield return new(text, key, true, options, -1, (i + 1) / 3.0, caption);
        foreach (int _ in Hold(.9)) yield return new(text, key, true, options, Caption: caption);
    }

    private static IEnumerable<Shot> Pick(string text, string result, string key, string[] options, int index, string caption)
    {
        foreach (int _ in Hold(.2)) yield return new(text, key, true, options, index, 1, caption);
        foreach (int _ in Hold(.55)) yield return new(result, key, true, Caption: caption);
        foreach (int _ in Hold(.2)) yield return new(result, Caption: caption);
    }

    private static IEnumerable<BitmapSource> NoteStory()
    {
        string[] a = Config.Variants["a"], c = Config.Variants["c"], o = Config.Variants["o"];
        IEnumerable<Shot> Story()
        {
            const string hold = "Segure a letra", pick = "Aperte o número";
            foreach (var s in Type("", "Amanha")) yield return s;
            foreach (var s in OpenPopup("Amanha", "A", a, hold)) yield return s;
            foreach (var s in Pick("Amanha", "Amanhã", "2", a, 1, pick)) yield return s;
            foreach (var s in Type("Amanhã", " tem apresentac")) yield return s;
            foreach (var s in OpenPopup("Amanhã tem apresentac", "C", c, hold)) yield return s;
            foreach (var s in Pick("Amanhã tem apresentac", "Amanhã tem apresentaç", "1", c, 0, pick)) yield return s;
            foreach (var s in Type("Amanhã tem apresentaç", "a")) yield return s;
            foreach (var s in OpenPopup("Amanhã tem apresentaça", "A", a, hold)) yield return s;
            foreach (var s in Pick("Amanhã tem apresentaça", "Amanhã tem apresentaçã", "2", a, 1, pick)) yield return s;
            foreach (var s in Type("Amanhã tem apresentaçã", "o.")) yield return s;
            foreach (int _ in Hold(1.6)) yield return new("Amanhã tem apresentação.", Caption: "Pronto");
        }
        int n = 0;
        foreach (var s in Story())
        {
            var f = new Frame(800, 450, 1.25);
            var (tx, ty) = (92.0, 196.0);
            var text = Text(s.Text, 30, B(0x1D1D1F), font: Body);
            f.Draw(d =>
            {
                Wallpaper(d, 800, 450);
                Shadowed(d, new Rect(50, 40, 700, 300), 12, B(0xFBFBFD));
                d.DrawText(Text("Anotações", 14, B(0x6E6E73), FontWeights.SemiBold), new Point(70, 52));
                d.DrawLine(new Pen(B(0xE2E2E7), 1), new Point(50, 80), new Point(750, 80));
                d.DrawText(text, new Point(tx, ty));
                if (n / 10 % 2 == 0 || s.Key is not null) d.DrawRectangle(B(0x1D1D1F), null, new Rect(tx + text.WidthIncludingTrailingWhitespace + 1, ty + 4, 1.6, 32));
                Footer(d, s);
            });
            if (s.Options is not null) AbovePopup(f, s, tx, ty, 30, Body, 1);
            n++;
            yield return f.Bitmap;
        }
    }

    private static IEnumerable<BitmapSource> ChatStory()
    {
        string[] e = Config.Variants["e"];
        IEnumerable<Shot> Story()
        {
            const string hold = "Segure a letra", move = "Ande com as setas", enter = "Enter escolhe";
            foreach (var s in Type("", "Voce")) yield return s;
            foreach (var s in OpenPopup("Voce", "E", e, hold)) yield return s;
            foreach (int i in new[] { 0, 1 })
            {
                foreach (int _ in Hold(.2)) yield return new("Voce", "→", true, e, i, 1, move);
                foreach (int _ in Hold(.35)) yield return new("Voce", "→", false, e, i, 1, move);
            }
            foreach (var s in Pick("Voce", "Você", "Enter", e, 1, enter)) yield return s;
            foreach (var s in Type("Você", " vem pro cafe")) yield return s;
            foreach (var s in OpenPopup("Você vem pro cafe", "E", e, hold)) yield return s;
            foreach (int _ in Hold(.2)) yield return new("Você vem pro cafe", "→", true, e, 0, 1, move);
            foreach (int _ in Hold(.35)) yield return new("Você vem pro cafe", "→", false, e, 0, 1, move);
            foreach (var s in Pick("Você vem pro cafe", "Você vem pro café", "Enter", e, 0, enter)) yield return s;
            foreach (var s in Type("Você vem pro café", "?")) yield return s;
            foreach (int _ in Hold(1.6)) yield return new("Você vem pro café?", Caption: "Pronto");
        }
        int n = 0;
        foreach (var s in Story())
        {
            var f = new Frame(800, 450, 1.25);
            var (tx, ty) = (92.0, 276.0);
            var text = Text(s.Text, 24, B(0xF2F2F7), font: Body);
            f.Draw(d =>
            {
                Wallpaper(d, 800, 450);
                Shadowed(d, new Rect(50, 30, 700, 312), 12, B(0x1C1C20));
                void Bubble(string t, double y, bool mine)
                {
                    var m = Text(t, 19, Brushes.White, font: Body);
                    double w = m.Width + 32, x = mine ? 726 - w : 74;
                    d.DrawRoundedRectangle(mine ? B(0x0A6E5C) : B(0x34343B), null, new Rect(x, y, w, 42), 14, 14);
                    d.DrawText(m, new Point(x + 16, y + (42 - m.Height) / 2));
                }
                Bubble("Oi! Terminei a edição do vídeo", 50, false);
                Bubble("Ficou ótimo, parabéns!", 104, true);
                Bubble("Obrigado! Bora comemorar?", 158, false);
                d.DrawRoundedRectangle(B(0x2B2B31), null, new Rect(70, 266, 660, 54), 16, 16);
                d.DrawText(text, new Point(tx, ty));
                if (n / 10 % 2 == 0 || s.Key is not null) d.DrawRectangle(Brushes.White, null, new Rect(tx + text.WidthIncludingTrailingWhitespace + 1, ty + 3, 1.6, 27));
                Footer(d, s);
            });
            if (s.Options is not null) AbovePopup(f, s, tx, ty, 24, Body, .9);
            n++;
            yield return f.Bitmap;
        }
    }

    private static void AbovePopup(Frame f, Shot s, double tx, double ty, double size, FontFamily font, double k)
    {
        double before = Text(s.Text[..^1], size, Brushes.Black, font: font).WidthIncludingTrailingWhitespace;
        f.Popup(s.Options!, tx + before, ty - PopupView.Measure(s.Options!.Length, k).Height - 5, k, .25, s.Selected, s.Show);
    }

    private static void Footer(DrawingContext d, Shot s)
    {
        if (s.Caption == "") return;
        var t = Text(s.Caption, 21, Brushes.White, FontWeights.SemiBold);
        double keyW = s.Key is null ? 0 : Math.Max(42, Text(s.Key, 17, Brushes.White, FontWeights.SemiBold).Width + 26) + 16, x = 400 - (t.Width + keyW) / 2;
        if (s.Key is not null) Key(d, x + (keyW - 16) / 2, 378, s.Key, s.Down);
        d.DrawText(t, new Point(x + keyW, 383));
    }

    private static IEnumerable<BitmapSource> OpacityStory()
    {
        int steps = Fps * 5;
        for (int i = 0; i < steps; i++)
        {
            double v = (1 - Math.Cos(2 * Math.PI * i / steps)) / 2;
            var f = new Frame(800, 300, 1.25);
            f.Draw(d =>
            {
                Wallpaper(d, 800, 300);
                d.DrawText(Text("Preciso revisar o arquivo\nantes da reunião de hoje", 34, B(0xFFFFFF, .9), FontWeights.SemiBold), new Point(70, 66));
                d.DrawText(Text("Opacidade", 19, Brushes.White, FontWeights.SemiBold), new Point(70, 236));
                d.DrawRoundedRectangle(B(0xFFFFFF, .35), null, new Rect(190, 247, 470, 6), 3, 3);
                d.DrawRoundedRectangle(B(0xFFFFFF), null, new Rect(190, 247, 470 * v, 6), 3, 3);
                d.DrawEllipse(B(0xFFFFFF), null, new Point(190 + 470 * v, 250), 11, 11);
                d.DrawText(Text($"{v * 100:0}%", 19, Brushes.White, FontWeights.SemiBold), new Point(684, 236));
            });
            f.Popup(Config.Variants["a"], 150, 74, 1.25, v, 1);
            yield return f.Bitmap;
        }
    }

    // ---------- Print da janela de Configurações ----------

    [DllImport("user32.dll")] private static extern bool PrintWindow(nint hwnd, nint hdc, uint flags);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd, out Int32Rect r);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint hwnd, int attr, out Int32Rect r, int size);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint hdc);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint hdc, nint obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint hdc);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint obj);
    [DllImport("user32.dll")] private static extern nint GetDC(nint hwnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint hwnd, nint hdc);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleBitmap(nint hdc, int w, int h);

    /// <summary>A janela abre fora da tela e sem receber foco, com a configuração de fábrica.</summary>
    private static void Settings()
    {
        using var store = new ConfigStore(Path.Combine(_tmp, "config.json"));
        store.Start();
        var win = new SettingsWindow(store) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -20000, Top = 0, ShowActivated = false, ShowInTaskbar = false };
        win.Show();
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
        timer.Start();
        Dispatcher.PushFrame(frame);

        nint hwnd = new WindowInteropHelper(win).Handle, screen = GetDC(0), dc = CreateCompatibleDC(screen);
        GetWindowRect(hwnd, out var r);
        DwmGetWindowAttribute(hwnd, 9, out var v, 16); // área visível, sem a borda invisível
        nint bmp = CreateCompatibleBitmap(screen, r.Width - r.X, r.Height - r.Y), old = SelectObject(dc, bmp);
        PrintWindow(hwnd, dc, 2);
        SelectObject(dc, old);
        BitmapSource image = Imaging.CreateBitmapSourceFromHBitmap(bmp, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        // Int32Rect guarda aqui esquerda, topo, direita e base.
        image = new CroppedBitmap(new FormatConvertedBitmap(image, PixelFormats.Bgr32, null, 0), new Int32Rect(v.X - r.X, v.Y - r.Y, v.Width - v.X, v.Height - v.Y));

        // Fora da tela, o Windows só entrega a barra de título; o conteúdo vem do próprio WPF.
        double s = VisualTreeHelper.GetDpi(win).DpiScaleX;
        var content = (FrameworkElement)win.Content;
        var body = new RenderTargetBitmap((int)Math.Round((content.ActualWidth + content.Margin.Left + content.Margin.Right) * s),
            (int)Math.Round((content.ActualHeight + content.Margin.Top + content.Margin.Bottom) * s), 96 * s, 96 * s, PixelFormats.Pbgra32);
        body.Render(win);
        int bar = image.PixelHeight - body.PixelHeight;
        var pixel = new byte[4];
        image.CopyPixels(new Int32Rect(image.PixelWidth / 2, 4, 1, 1), pixel, 4, 0);
        var full = new RenderTargetBitmap(image.PixelWidth, image.PixelHeight, 96, 96, PixelFormats.Pbgra32);
        var v2 = new DrawingVisual();
        using (var d = v2.RenderOpen())
        {
            d.DrawRectangle(new SolidColorBrush(Color.FromRgb(pixel[2], pixel[1], pixel[0])), null, new Rect(0, 0, image.PixelWidth, image.PixelHeight));
            d.DrawImage(new CroppedBitmap(image, new Int32Rect(0, 0, image.PixelWidth, bar)), new Rect(0, 0, image.PixelWidth, bar));
            d.DrawImage(body, new Rect((image.PixelWidth - body.PixelWidth) / 2, bar, body.PixelWidth, body.PixelHeight));
        }
        full.Render(v2);
        Save(full, "configuracoes.png");
        DeleteObject(bmp); DeleteDC(dc); ReleaseDC(0, screen);
        win.Close();
    }
}
