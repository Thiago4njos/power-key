using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PowerKey.Popup;

namespace PowerKey.Demo;

/// <summary>Cenas do README para designers. As janelas são ilustrações, sem marcas nem telas copiadas dos programas.</summary>
internal static partial class Program
{
    private static readonly Rect Win = new(70, 50, 1140, 620);

    private static void Label(DrawingContext d, string s, double x, double y, uint color, double size = 12, bool bold = false) =>
        d.DrawText(Text(s, size, B(color), bold ? FontWeights.SemiBold : null, Body), new Point(x, y));

    private static void Box(DrawingContext d, double x, double y, double w, double h, uint color, double radius = 0, double alpha = 1) =>
        d.DrawRoundedRectangle(B(color, alpha), null, new Rect(x, y, w, h), radius, radius);

    private static void Shape(DrawingContext d, Brush fill, Pen? pen, params Point[] points)
    {
        var g = new PathGeometry([new PathFigure(points[0], [new PolyLineSegment(points[1..], true)], true)]);
        d.DrawGeometry(fill, pen, g);
    }

    private static void Clipped(DrawingContext d, Rect r, double radius, Action draw)
    {
        d.PushClip(new RectangleGeometry(r, radius, radius));
        draw();
        d.Pop();
    }

    private static void WindowDots(DrawingContext d, uint color)
    {
        var pen = new Pen(B(color), 1.2);
        double x = Win.Right, y = Win.Top + 20;
        d.DrawLine(pen, new Point(x - 112, y), new Point(x - 102, y));
        d.DrawRectangle(null, pen, new Rect(x - 71, y - 5, 10, 10));
        d.DrawLine(pen, new Point(x - 30, y - 5), new Point(x - 20, y + 5));
        d.DrawLine(pen, new Point(x - 20, y - 5), new Point(x - 30, y + 5));
    }

