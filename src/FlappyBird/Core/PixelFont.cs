using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace FlappyBird.Core;

/// <summary>Metin çizim stili: ölçek, dolgu gradyanı, iki katmanlı kontur ve gölge.</summary>
internal readonly struct TextStyle
{
    public readonly int Scale;
    public readonly Color Fill;
    public readonly Color FillBottom;
    public readonly Color Outline;
    public readonly int OutlineWidth;
    public readonly Color Outline2;
    public readonly int Outline2Width;
    public readonly Color Shadow;
    public readonly int ShadowOffset;

    public TextStyle(int scale, Color fill, Color fillBottom, Color outline, int outlineWidth,
        Color outline2, int outline2Width, Color shadow, int shadowOffset)
    {
        Scale = Math.Max(1, scale);
        Fill = fill;
        FillBottom = fillBottom;
        Outline = outline;
        OutlineWidth = Math.Max(0, outlineWidth);
        Outline2 = outline2;
        Outline2Width = Math.Max(0, outline2Width);
        Shadow = shadow;
        ShadowOffset = Math.Max(0, shadowOffset);
    }

    public static TextStyle Plain(int scale, Color fill)
        => new(scale, fill, fill, Color.Empty, 0, Color.Empty, 0, Color.Empty, 0);

    public static TextStyle Outlined(int scale, Color fill, Color outline, int outlineWidth = 1, int shadow = 0)
        => new(scale, fill, fill, outline, outlineWidth, Color.Empty, 0, outline, shadow);

    public string Key => string.Concat(
        Scale.ToString(), "|", Fill.ToArgb().ToString(), "|", FillBottom.ToArgb().ToString(), "|",
        Outline.ToArgb().ToString(), "|", OutlineWidth.ToString(), "|",
        Outline2.ToArgb().ToString(), "|", Outline2Width.ToString(), "|",
        Shadow.ToArgb().ToString(), "|", ShadowOffset.ToString());
}

/// <summary>5x7 piksel yazı tipi. Render sonuçları önbelleğe alınır.</summary>
internal static class PixelFont
{
    public const int GlyphHeight = 7;
    private const int LetterSpacing = 1;

    private static readonly Dictionary<string, Bitmap> Cache = new();

