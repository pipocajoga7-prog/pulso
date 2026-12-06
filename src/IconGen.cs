// Gera o ícone do Pulso (vetorial) em PNG e ICO.
// Uso: IconGen.exe <pasta-de-saida>
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

class IconGen
{
    static readonly Color Violet = Color.FromArgb(124, 92, 255);
    static readonly Color Indigo = Color.FromArgb(79, 124, 255);
    static readonly Color Cyan = Color.FromArgb(34, 211, 238);

    static GraphicsPath RoundRect(RectangleF r, float rad)
    {
        var p = new GraphicsPath();
        float d = rad * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static Bitmap Render(int s, bool tile)
    {
        var bmp = new Bitmap(s, s, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Color.Transparent);

            float pad = tile ? s * 0.03f : 0;
            float w = s - 2 * pad;
            var rc = new RectangleF(pad, pad, w, w);

            if (tile)
            {
                using (var path = RoundRect(rc, w * 0.25f))
                {
                    using (var br = new LinearGradientBrush(new PointF(rc.Left, rc.Top), new PointF(rc.Right, rc.Bottom), Violet, Cyan))
                    {
                        var blend = new ColorBlend();
                        blend.Colors = new[] { Violet, Indigo, Cyan };
                        blend.Positions = new[] { 0f, 0.5f, 1f };
                        br.InterpolationColors = blend;
                        g.FillPath(br, path);
                    }
                    g.SetClip(path);
                    using (var hl = new LinearGradientBrush(new RectangleF(rc.X, rc.Y, rc.Width, rc.Height * 0.55f + 1), Color.FromArgb(55, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                        g.FillRectangle(hl, rc.X, rc.Y, rc.Width, rc.Height * 0.55f);
                    g.ResetClip();
                }
            }

            // Ponto do clique (ponta do cursor) e ondas do "pulso"
            float cx = pad + w * 0.40f, cy = pad + w * 0.38f;
            bool small = s <= 24;
            float[] radii = small ? new[] { w * 0.25f } : new[] { w * 0.17f, w * 0.29f };
            int[] alphas = small ? new[] { 150 } : new[] { 210, 105 };
            float pw = Math.Max(1.2f, w * (small ? 0.06f : 0.038f));
            for (int i = 0; i < radii.Length; i++)
            {
                using (var pen = new Pen(Color.FromArgb(alphas[i], 255, 255, 255), pw))
                    g.DrawArc(pen, cx - radii[i], cy - radii[i], radii[i] * 2, radii[i] * 2, 120, 240);
            }

            // Cursor (seta)
            float u = w / (small ? 30f : 34f);
            PointF[] arrow = {
                new PointF(0, 0), new PointF(0, 16.5f), new PointF(4.3f, 12.6f), new PointF(7.1f, 18.8f),
                new PointF(9.8f, 17.6f), new PointF(7.0f, 11.5f), new PointF(12.6f, 11.5f)
            };
            var shadow = new PointF[arrow.Length];
            var pts = new PointF[arrow.Length];
            for (int i = 0; i < arrow.Length; i++)
            {
                pts[i] = new PointF(cx + arrow[i].X * u, cy + arrow[i].Y * u);
                shadow[i] = new PointF(pts[i].X + w * 0.018f, pts[i].Y + w * 0.03f);
            }
            using (var sb = new SolidBrush(Color.FromArgb(small ? 60 : 75, 20, 10, 60)))
                g.FillPolygon(sb, shadow);
            g.FillPolygon(Brushes.White, pts);
            if (!small)
                using (var op = new Pen(Color.FromArgb(70, 40, 20, 110), Math.Max(1f, w * 0.01f)) { LineJoin = LineJoin.Round })
                    g.DrawPolygon(op, pts);
        }
        return bmp;
    }

    static byte[] Png(Bitmap b)
    {
        using (var ms = new MemoryStream()) { b.Save(ms, ImageFormat.Png); return ms.ToArray(); }
    }

    // Entrada de ícone clássica (BITMAPINFOHEADER + BGRA de baixo para cima + máscara AND)
    static byte[] Dib(Bitmap b)
    {
        int s = b.Width;
        using (var ms = new MemoryStream())
        using (var w = new BinaryWriter(ms))
        {
            int maskStride = ((s + 31) / 32) * 4;
            w.Write(40); w.Write(s); w.Write(s * 2); w.Write((short)1); w.Write((short)32);
            w.Write(0); w.Write(s * s * 4 + maskStride * s); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
            for (int y = s - 1; y >= 0; y--)
                for (int x = 0; x < s; x++)
                {
                    Color c = b.GetPixel(x, y);
                    w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A);
                }
            for (int y = s - 1; y >= 0; y--)
            {
                var row = new byte[maskStride];
                for (int x = 0; x < s; x++)
                    if (b.GetPixel(x, y).A == 0) row[x / 8] |= (byte)(0x80 >> (x % 8));
                w.Write(row);
            }
            return ms.ToArray();
        }
    }

    static void Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : ".";
        Directory.CreateDirectory(outDir);

        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
        var pngs = new List<byte[]>();
        foreach (int s in sizes) using (var b = Render(s, true)) pngs.Add(s >= 256 ? Png(b) : Dib(b));

        using (var fs = new FileStream(Path.Combine(outDir, "pulso.ico"), FileMode.Create))
        using (var w = new BinaryWriter(fs))
        {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)(sizes[i] >= 256 ? 0 : sizes[i]));
                w.Write((byte)0); w.Write((byte)0);
                w.Write((short)1); w.Write((short)32);
                w.Write(pngs[i].Length); w.Write(offset);
                offset += pngs[i].Length;
            }
            foreach (var p in pngs) w.Write(p);
        }

        using (var b = Render(256, true)) b.Save(Path.Combine(outDir, "logo.png"), ImageFormat.Png);
        using (var b = Render(1024, true)) b.Save(Path.Combine(outDir, "logo-1024.png"), ImageFormat.Png);
        Console.WriteLine("ok");
    }
}
