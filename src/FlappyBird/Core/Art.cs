using System;
using System.Collections.Generic;
using System.Drawing;

namespace FlappyBird.Core;

internal enum Medal { None = 0, Bronze = 1, Silver = 2, Gold = 3, Platinum = 4 }

/// <summary>
/// Tüm grafikler kodla, başlangıçta bir kez üretilir: harici resim dosyası gerekmez.
/// </summary>
internal sealed class Art
{
    public const int WorldWidth = 288;
    public const int GroundY = 400;
    public const int GroundHeight = 112;
    public const int GroundTile = 24;
    public const int PipeWidth = 52;
    public const int PipeBodyWidth = 48;
    public const int PipeCapHeight = 24;

    public static readonly string[] SkinNames = { "YELLOW", "BLUE", "RED" };

    /// <summary>[skin][frame] — frame: 0 yukarı, 1 orta, 2 aşağı kanat.</summary>
    public Bitmap[][] Birds { get; }
    public Color[][] BirdColors { get; }

    public Bitmap PipeBody { get; }
    public Bitmap PipeCapBottom { get; }
    public Bitmap PipeCapTop { get; }

    public Bitmap Ground { get; }

    public ThemeArt Day { get; }
    public ThemeArt Night { get; }

    public Bitmap[] Medals { get; }
    public Bitmap Panel { get; }
    public Bitmap NewBadge { get; }
    public Bitmap[] Sparkle { get; }
    public Bitmap PauseIcon { get; }
    public Bitmap TapArrow { get; }
    public Bitmap SoundOn { get; }
    public Bitmap SoundOff { get; }

    private readonly Dictionary<string, Bitmap> _buttons = new();

    public Art()
    {
        var skins = new[]
        {
            new[] { Color.FromArgb(253, 233, 106), Color.FromArgb(247, 184, 41), Color.FromArgb(241, 129, 26) },
            new[] { Color.FromArgb(190, 236, 250), Color.FromArgb(82, 183, 232), Color.FromArgb(38, 116, 186) },
            new[] { Color.FromArgb(253, 176, 146), Color.FromArgb(232, 82, 52), Color.FromArgb(176, 40, 32) },
        };
        BirdColors = skins;
        Birds = new Bitmap[skins.Length][];
        for (int i = 0; i < skins.Length; i++)
        {
            var pal = new Dictionary<char, Color>
            {
                ['K'] = Palette.Outline,
                ['W'] = Palette.White,
                ['L'] = skins[i][0],
                ['Y'] = skins[i][1],
                ['O'] = skins[i][2],
                ['R'] = Color.FromArgb(250, 100, 40),
            };
            Birds[i] = new[]
            {
                PixelArt.Build(SpriteData.BirdUp, pal),
                PixelArt.Build(SpriteData.BirdMid, pal),
                PixelArt.Build(SpriteData.BirdDown, pal),
            };
        }

        PipeBody = BuildPipeBody();
        PipeCapBottom = BuildPipeCap();
        PipeCapTop = PixelArt.FlipVertical(PipeCapBottom);
        Ground = BuildGround();

        Day = BuildTheme(night: false);
        Night = BuildTheme(night: true);

        Medals = new[]
        {
            BuildMedal(Color.FromArgb(214, 134, 64), Color.FromArgb(244, 184, 122), Color.FromArgb(150, 82, 36)),
            BuildMedal(Color.FromArgb(196, 200, 210), Color.FromArgb(246, 248, 252), Color.FromArgb(128, 132, 146)),
            BuildMedal(Color.FromArgb(244, 194, 44), Color.FromArgb(255, 238, 136), Color.FromArgb(182, 120, 18)),
            BuildMedal(Color.FromArgb(214, 238, 246), Color.FromArgb(255, 255, 255), Color.FromArgb(128, 170, 186)),
        };

        Panel = BuildPanel();
        NewBadge = BuildBadge("NEW", Palette.Red);

        var white = new Dictionary<char, Color> { ['W'] = Color.White };
        Sparkle = new Bitmap[SpriteData.Sparkle.Length];
        for (int i = 0; i < Sparkle.Length; i++) Sparkle[i] = PixelArt.Build(SpriteData.Sparkle[i], white);

        var ui = new Dictionary<char, Color>
        {
            ['K'] = Palette.Outline,
            ['W'] = Palette.White,
            ['O'] = Palette.Orange,
        };
        PauseIcon = PixelArt.Build(SpriteData.PauseIcon, ui);
        TapArrow = PixelArt.Build(SpriteData.TapArrow, ui);
        SoundOn = PixelArt.Build(SpriteData.SoundOn, ui);
        SoundOff = PixelArt.Build(SpriteData.SoundOff, ui);
    }