    private static readonly Dictionary<char, string[]> Glyphs = new()
    {
        ['A'] = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
        ['B'] = new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." },
        ['C'] = new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." },
        ['D'] = new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." },
        ['E'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
        ['F'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." },
        ['G'] = new[] { ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####" },
        ['H'] = new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
        ['I'] = new[] { "###", ".#.", ".#.", ".#.", ".#.", ".#.", "###" },
        ['J'] = new[] { "..###", "...#.", "...#.", "...#.", "#..#.", "#..#.", ".##.." },
        ['K'] = new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
        ['L'] = new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
        ['M'] = new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" },
        ['N'] = new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" },
        ['O'] = new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
        ['P'] = new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." },
        ['Q'] = new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" },
        ['R'] = new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
        ['S'] = new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." },
        ['T'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
        ['U'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
        ['V'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." },
        ['W'] = new[] { "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#" },
        ['X'] = new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" },
        ['Y'] = new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." },
        ['Z'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" },
        ['0'] = new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." },
        ['1'] = new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
        ['2'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" },
        ['3'] = new[] { "#####", "...#.", "..#..", "...#.", "....#", "#...#", ".###." },
        ['4'] = new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
        ['5'] = new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
        ['6'] = new[] { "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###." },
        ['7'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
        ['8'] = new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
        ['9'] = new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." },
        [' '] = new[] { "...", "...", "...", "...", "...", "...", "..." },
        [':'] = new[] { ".", "#", "#", ".", "#", "#", "." },
        ['!'] = new[] { "#", "#", "#", "#", "#", ".", "#" },
        ['.'] = new[] { ".", ".", ".", ".", ".", ".", "#" },
        [','] = new[] { "..", "..", "..", "..", "..", ".#", "#." },
        ['\''] = new[] { "#", "#", ".", ".", ".", ".", "." },
        ['-'] = new[] { "...", "...", "...", "###", "...", "...", "..." },
        ['+'] = new[] { ".....", "..#..", "..#..", "#####", "..#..", "..#..", "....." },
        ['/'] = new[] { "....#", "...#.", "...#.", "..#..", ".#...", ".#...", "#...." },
        ['?'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." },
        ['('] = new[] { ".#", "#.", "#.", "#.", "#.", "#.", ".#" },
        [')'] = new[] { "#.", ".#", ".#", ".#", ".#", ".#", "#." },
        ['x'] = new[] { ".....", ".....", "#...#", ".#.#.", "..#..", ".#.#.", "#...#" },
    };

    /// <summary>Türkçe karakterleri ve küçük harfleri yazı tipinin desteklediği biçime çevirir.</summary>
    public static string Normalize(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char raw in text)
        {
            char c = raw switch
            {
                'ı' or 'i' or 'İ' => 'I',
                'ş' or 'Ş' => 'S',
                'ğ' or 'Ğ' => 'G',
                'ü' or 'Ü' => 'U',
                'ö' or 'Ö' => 'O',
                'ç' or 'Ç' => 'C',
                '×' => 'x',
                _ => raw == 'x' ? 'x' : char.ToUpperInvariant(raw),
            };
            sb.Append(Glyphs.ContainsKey(c) ? c : '?');
        }
        return sb.ToString();
    }

    /// <summary>1x ölçekte metin genişliği (piksel).</summary>
    public static int MeasureWidth(string normalized)
    {
        int width = 0;
        for (int i = 0; i < normalized.Length; i++)
        {
            width += Glyphs[normalized[i]][0].Length;
            if (i < normalized.Length - 1) width += LetterSpacing;
        }
        return width;
    }

    public static Bitmap Render(string text, TextStyle style)
    {
        string key = text + "\u0001" + style.Key;
        if (Cache.TryGetValue(key, out var cached)) return cached;
        var bmp = RenderUncached(Normalize(text), style);
        Cache[key] = bmp;
        return bmp;
    }

    private static Bitmap RenderUncached(string t, TextStyle style)
    {
        int s = style.Scale;
        int w1 = Math.Max(1, MeasureWidth(t));
        int h1 = GlyphHeight;
        int ow1 = style.Outline.A > 0 ? style.OutlineWidth : 0;
        int ow2 = style.Outline2.A > 0 ? style.Outline2Width : 0;
        int pad = ow1 + ow2;
        int sh = style.Shadow.A > 0 ? style.ShadowOffset : 0;

        int width = w1 * s + pad * 2;
        int height = h1 * s + pad * 2 + sh;

        // 1) Ölçeklenmiş glif maskesi + her pikselin glif satırı (gradyan için).
        var mask = new bool[width, height];
        var rowOf = new int[width, height];
        int cursor = 0;
        foreach (char c in t)
        {
            var glyph = Glyphs[c];
            int gw = glyph[0].Length;
            for (int gy = 0; gy < h1; gy++)
            {
                for (int gx = 0; gx < gw; gx++)
                {
                    if (glyph[gy][gx] != '#') continue;
                    for (int yy = 0; yy < s; yy++)
                    for (int xx = 0; xx < s; xx++)
                    {
                        int px = pad + (cursor + gx) * s + xx;
                        int py = pad + gy * s + yy;
                        mask[px, py] = true;
                        rowOf[px, py] = gy;
                    }
                }
            }
            cursor += gw + LetterSpacing;
        }

        // 2) Köşeleri hafif kırpılmış Chebyshev uzaklığı (kontur için).
        var dist = new int[width, height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (mask[x, y]) { dist[x, y] = 0; continue; }
            int best = int.MaxValue;
            for (int dy = -pad; dy <= pad; dy++)
            {
                int ny = y + dy;
                if (ny < 0 || ny >= height) continue;
                for (int dx = -pad; dx <= pad; dx++)
                {
                    int nx = x + dx;
                    if (nx < 0 || nx >= width || !mask[nx, ny]) continue;
                    int adx = Math.Abs(dx), ady = Math.Abs(dy);
                    int d = Math.Max(adx, ady);
                    if (adx == ady && d >= 2) d += 1;
                    if (d < best) best = d;
                }
            }
            dist[x, y] = best;
        }

        // 3) Renkler: gölge -> dış kontur -> iç kontur -> dolgu.
        var bmp = PixelArt.NewBitmap(width, height);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int d = dist[x, y];
            Color color = Color.Empty;
            if (d == 0)
            {
                float t01 = h1 <= 1 ? 0f : rowOf[x, y] / (float)(h1 - 1);
                color = Palette.Lerp(style.Fill, style.FillBottom, t01);
            }
            else if (d <= ow1)
            {
                color = style.Outline;
            }
            else if (d <= pad)
            {
                color = style.Outline2;
            }
            else if (sh > 0 && y - sh >= 0 && dist[x, y - sh] <= pad)
            {
                color = style.Shadow;
            }
            if (color.A > 0) bmp.SetPixel(x, y, color);
        }
        return bmp;
    }
}
