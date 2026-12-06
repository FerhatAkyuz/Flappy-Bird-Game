using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace FlappyBird.Core;

/// <summary>Piksel-art bitmap üretimi ve keskin (bulanıksız) çizim yardımcıları.</summary>
internal static class PixelArt
{
    public static Bitmap NewBitmap(int width, int height)
        => new Bitmap(Math.Max(1, width), Math.Max(1, height), PixelFormat.Format32bppPArgb);

    /// <summary>Karakter haritasından bitmap üretir. '.' ve ' ' saydamdır.</summary>
    public static Bitmap Build(string[] rows, IReadOnlyDictionary<char, Color> palette)
    {
        int height = rows.Length;
        int width = 0;
        foreach (var row in rows) width = Math.Max(width, row.Length);

        var bmp = NewBitmap(width, height);
        for (int y = 0; y < height; y++)
        {
            string row = rows[y];
            for (int x = 0; x < row.Length; x++)
            {
                char c = row[x];
                if (c == '.' || c == ' ') continue;
                if (palette.TryGetValue(c, out var color)) bmp.SetPixel(x, y, color);
            }
        }
        return bmp;
    }

    public static Graphics CrispGraphics(Bitmap bmp)
    {
        var g = Graphics.FromImage(bmp);
        Configure(g);
        return g;
    }

    public static void Configure(Graphics g)
    {
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.SmoothingMode = SmoothingMode.None;
        g.CompositingQuality = CompositingQuality.HighSpeed;
        g.CompositingMode = CompositingMode.SourceOver;
    }

    /// <summary>Bitmap'i ölçeklemeden, tam piksel konumuna çizer.</summary>
    public static void Blit(Graphics g, Bitmap bmp, int x, int y)
    {
        g.DrawImage(bmp, new Rectangle(x, y, bmp.Width, bmp.Height),
            0, 0, bmp.Width, bmp.Height, GraphicsUnit.Pixel);
    }

    /// <summary>Bitmap'i tam sayı katıyla büyüterek çizer.</summary>
    public static void BlitScaled(Graphics g, Bitmap bmp, int x, int y, int scale)
    {
        g.DrawImage(bmp, new Rectangle(x, y, bmp.Width * scale, bmp.Height * scale),
            0, 0, bmp.Width, bmp.Height, GraphicsUnit.Pixel);
    }

    /// <summary>Kaynak bitmap'in bir bölgesini ölçeklemeden çizer.</summary>
    public static void BlitRegion(Graphics g, Bitmap bmp, int x, int y, Rectangle source)
    {
        if (source.Width <= 0 || source.Height <= 0) return;
        g.DrawImage(bmp, new Rectangle(x, y, source.Width, source.Height),
            source.X, source.Y, source.Width, source.Height, GraphicsUnit.Pixel);
    }

    private static readonly ImageAttributes SharedAttributes = new();
    private static readonly ColorMatrix SharedMatrix = new();

    /// <summary>Bitmap'i saydamlık (0..1) ile çizer.</summary>
    public static void BlitAlpha(Graphics g, Bitmap bmp, int x, int y, float alpha, int scale = 1)
    {
        if (alpha <= 0.003f) return;
        var dest = new Rectangle(x, y, bmp.Width * scale, bmp.Height * scale);
        if (alpha >= 0.997f)
        {
            g.DrawImage(bmp, dest, 0, 0, bmp.Width, bmp.Height, GraphicsUnit.Pixel);
            return;
        }
        SharedMatrix.Matrix33 = alpha;
        SharedAttributes.SetColorMatrix(SharedMatrix);
        g.DrawImage(bmp, dest, 0, 0, bmp.Width, bmp.Height, GraphicsUnit.Pixel, SharedAttributes);
    }

    public static Bitmap FlipVertical(Bitmap source)
    {
        var copy = (Bitmap)source.Clone();
        copy.RotateFlip(RotateFlipType.RotateNoneFlipY);
        return copy;
    }

    /// <summary>Kenarları yuvarlatılmış (köşe pikselleri kesik) dolu dikdörtgen.</summary>
    public static void FillRoundRect(Graphics g, Color color, int x, int y, int w, int h, int corner)
    {
        var brush = BrushCache.Brush(color);
        if (corner <= 0)
        {
            g.FillRectangle(brush, x, y, w, h);
            return;
        }
        g.FillRectangle(brush, x + corner, y, w - corner * 2, h);
        for (int i = 0; i < corner; i++)
        {
            // Basamaklı köşe: dış satırlar daha kısa.
            int inset = corner - i;
            int rowsFromEdge = i;
            g.FillRectangle(brush, x + rowsFromEdge, y + inset, 1, h - inset * 2);
            g.FillRectangle(brush, x + w - 1 - rowsFromEdge, y + inset, 1, h - inset * 2);
        }
    }

    /// <summary>SmoothingMode.None ile dolu daire (piksel görünümlü).</summary>
    public static void FillCircle(Graphics g, Color color, float cx, float cy, float r)
    {
        var brush = BrushCache.Brush(color);
        int x0 = (int)MathF.Floor(cx - r), x1 = (int)MathF.Ceiling(cx + r);
        int y0 = (int)MathF.Floor(cy - r), y1 = (int)MathF.Ceiling(cy + r);
        float r2 = r * r;
        for (int y = y0; y <= y1; y++)
        {
            float dy = y + 0.5f - cy;
            float span2 = r2 - dy * dy;
            if (span2 < 0) continue;
            float span = MathF.Sqrt(span2);
            int sx = (int)MathF.Round(cx - span);
            int ex = (int)MathF.Round(cx + span);
            if (ex > sx) g.FillRectangle(brush, sx, y, ex - sx, 1);
        }
    }
}

/// <summary>Fırça önbelleği: her karede yeni SolidBrush oluşturmamak için.</summary>
internal static class BrushCache
{
    private static readonly Dictionary<int, SolidBrush> Brushes = new();

    public static SolidBrush Brush(Color color)
    {
        int key = color.ToArgb();
        if (!Brushes.TryGetValue(key, out var brush))
        {
            brush = new SolidBrush(color);
            Brushes[key] = brush;
        }
        return brush;
    }

    /// <summary>Saydamlığı 32 seviyeye yuvarlayarak önbelleği küçük tutar.</summary>
    public static SolidBrush Brush(Color color, float alpha)
    {
        int level = (int)MathF.Round(Math.Clamp(alpha, 0f, 1f) * 32f);
        int a = Math.Min(255, level * 8);
        return Brush(Color.FromArgb(a * color.A / 255, color.R, color.G, color.B));
    }
}