    public Bitmap MedalBitmap(Medal medal) => Medals[(int)medal - 1];

    // ------------------------------------------------------------------ borular

    private static Color PipeColumn(int x, int width)
    {
        if (x == 0 || x == width - 1) return Palette.Outline;
        float f = (x - 1) / (float)(width - 3);
        if (f < 0.05f) return Palette.Grass;
        if (f < 0.11f) return Palette.GrassLight;
        if (f < 0.22f) return Palette.Highlight;
        if (f < 0.46f) return Palette.GrassLight;
        if (f < 0.74f) return Palette.Grass;
        if (f < 0.81f) return Palette.GrassLight;
        if (f < 0.92f) return Palette.Grass;
        return Palette.GrassDark;
    }

    private static Bitmap BuildPipeBody()
    {
        var bmp = PixelArt.NewBitmap(PipeBodyWidth, 600);
        using var g = PixelArt.CrispGraphics(bmp);
        for (int x = 0; x < PipeBodyWidth; x++)
            g.FillRectangle(BrushCache.Brush(PipeColumn(x, PipeBodyWidth)), x, 0, 1, bmp.Height);
        return bmp;
    }

    private static Bitmap BuildPipeCap()
    {
        var bmp = PixelArt.NewBitmap(PipeWidth, PipeCapHeight);
        using var g = PixelArt.CrispGraphics(bmp);
        for (int x = 0; x < PipeWidth; x++)
            g.FillRectangle(BrushCache.Brush(PipeColumn(x, PipeWidth)), x, 0, 1, PipeCapHeight);
        // Üst/alt kontur ve başlığın altına düşen gölge.
        g.FillRectangle(BrushCache.Brush(Palette.Outline), 0, 0, PipeWidth, 1);
        g.FillRectangle(BrushCache.Brush(Palette.Outline), 0, PipeCapHeight - 1, PipeWidth, 1);
        g.FillRectangle(BrushCache.Brush(Palette.Highlight), 1, 1, PipeWidth - 2, 1);
        g.FillRectangle(BrushCache.Brush(Palette.GrassDark), 1, PipeCapHeight - 3, PipeWidth - 2, 2);
        return bmp;
    }

    // ------------------------------------------------------------------ zemin

    private static Bitmap BuildGround()
    {
        int width = WorldWidth + GroundTile * 2;
        var bmp = PixelArt.NewBitmap(width, GroundHeight);
        using var g = PixelArt.CrispGraphics(bmp);

        g.FillRectangle(BrushCache.Brush(Palette.Sand), 0, 0, width, GroundHeight);
        g.FillRectangle(BrushCache.Brush(Palette.Outline), 0, 0, width, 1);
        g.FillRectangle(BrushCache.Brush(Palette.Highlight), 0, 1, width, 1);

        // Çapraz çizgili çim bandı (12 piksel periyot, 24'lük döşemeye tam oturur).
        for (int y = 2; y < 12; y++)
        for (int x = 0; x < width; x++)
        {
            bool light = ((x + y) % 12) < 6;
            g.FillRectangle(BrushCache.Brush(light ? Palette.GrassLight : Palette.Grass), x, y, 1, 1);
        }
        g.FillRectangle(BrushCache.Brush(Palette.GrassDark), 0, 12, width, 1);
        g.FillRectangle(BrushCache.Brush(Palette.SandEdge), 0, 13, width, 2);
        g.FillRectangle(BrushCache.Brush(Palette.Shade(Palette.Sand, 1.04f)), 0, 15, width, 1);

        // Kum dokusu: 24 piksellik desen tekrarlanır ki kaydırma dikişsiz olsun.
        var rng = new Random(7);
        var dots = new List<Point>();
        for (int i = 0; i < 14; i++) dots.Add(new Point(rng.Next(GroundTile), rng.Next(20, GroundHeight - 2)));
        for (int tx = 0; tx < width; tx += GroundTile)
            foreach (var d in dots)
                if (tx + d.X < width) g.FillRectangle(BrushCache.Brush(Palette.SandDark), tx + d.X, d.Y, 1, 1);
        return bmp;
    }

