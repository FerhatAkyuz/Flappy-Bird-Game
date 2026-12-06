using System;
using System.Drawing;

namespace FlappyBird.Core;

/// <summary>Oyunun ortak renk paleti (orijinal Flappy Bird tonlarına yakın).</summary>
internal static class Palette
{
    public static readonly Color Outline = Color.FromArgb(84, 56, 71);
    public static readonly Color White = Color.FromArgb(250, 250, 250);
    public static readonly Color Black = Color.FromArgb(0, 0, 0);

    public static readonly Color SkyDay = Color.FromArgb(78, 192, 202);
    public static readonly Color SkyDayHorizon = Color.FromArgb(112, 206, 214);
    public static readonly Color SkyNight = Color.FromArgb(13, 42, 70);
    public static readonly Color SkyNightHorizon = Color.FromArgb(22, 92, 112);

    public static readonly Color Sand = Color.FromArgb(222, 216, 149);
    public static readonly Color SandDark = Color.FromArgb(206, 196, 122);
    public static readonly Color SandEdge = Color.FromArgb(215, 168, 76);

    public static readonly Color Highlight = Color.FromArgb(228, 253, 139);
    public static readonly Color GrassLight = Color.FromArgb(156, 230, 89);
    public static readonly Color Grass = Color.FromArgb(115, 191, 46);
    public static readonly Color GrassDark = Color.FromArgb(85, 128, 34);

    public static readonly Color Orange = Color.FromArgb(232, 106, 23);
    public static readonly Color Gold = Color.FromArgb(252, 199, 47);
    public static readonly Color Red = Color.FromArgb(226, 62, 44);

    public static readonly Color PanelFill = Color.FromArgb(222, 216, 149);
    public static readonly Color PanelRim = Color.FromArgb(238, 234, 180);
    public static readonly Color PanelInner = Color.FromArgb(203, 185, 104);
    public static readonly Color Letterbox = Color.FromArgb(18, 20, 26);

    public static Color Lerp(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)MathF.Round(a.A + (b.A - a.A) * t),
            (int)MathF.Round(a.R + (b.R - a.R) * t),
            (int)MathF.Round(a.G + (b.G - a.G) * t),
            (int)MathF.Round(a.B + (b.B - a.B) * t));
    }

    public static Color WithAlpha(Color c, float alpha)
    {
        int a = (int)MathF.Round(Math.Clamp(alpha, 0f, 1f) * 255f);
        return Color.FromArgb(a, c.R, c.G, c.B);
    }

    public static Color Shade(Color c, float factor)
    {
        return Color.FromArgb(c.A,
            Math.Clamp((int)(c.R * factor), 0, 255),
            Math.Clamp((int)(c.G * factor), 0, 255),
            Math.Clamp((int)(c.B * factor), 0, 255));
    }
}