    /// <summary>Pôster de cafeteria num editor de interface claro, com o texto em edição.</summary>
    private static BitmapSource FigmaScene()
    {
        var f = new Frame(1280, 720, 1.5);
        var poster = new Rect(400, 116, 400, 500);
        var title = Text("Manha", 92, Brushes.White, FontWeights.Bold);
        var at = new Point(poster.X + 30, 428);
        f.Draw(d =>
        {
            Wallpaper(d, 1280, 720);
            Shadowed(d, Win, 12, B(0xEDEDF0));
            Clipped(d, Win, 12, () =>
            {
                Box(d, Win.X, Win.Y, Win.Width, 40, 0xFFFFFF);
                Box(d, Win.X, Win.Y + 40, 210, 600, 0xFFFFFF);
                Box(d, Win.Right - 220, Win.Y + 40, 220, 600, 0xFFFFFF);
                foreach (var line in new[] { new Rect(Win.X, Win.Y + 40, Win.Width, 1), new Rect(Win.X + 210, Win.Y + 40, 1, 600), new Rect(Win.Right - 221, Win.Y + 40, 1, 600) })
                    d.DrawRectangle(B(0xE3E3E8), null, line);
            });
            Box(d, Win.X + 12, Win.Y + 8, 170, 26, 0xF0F0F4, 7);
            Label(d, "Cafeteria – Figma", Win.X + 26, Win.Y + 12, 0x1D1D1F, 12.5, true);
            WindowDots(d, 0x6E6E73);

            // Camadas
            Label(d, "Camadas", Win.X + 18, Win.Y + 56, 0x1D1D1F, 12.5, true);
            (string Icon, string Name, int Level)[] layers = [("#", "Pôster", 0), ("T", "Manha", 1), ("T", "com café", 1), ("○", "Xícara", 1), ("○", "Pires", 1), ("□", "Fundo", 1)];
            for (int i = 0; i < layers.Length; i++)
            {
                double y = Win.Y + 86 + i * 30;
                if (i == 1) Box(d, Win.X + 8, y - 5, 194, 28, 0xDCEBFF, 6);
                Label(d, layers[i].Icon, Win.X + 20 + layers[i].Level * 18, y, i == 1 ? 0x0A6CFFu : 0x8E8E93, 12, true);
                Label(d, layers[i].Name, Win.X + 40 + layers[i].Level * 18, y, 0x1D1D1F, 12.5);
            }

            // Propriedades
            double px = Win.Right - 202;
            Label(d, "Texto", px, Win.Y + 56, 0x1D1D1F, 12.5, true);
            string[] fields = ["Segoe UI Variable", "Bold", "92"];
            (double X, double Y, double W)[] slots = [(0, 82, 184), (0, 116, 112), (120, 116, 64)];
            for (int i = 0; i < 3; i++)
            {
                Box(d, px + slots[i].X, Win.Y + slots[i].Y, slots[i].W, 28, 0xF3F3F6, 6);
                Label(d, fields[i], px + slots[i].X + 10, Win.Y + slots[i].Y + 6, 0x3A3A3C);
            }
            Label(d, "Cores", px, Win.Y + 168, 0x1D1D1F, 12.5, true);
            uint[] colors = [0xFF7A59, 0xFF4F87, 0x7A3CF0, 0xFFD27A, 0x5B2A1E, 0xFFFFFF];
            for (int i = 0; i < colors.Length; i++)
                d.DrawEllipse(B(colors[i]), new Pen(B(0, .12), 1), new Point(px + 13 + i * 31, Win.Y + 206), 11, 11);

            // Pôster
            Label(d, "Pôster", poster.X, poster.Y - 20, 0x0A6CFF, 12);
            Clipped(d, poster, 0, () =>
            {
                d.DrawRectangle(new LinearGradientBrush([new(Rgb(0xFFB25E), 0), new(Rgb(0xFF5F6D), .5), new(Rgb(0x8A3FFC), 1)], 65), null, poster);
                d.DrawEllipse(B(0xFFFFFF, .13), null, new Point(poster.Right - 30, poster.Y + 40), 150, 150);
                d.DrawEllipse(B(0xFFFFFF, .10), null, new Point(poster.X + 10, poster.Y + 330), 120, 120);
                var c = new Point(poster.X + 200, poster.Y + 165);
                d.DrawEllipse(B(0x3A0F2C, .18), null, c + new Vector(8, 16), 140, 140);
                d.DrawEllipse(B(0xFFF6EA), null, c, 136, 136);
                d.DrawEllipse(null, new Pen(B(0xF1DEC8), 3), c, 112, 112);
                d.DrawLine(new Pen(B(0xFFFFFF), 26) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, c + new Vector(60, -60), c + new Vector(98, -98));
                d.DrawEllipse(B(0x3A0F2C, .14), null, c + new Vector(4, 8), 90, 90);
                d.DrawEllipse(Brushes.White, null, c, 88, 88);
                d.DrawEllipse(new RadialGradientBrush(Rgb(0xA8643A), Rgb(0x5B2A1E)), null, c, 75, 75);
                var heart = Geometry.Parse("M0,34 C-50,0 -36,-36 -12,-32 C-4,-31 0,-24 0,-18 C0,-24 4,-31 12,-32 C36,-36 50,0 0,34 Z").Clone();
                heart.Transform = new TranslateTransform(c.X, c.Y);
                d.DrawGeometry(B(0xFFEBD2), null, heart);
                d.DrawText(title, at);
                d.DrawText(Text("com café", 38, Brushes.White, FontWeights.SemiBold), new Point(at.X + 5, 540));
            });

            // Texto em edição
            var box = new Rect(at.X - 3, at.Y + 12, title.Width + 14, title.Height - 18);
            d.DrawRectangle(null, new Pen(B(0x0A84FF), 1.6), box);
            foreach (var p in new[] { box.TopLeft, box.TopRight, box.BottomLeft, box.BottomRight })
                d.DrawRectangle(Brushes.White, new Pen(B(0x0A84FF), 1.4), new Rect(p.X - 4, p.Y - 4, 8, 8));
            d.DrawRectangle(Brushes.White, null, new Rect(at.X + title.Width + 3, at.Y + 28, 2.4, 74));

            // Barra de ferramentas
            var bar = new Rect(490, 626, 220, 36);
            d.DrawRoundedRectangle(Brushes.White, new Pen(B(0xD4D4DA), 1), bar, 11, 11);
            string[] tools = ["↖", "#", "□", "✎", "T"];
            for (int i = 0; i < tools.Length; i++)
            {
                double x = bar.X + 8 + i * 42;
                if (i == 4) Box(d, x, bar.Y + 4, 36, 28, 0x0A84FF, 7);
                var t = Text(tools[i], 15, i == 4 ? Brushes.White : B(0x3A3A3C), FontWeights.SemiBold);
                d.DrawText(t, new Point(x + 18 - t.Width / 2, bar.Y + 18 - t.Height / 2));
            }
        });
        double before = Text("Manh", 92, Brushes.White, FontWeights.Bold).Width;
        f.Popup(Config.Variants["a"], at.X + before, at.Y + 4 - PopupView.Measure(8, .8).Height, .8, .25, 1);
        return f.Bitmap;
    }