    // ------------------------------------------------------------------ arka plan

    public sealed class ThemeArt
    {
        public required Bitmap Sky { get; init; }
        public required Bitmap Clouds { get; init; }
        public required int CloudsY { get; init; }
        public required Bitmap City { get; init; }
        public required int CityY { get; init; }
        public required Bitmap Bushes { get; init; }
        public required int BushesY { get; init; }
        public required bool IsNight { get; init; }
        public required Point[] Stars { get; init; }
    }

    private static ThemeArt BuildTheme(bool night)
    {
        var rng = new Random(night ? 1337 : 2024);

        // Gökyüzü gradyanı (yatay bantlar halinde: piksel-art hissi).
        var sky = PixelArt.NewBitmap(WorldWidth, GroundY);
        using (var g = PixelArt.CrispGraphics(sky))
        {
            Color top = night ? Palette.SkyNight : Palette.SkyDay;
            Color bottom = night ? Palette.SkyNightHorizon : Palette.SkyDayHorizon;
            const int bands = 10;
            for (int i = 0; i < bands; i++)
            {
                float t = i / (float)(bands - 1);
                // Gündüz gökyüzü üstte sabit, ufka yakın açılır.
                float curve = night ? t : MathF.Pow(t, 3f);
                int y0 = i * GroundY / bands;
                int y1 = (i + 1) * GroundY / bands;
                g.FillRectangle(BrushCache.Brush(Palette.Lerp(top, bottom, curve)), 0, y0, WorldWidth, y1 - y0);
            }
            if (night) DrawMoon(g, 220, 62);
        }

        // Bulut kümesi (ufukta, kenarları dikişsiz).
        const int cloudsH = 120;
        var clouds = PixelArt.NewBitmap(WorldWidth, cloudsH);
        using (var g = PixelArt.CrispGraphics(clouds))
        {
            Color cloud = night ? Color.FromArgb(33, 98, 122) : Color.FromArgb(233, 252, 217);
            Color cloudShade = night ? Color.FromArgb(26, 84, 106) : Color.FromArgb(214, 242, 200);
            int baseline = 52;
            g.FillRectangle(BrushCache.Brush(cloud), 0, baseline, WorldWidth, cloudsH - baseline);
            int x = 0;
            while (x < WorldWidth)
            {
                float r = rng.Next(9, 20);
                float cy = baseline + rng.Next(0, 8);
                foreach (int off in new[] { -WorldWidth, 0, WorldWidth })
                    PixelArt.FillCircle(g, cloud, x + off, cy, r);
                x += (int)(r * 1.2f);
            }
            g.FillRectangle(BrushCache.Brush(cloudShade), 0, cloudsH - 30, WorldWidth, 30);
        }

        // Şehir silueti.
        const int cityH = 80;
        var city = PixelArt.NewBitmap(WorldWidth, cityH);
        using (var g = PixelArt.CrispGraphics(city))
        {
            Color wall = night ? Color.FromArgb(18, 62, 82) : Color.FromArgb(170, 222, 166);
            Color edge = night ? Color.FromArgb(12, 44, 60) : Color.FromArgb(138, 198, 140);
            Color windowOff = night ? Color.FromArgb(26, 80, 100) : Color.FromArgb(206, 240, 200);
            Color windowOn = Color.FromArgb(250, 222, 112);
            int x = 0;
            while (x < WorldWidth)
            {
                int w = rng.Next(14, 30);
                int h = rng.Next(26, 66);
                if (x + w > WorldWidth) w = WorldWidth - x;
                int top = cityH - h;
                g.FillRectangle(BrushCache.Brush(edge), x, top, w, h);
                g.FillRectangle(BrushCache.Brush(wall), x + 1, top + 1, Math.Max(0, w - 2), h - 1);
                for (int wy = top + 4; wy < cityH - 4; wy += 5)
                for (int wx = x + 3; wx < x + w - 3; wx += 4)
                {
                    bool lit = night && rng.NextDouble() < 0.35;
                    g.FillRectangle(BrushCache.Brush(lit ? windowOn : windowOff), wx, wy, 2, 2);
                }
                x += w + rng.Next(0, 3);
            }
        }

        // Çalılar.
        const int bushesH = 34;
        var bushes = PixelArt.NewBitmap(WorldWidth, bushesH);
        using (var g = PixelArt.CrispGraphics(bushes))
        {
            Color outline = night ? Color.FromArgb(18, 80, 52) : Color.FromArgb(72, 178, 88);
            Color fill = night ? Color.FromArgb(30, 112, 72) : Color.FromArgb(94, 226, 112);
            Color shine = night ? Color.FromArgb(40, 134, 86) : Color.FromArgb(136, 240, 146);
            var bumps = new List<(int x, int r)>();
            int x = 0;
            while (x < WorldWidth)
            {
                int r = rng.Next(8, 14);
                bumps.Add((x, r));
                x += r + rng.Next(2, 8);
            }
            foreach (int off in new[] { -WorldWidth, 0, WorldWidth })
                foreach (var b in bumps) PixelArt.FillCircle(g, outline, b.x + off, bushesH - 6, b.r + 1);
            foreach (int off in new[] { -WorldWidth, 0, WorldWidth })
                foreach (var b in bumps) PixelArt.FillCircle(g, fill, b.x + off, bushesH - 6, b.r);
            foreach (int off in new[] { -WorldWidth, 0, WorldWidth })
                foreach (var b in bumps) PixelArt.FillCircle(g, shine, b.x + off - b.r / 3f, bushesH - 6 - b.r / 2f, b.r / 3f);
            g.FillRectangle(BrushCache.Brush(fill), 0, bushesH - 6, WorldWidth, 6);
        }

        var stars = new Point[night ? 70 : 0];
        for (int i = 0; i < stars.Length; i++) stars[i] = new Point(rng.Next(WorldWidth), rng.Next(4, 280));

        return new ThemeArt
        {
            Sky = sky,
            Clouds = clouds,
            CloudsY = GroundY - cloudsH + 6,
            City = city,
            CityY = GroundY - cityH,
            Bushes = bushes,
            BushesY = GroundY - bushesH + 4,
            IsNight = night,
            Stars = stars,
        };
    }

