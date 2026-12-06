// Monta as imagens de divulgação (site e Microsoft Store) a partir das capturas do app.
// Uso: PromoGen.exe <pasta-das-capturas> <pasta-de-saida> <logo.png>
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

class PromoGen
{
    static string inDir, outDir;
    static Image logo;
    static readonly Color Violet = Color.FromArgb(124, 92, 255), Cyan = Color.FromArgb(34, 211, 238);

    static GraphicsPath Round(RectangleF r, float rad)
    {
        var p = new GraphicsPath(); float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }

    static Bitmap Canvas(int w, int h, out Graphics g)
    {
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (var b = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(13, 11, 26), Color.FromArgb(7, 16, 24), 30f))
            g.FillRectangle(b, 0, 0, w, h);
        Glow(g, w * 0.08f, h * 0.1f, h * 0.9f, Color.FromArgb(70, Violet));
        Glow(g, w * 0.95f, h * 0.95f, h * 0.8f, Color.FromArgb(45, Cyan));
        return bmp;
    }

    static void Glow(Graphics g, float cx, float cy, float r, Color c)
    {
        using (var path = new GraphicsPath())
        {
            path.AddEllipse(cx - r, cy - r, 2 * r, 2 * r);
            using (var b = new PathGradientBrush(path) { CenterColor = c, SurroundColors = new[] { Color.FromArgb(0, c) } })
                g.FillEllipse(b, cx - r, cy - r, 2 * r, 2 * r);
        }
    }

    // Desenha a janela capturada (sem a margem de sombra) com cantos arredondados e sombra própria
    static void Window(Graphics g, string file, float x, float y, float scale)
    {
        using (var src = Image.FromFile(Path.Combine(inDir, file)))
        {
            const int m = 14;
            var crop = new Rectangle(m, m, src.Width - 2 * m, src.Height - 2 * m);
            float w = crop.Width * scale, h = crop.Height * scale, rad = 20 * scale;
            for (int i = 14; i >= 1; i--)
                using (var sp = Round(new RectangleF(x - i * 1.6f, y - i * 1.6f + 10 * scale, w + i * 3.2f, h + i * 3.2f), rad + i * 1.6f))
                using (var sb = new SolidBrush(Color.FromArgb(9, 0, 0, 0)))
                    g.FillPath(sb, sp);
            using (var clip = Round(new RectangleF(x, y, w, h), rad))
            {
                var st = g.Save();
                g.SetClip(clip);
                g.DrawImage(src, new RectangleF(x, y, w, h), crop, GraphicsUnit.Pixel);
                g.Restore(st);
                using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255), 1.2f)) g.DrawPath(pen, clip);
            }
        }
    }

    static void Text(Graphics g, string s, float size, FontStyle style, Color c, float x, float y, float maxW, string family = "Segoe UI")
    {
        using (var f = new Font(family, size, style, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(c))
            g.DrawString(s, f, b, new RectangleF(x, y, maxW, 2000));
    }

    static void GradText(Graphics g, string s, float size, float x, float y)
    {
        using (var f = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
        {
            var sz = g.MeasureString(s, f);
            using (var b = new LinearGradientBrush(new RectangleF(x, y, sz.Width, sz.Height), Violet, Cyan, 0f))
                g.DrawString(s, f, b, x, y);
        }
    }

    static void Bullets(Graphics g, string[] items, float x, float y, float size, float maxW)
    {
        foreach (var it in items)
        {
            using (var b = new LinearGradientBrush(new RectangleF(x, y + size * 0.25f, size * 0.9f, size * 0.9f), Violet, Cyan, 45f))
                g.FillEllipse(b, x, y + size * 0.28f, size * 0.85f, size * 0.85f);
            using (var pen = new Pen(Color.White, size * 0.12f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                g.DrawLines(pen, new[] { new PointF(x + size * 0.22f, y + size * 0.72f), new PointF(x + size * 0.38f, y + size * 0.88f), new PointF(x + size * 0.64f, y + size * 0.55f) });
            Text(g, it, size, FontStyle.Regular, Color.FromArgb(225, 225, 238), x + size * 1.35f, y, maxW);
            y += size * 1.75f;
        }
    }

    static void Brand(Graphics g, float x, float y, float s)
    {
        g.DrawImage(logo, x, y, s, s);
        Text(g, "Pulso", s * 0.62f, FontStyle.Bold, Color.White, x + s * 1.18f, y + s * 0.1f, 900);
    }

    static void Save(Bitmap b, Graphics g, string name)
    {
        g.Dispose();
        b.Save(Path.Combine(outDir, name), ImageFormat.Png);
        b.Dispose();
        Console.WriteLine(name);
    }

    static void Main(string[] a)
    {
        inDir = a[0]; outDir = a[1]; logo = Image.FromFile(a[2]);
        Directory.CreateDirectory(outDir);
        Graphics g;

        // 1. Capa
        var b1 = Canvas(1920, 1080, out g);
        Brand(g, 140, 200, 96);
        Text(g, "O auto clicker que entende", 64, FontStyle.Bold, Color.White, 140, 350, 900);
        GradText(g, "o que você está fazendo.", 64, 140, 430);
        Bullets(g, new[] {
            "Clica só no app que você escolher e pausa sozinho",
            "Grava macros de cliques e teclas e repete",
            "Perfis que ligam sozinhos para cada jogo ou app",
            "CPS ao vivo, pontos na tela e mini painel"
        }, 146, 560, 30, 820);
        Text(g, "Grátis  ·  Windows 10 e 11  ·  sem instalar", 26, FontStyle.Regular, Color.FromArgb(150, 150, 175), 146, 820, 900);
        Window(g, "win-light-running.png", 1080, 150, 0.92f);
        Window(g, "win-dark-running.png", 1390, 110, 0.98f);
        Save(b1, g, "promo-1-capa.png");

        // 2. Macros
        var b2 = Canvas(1920, 1080, out g);
        Brand(g, 140, 200, 72);
        Text(g, "Grave uma vez.", 72, FontStyle.Bold, Color.White, 140, 330, 900);
        GradText(g, "Repita para sempre.", 72, 140, 420);
        Bullets(g, new[] {
            "Aperte F8, faça o que quiser repetir, aperte F8 de novo",
            "Cliques, teclas, rodinha e movimentos com o tempo exato",
            "Toque em 0,5×, 1×, 2× ou 4× de velocidade",
            "Repete em loop ou quantas vezes você mandar"
        }, 146, 560, 30, 820);
        Window(g, "win-dark-macros.png", 1150, 110, 0.98f);
        Save(b2, g, "promo-2-macros.png");

        // 3. Em ação (tela cheia)
        var b3 = Canvas(1920, 1080, out g);
        using (var shot = Image.FromFile(Path.Combine(inDir, "action-dark.png")))
            g.DrawImage(shot, new Rectangle(0, 0, 1920, 1080 * shot.Height / 1080 > 1080 ? 1080 : shot.Height), new Rectangle(0, 0, shot.Width, shot.Height), GraphicsUnit.Pixel);
        using (var band = new LinearGradientBrush(new Rectangle(0, 780, 1920, 300), Color.FromArgb(0, 10, 10, 18), Color.FromArgb(235, 10, 10, 18), 90f))
            g.FillRectangle(band, 0, 780, 1920, 300);
        Text(g, "Pontos na tela, mini painel e CPS ao vivo", 52, FontStyle.Bold, Color.White, 140, 900, 1200);
        Text(g, "Monte uma sequência com F7 e veja exatamente onde o Pulso vai clicar.", 28, FontStyle.Regular, Color.FromArgb(190, 190, 210), 142, 972, 1200);
        Save(b3, g, "promo-3-acao.png");

        // 4. Tema claro
        var b4 = Canvas(1920, 1080, out g);
        Brand(g, 140, 200, 72);
        Text(g, "Bonito no claro", 72, FontStyle.Bold, Color.White, 140, 330, 900);
        GradText(g, "e no escuro.", 72, 140, 420);
        Bullets(g, new[] {
            "Segue o tema do Windows sozinho",
            "Atalhos do seu jeito, com Ctrl, Alt e Shift",
            "Para na hora se você mexer o mouse",
            "Funciona em várias telas e escalas"
        }, 146, 560, 30, 820);
        Window(g, "win-light-settings.png", 1150, 110, 0.98f);
        Save(b4, g, "promo-4-temas.png");

        // 5. Imagem para compartilhar (Open Graph)
        var b5 = Canvas(1200, 630, out g);
        Brand(g, 80, 150, 64);
        Text(g, "O auto clicker que entende", 46, FontStyle.Bold, Color.White, 80, 250, 640);
        GradText(g, "o que você está fazendo.", 46, 80, 308);
        Text(g, "Grátis para Windows  ·  macros  ·  perfis por app", 22, FontStyle.Regular, Color.FromArgb(170, 170, 195), 84, 400, 640);
        Window(g, "win-dark-running.png", 770, 40, 0.62f);
        Save(b5, g, "og-image.png");
    }
}
