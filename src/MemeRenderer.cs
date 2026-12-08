using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace MemeText;

/// <summary>Renders outlined, shadowed text into a straight-alpha BGRA buffer
/// the size of the target area. Independent of Paint.NET so it can be tested alone.</summary>
public static class MemeRenderer
{
    /// <returns>width*height BGRA pixels (straight alpha), or null if there is nothing to draw.</returns>
    public static uint[]? Render(MemeSettings s, int width, int height)
    {
        string text = (s.AllCaps ? s.Text.ToUpperInvariant() : s.Text).Replace("\r\n", "\n");
        if (string.IsNullOrWhiteSpace(text) || width <= 0 || height <= 0) return null;

        using FontFamily family = ResolveFamily(s.FontFamily);
        FontStyle style = s.Bold && family.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold
                        : family.IsStyleAvailable(FontStyle.Regular) ? FontStyle.Regular
                        : family.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Italic;

        using GraphicsPath path = new();
        using StringFormat sf = new(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Near,
        };
        float wrap = Math.Max(1f, width * s.WrapWidthPercent / 100f);
        path.AddString(text, family, (int)style, s.FontSize, new RectangleF(0, 0, wrap, 1_000_000f), sf);

        RectangleF ink = path.GetBounds();
        if (ink.Width <= 0 || ink.Height <= 0) return null;

        // Centre of the text block goes to the chosen position inside the area.
        float cx = (float)(width / 2.0 * (1 + s.PositionX));
        float cy = (float)(height / 2.0 * (1 + s.PositionY));
        using (Matrix m = new())
        {
            m.Translate(cx - (wrap / 2f), cy - (ink.Top + ink.Height / 2f));
            path.Transform(m);
        }

        float outline = (float)(s.FontSize * s.EffectiveOutlinePercent / 100.0);
        uint[] result = new uint[width * height];

        // 1. Shadow: silhouette of text + outline, offset, blurred, tinted.
        if (s.Shadow && s.ShadowOpacity > 0)
        {
            double rad = s.ShadowAngle * Math.PI / 180.0;
            float dx = (float)(s.ShadowDistance * Math.Cos(rad));
            float dy = (float)(-s.ShadowDistance * Math.Sin(rad)); // screen Y grows downward
            using GraphicsPath sp = (GraphicsPath)path.Clone();
            using (Matrix m = new()) { m.Translate(dx, dy); sp.Transform(m); }

            float[] alpha = RasterizeAlpha(sp, outline, width, height);
            if (s.ShadowBlur > 0) BoxBlur(alpha, width, height, s.ShadowBlur);
            uint rgb = (uint)s.ShadowColor & 0xFFFFFF;
            float op = s.ShadowOpacity / 100f;
            for (int i = 0; i < result.Length; i++)
            {
                int a = (int)(alpha[i] * op * 255f + 0.5f);
                if (a > 0) result[i] = ((uint)Math.Min(a, 255) << 24) | rgb;
            }
        }

        // 2. Outline + fill, composited over the shadow by GDI+.
        using Bitmap bmp = new(width, height, PixelFormat.Format32bppArgb);
        BitmapData bd = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        CopyIn(result, bd, width, height);
        bmp.UnlockBits(bd);

        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            if (outline > 0)
            {
                using Pen pen = new(FromRgb(s.OutlineColor), outline * 2f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawPath(pen, path);
            }
            using SolidBrush brush = new(FromRgb(s.TextColor));
            g.FillPath(brush, path);
        }

        bd = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        CopyOut(bd, result, width, height);
        bmp.UnlockBits(bd);
        return result;
    }

    static FontFamily ResolveFamily(string name)
    {
        try { return new FontFamily(name); }
        catch (ArgumentException) { return new FontFamily(System.Drawing.Text.GenericFontFamilies.SansSerif); }
    }

    static Color FromRgb(int rgb) => Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);

    static float[] RasterizeAlpha(GraphicsPath p, float outline, int w, int h)
    {
        using Bitmap bmp = new(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (outline > 0)
            {
                using Pen pen = new(Color.White, outline * 2f) { LineJoin = LineJoin.Round };
                g.DrawPath(pen, p);
            }
            g.FillPath(Brushes.White, p);
        }
        uint[] px = new uint[w * h];
        BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        CopyOut(bd, px, w, h);
        bmp.UnlockBits(bd);
        float[] a = new float[w * h];
        for (int i = 0; i < a.Length; i++) a[i] = (px[i] >> 24) / 255f;
        return a;
    }

    /// <summary>Three box-blur passes each way, roughly Gaussian.</summary>
    static void BoxBlur(float[] a, int w, int h, int radius)
    {
        int r = Math.Max(1, (int)Math.Round(radius / 1.7));
        float[] tmp = new float[Math.Max(w, h)];
        for (int pass = 0; pass < 3; pass++)
        {
            for (int y = 0; y < h; y++) Blur1D(a, y * w, 1, w, r, tmp);
            for (int x = 0; x < w; x++) Blur1D(a, x, w, h, r, tmp);
        }
    }

    static void Blur1D(float[] a, int start, int stride, int n, int r, float[] tmp)
    {
        for (int i = 0; i < n; i++) tmp[i] = a[start + i * stride];
        float sum = 0;
        for (int i = 0; i <= r && i < n; i++) sum += tmp[i];
        for (int i = 0; i < n; i++)
        {
            a[start + i * stride] = sum / (2 * r + 1);
            int add = i + r + 1, rem = i - r;
            if (add < n) sum += tmp[add];
            if (rem >= 0) sum -= tmp[rem];
        }
    }

    static void CopyIn(uint[] src, BitmapData bd, int w, int h)
    {
        int[] row = new int[w];
        for (int y = 0; y < h; y++)
        {
            Buffer.BlockCopy(src, y * w * 4, row, 0, w * 4);
            Marshal.Copy(row, 0, bd.Scan0 + y * bd.Stride, w);
        }
    }

    static void CopyOut(BitmapData bd, uint[] dst, int w, int h)
    {
        int[] row = new int[w];
        for (int y = 0; y < h; y++)
        {
            Marshal.Copy(bd.Scan0 + y * bd.Stride, row, 0, w);
            Buffer.BlockCopy(row, 0, dst, y * w * 4, w * 4);
        }
    }
}