    private static void DrawMoon(Graphics g, int cx, int cy)
    {
        PixelArt.FillCircle(g, Color.FromArgb(60, 255, 250, 220), cx, cy, 20);
        PixelArt.FillCircle(g, Color.FromArgb(244, 240, 214), cx, cy, 13);
        PixelArt.FillCircle(g, Color.FromArgb(222, 216, 186), cx - 4, cy - 3, 3);
        PixelArt.FillCircle(g, Color.FromArgb(222, 216, 186), cx + 5, cy + 4, 2);
        PixelArt.FillCircle(g, Color.FromArgb(222, 216, 186), cx + 2, cy - 7, 1.5f);
    }

    // ------------------------------------------------------------------ arayüz

    private static Bitmap BuildMedal(Color baseColor, Color light, Color dark)
    {
        const int size = 24;
        var bmp = PixelArt.NewBitmap(size, size);
        using var g = PixelArt.CrispGraphics(bmp);
        float c = size / 2f;
        PixelArt.FillCircle(g, Palette.Outline, c, c, 12f);
        PixelArt.FillCircle(g, dark, c, c, 11f);
        PixelArt.FillCircle(g, baseColor, c, c, 9.5f);
        PixelArt.FillCircle(g, light, c - 3f, c - 3f, 4f);
        PixelArt.FillCircle(g, baseColor, c, c, 6.5f);

        // Ortada kabartma yıldız.
        var star = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            float angle = -MathF.PI / 2f + i * MathF.PI / 5f;
            float r = i % 2 == 0 ? 6f : 2.6f;
            star[i] = new PointF(c + MathF.Cos(angle) * r, c + 0.5f + MathF.Sin(angle) * r);
        }
        g.FillPolygon(BrushCache.Brush(dark), Array.ConvertAll(star, p => new PointF(p.X, p.Y + 1)));
        g.FillPolygon(BrushCache.Brush(light), star);
        g.FillRectangle(BrushCache.Brush(Color.White), 6, 6, 1, 1);
        g.FillRectangle(BrushCache.Brush(Color.White), 7, 5, 1, 1);
        return bmp;
    }

    private static Bitmap BuildPanel()
    {
        const int w = 226, h = 114;
        var bmp = PixelArt.NewBitmap(w, h);
        using var g = PixelArt.CrispGraphics(bmp);
        PixelArt.FillRoundRect(g, Palette.Outline, 0, 0, w, h, 3);
        PixelArt.FillRoundRect(g, Palette.PanelRim, 2, 2, w - 4, h - 4, 2);
        PixelArt.FillRoundRect(g, Palette.PanelInner, 4, 4, w - 8, h - 8, 2);
        PixelArt.FillRoundRect(g, Palette.PanelFill, 5, 5, w - 10, h - 11, 1);
        // Madalya yuvası.
        PixelArt.FillCircle(g, Palette.Shade(Palette.PanelFill, 0.86f), 49, 62, 25);
        PixelArt.FillCircle(g, Palette.Shade(Palette.PanelFill, 0.92f), 49, 63, 23);

        var label = TextStyle.Plain(1, Palette.Orange);
        var labelShadow = TextStyle.Plain(1, Palette.White);
        void Label(string text, int x, int y, bool right)
        {
            var bmpLabel = PixelFont.Render(text, label);
            var bmpShadow = PixelFont.Render(text, labelShadow);
            int lx = right ? x - bmpLabel.Width : x;
            PixelArt.Blit(g, bmpShadow, lx, y + 1);
            PixelArt.Blit(g, bmpLabel, lx, y);
        }
        Label("MEDAL", 33, 18, right: false);
        Label("SCORE", 206, 18, right: true);
        Label("BEST", 206, 60, right: true);
        return bmp;
    }

    private static Bitmap BuildBadge(string text, Color color)
    {
        var label = PixelFont.Render(text, TextStyle.Plain(1, Color.White));
        int w = label.Width + 8, h = label.Height + 6;
        var bmp = PixelArt.NewBitmap(w, h);
        using var g = PixelArt.CrispGraphics(bmp);
        PixelArt.FillRoundRect(g, Palette.Shade(color, 0.7f), 0, 0, w, h, 2);
        PixelArt.FillRoundRect(g, color, 1, 1, w - 2, h - 2, 1);
        PixelArt.Blit(g, label, 4, 3);
        return bmp;
    }

    /// <summary>Düğme görseli (normal ve üzerine gelinmiş hali), önbellekli.</summary>
    public Bitmap Button(string text, int width, int height, Color face, bool hover)
    {
        string key = text + "|" + width + "|" + height + "|" + face.ToArgb() + "|" + hover;
        if (_buttons.TryGetValue(key, out var cached)) return cached;

        Color body = hover ? Palette.Lerp(face, Color.White, 0.18f) : face;
        var bmp = PixelArt.NewBitmap(width, height);
        using (var g = PixelArt.CrispGraphics(bmp))
        {
            PixelArt.FillRoundRect(g, Palette.Outline, 0, 0, width, height, 3);
            PixelArt.FillRoundRect(g, Palette.White, 1, 1, width - 2, height - 2, 2);
            PixelArt.FillRoundRect(g, Palette.Shade(body, 0.72f), 3, 3, width - 6, height - 6, 1);
            PixelArt.FillRoundRect(g, body, 3, 3, width - 6, height - 9, 1);
            g.FillRectangle(BrushCache.Brush(Palette.Lerp(body, Color.White, 0.35f)), 5, 4, width - 10, 1);

            int scale = height >= 30 ? 2 : (height >= 24 && PixelFont.MeasureWidth(PixelFont.Normalize(text)) * 2 + 12 <= width ? 2 : 1);
            var label = PixelFont.Render(text, TextStyle.Outlined(scale, Palette.White, Palette.Outline, 1));
            int lx = (width - label.Width) / 2;
            int ly = (height - 3 - label.Height) / 2;
            PixelArt.Blit(g, label, lx, ly);
        }
        _buttons[key] = bmp;
        return bmp;
    }
}