    /// <summary>Cartaz de praia num editor de imagem escuro. O painel abre perto do mouse, como acontece no Photoshop.</summary>
    private static BitmapSource PhotoshopScene()
    {
        var f = new Frame(1280, 720, 1.5);
        var art = new Rect(160, 150, 780, 480);
        var title = Text("VERA", 150, Brushes.White, FontWeights.Bold);
        var at = new Point(art.X + 54, art.Y + 218);
        double before = Text("VER", 150, Brushes.White, FontWeights.Bold).Width;
        var mouse = new Point(at.X + before + 34, at.Y + 32);
        f.Draw(d =>
        {
            Wallpaper(d, 1280, 720);
            Shadowed(d, Win, 12, B(0x1F1F22));
            Clipped(d, Win, 12, () =>
            {
                Box(d, Win.X, Win.Y, Win.Width, 40, 0x2C2C30);
                Box(d, Win.X, Win.Y + 41, Win.Width, 36, 0x36363B);
                Box(d, Win.X, Win.Y + 78, 48, 600, 0x36363B);
                Box(d, Win.Right - 226, Win.Y + 78, 226, 600, 0x36363B);
            });
            Label(d, "Photoshop", Win.X + 18, Win.Y + 11, 0xF2F2F7, 13, true);
            Label(d, "Arquivo     Editar     Imagem     Camada     Texto", Win.X + 108, Win.Y + 12, 0xB8B8C0, 12);
            WindowDots(d, 0xC7C7CC);
            Label(d, "T", Win.X + 19, Win.Y + 48, 0xFFFFFF, 15, true);
            (string Text, double X, double W)[] options = [("Segoe UI Variable", 52, 150), ("Bold", 210, 80), ("150 pt", 298, 70)];
            foreach (var o in options)
            {
                Box(d, Win.X + o.X, Win.Y + 47, o.W, 24, 0x242427, 5);
                Label(d, o.Text, Win.X + o.X + 10, Win.Y + 51, 0xD8D8DE);
            }
            Box(d, Win.X + 380, Win.Y + 49, 20, 20, 0xFFFFFF, 4);

            string[] tools = ["✥", "⬚", "✂", "✎", "◐", "T", "▭", "⌕"];
            for (int i = 0; i < tools.Length; i++)
            {
                double y = Win.Y + 90 + i * 38;
                if (i == 5) Box(d, Win.X + 7, y, 34, 32, 0x0A84FF, 7);
                var t = Text(tools[i], 16, i == 5 ? Brushes.White : B(0xC7C7CC));
                d.DrawText(t, new Point(Win.X + 24 - t.Width / 2, y + 16 - t.Height / 2));
            }

            // Cartaz
            Clipped(d, art, 0, () =>
            {
                Point P(double x, double y) => new(art.X + art.Width * x, art.Y + art.Height * y);
                d.DrawRectangle(new LinearGradientBrush([new(Rgb(0x2B1B6B), 0), new(Rgb(0xC2347F), .42), new(Rgb(0xFF8A4C), .72), new(Rgb(0xFFD37A), 1)], 90), null, art);
                d.DrawEllipse(new RadialGradientBrush(Color.FromArgb(170, 255, 214, 130), Color.FromArgb(0, 255, 180, 90)), null, P(.7, .5), 250, 250);
                d.DrawEllipse(new LinearGradientBrush(Rgb(0xFFF3B8), Rgb(0xFF9A5A), 90), null, P(.7, .5), 105, 105);
                Shape(d, B(0x7B2A78, .75), null, P(0, .74), P(.13, .55), P(.24, .66), P(.38, .48), P(.55, .72), P(.7, .62), P(.86, .74), P(1, .58), P(1, 1), P(0, 1));
                Shape(d, B(0x44206A, .9), null, P(0, .84), P(.16, .7), P(.33, .82), P(.5, .74), P(.68, .86), P(.85, .73), P(1, .82), P(1, 1), P(0, 1));
                d.DrawRectangle(new LinearGradientBrush(Rgb(0x1F8FB5), Rgb(0x123A78), 90), null, new Rect(P(0, .87), P(1, 1)));
                for (int i = 0; i < 9; i++) Box(d, art.X + 455 + i % 3 * 34 - i * 5, art.Y + 426 + i * 5.5, 60 + i * 7, 2.4, 0xFFD9A0, 1.2, .7);
                d.DrawText(title, at);
                d.DrawText(Text("FESTIVAL DE", 27, B(0xFFFFFF, .95), FontWeights.SemiBold), new Point(at.X + 8, art.Y + 214));
            });
            d.DrawRectangle(Brushes.White, null, new Rect(at.X + title.Width + 5, at.Y + 46, 3, 112));
            d.DrawLine(new Pen(B(0xFFFFFF, .8), 1.4) { DashStyle = DashStyles.Dash }, new Point(at.X + 6, at.Y + 164), new Point(at.X + title.Width, at.Y + 164));

            // Camadas
            double lx = Win.Right - 212;
            Label(d, "Camadas", lx, Win.Y + 92, 0xF2F2F7, 13, true);
            (string Name, Brush Thumb)[] layers =
            [
                ("VERA", B(0x4A4A50)), ("Festival de", B(0x4A4A50)), ("Sol", new RadialGradientBrush(Rgb(0xFFF3B8), Rgb(0xFF9A5A))),
                ("Montanhas", new LinearGradientBrush(Rgb(0x7B2A78), Rgb(0x44206A), 90)), ("Mar", new LinearGradientBrush(Rgb(0x1F8FB5), Rgb(0x123A78), 90)),
                ("Céu", new LinearGradientBrush(Rgb(0x2B1B6B), Rgb(0xFF8A4C), 90)),
            ];
            for (int i = 0; i < layers.Length; i++)
            {
                double y = Win.Y + 122 + i * 48;
                if (i == 0) Box(d, lx - 6, y - 4, 210, 44, 0x0A84FF, 7, .35);
                d.DrawRoundedRectangle(layers[i].Thumb, null, new Rect(lx + 2, y, 48, 36), 4, 4);
                if (i < 2) Label(d, "T", lx + 21, y + 7, 0xFFFFFF, 15, true);
                Label(d, layers[i].Name, lx + 62, y + 9, 0xF2F2F7, 13);
            }
        });
        string[] upper = [.. Config.Variants["a"].Select(s => s == "ª" ? s : s.ToUpperInvariant())];
        f.Popup(upper, mouse.X, mouse.Y - 14 - PopupView.Measure(8, 1.15).Height, 1.15, .25, 1);
        f.Draw(d => Shape(d, Brushes.White, new Pen(B(0x1D1D1F), 1.4) { LineJoin = PenLineJoin.Round },
            new[] { (0.0, 0.0), (0, 23), (5.4, 18), (9.2, 26.6), (13, 25), (9.4, 16.6), (16.6, 16.2) }.Select(p => mouse + new Vector(p.Item1, p.Item2)).ToArray()));
        return f.Bitmap;
    }
}
