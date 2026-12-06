using System;
using System.Drawing;
using System.Windows.Forms;
using FlappyBird.Core;

namespace FlappyBird.Gameplay;

/// <summary>Oyunun ana sınıfı (ilk aşama: motor iskeleti).</summary>
internal sealed class FlappyGame
{
    public const int Width = 288;
    public const int Height = 512;

    public event Action? FullscreenToggleRequested;
    public event Action? ExitRequested;

    public SaveData Settings { get; } = SaveData.Load();

    private float _time;

    public void Update(float dt) => _time += dt;

    public void Draw(Graphics g)
    {
        g.Clear(Palette.SkyDay);
        var title = PixelFont.Render("FLAPPY BIRD", new TextStyle(3, Color.FromArgb(255, 230, 90), Color.FromArgb(244, 128, 20),
            Palette.White, 1, Palette.Outline, 2, Palette.Outline, 2));
        int bob = (int)MathF.Round(MathF.Sin(_time * 3f) * 4f);
        PixelArt.Blit(g, title, (Width - title.Width) / 2, 120 + bob);
    }

    public void KeyDown(Keys key)
    {
        if (key == Keys.Escape) ExitRequested?.Invoke();
        if (key == Keys.F) FullscreenToggleRequested?.Invoke();
    }

    public void PointerDown(PointF p, MouseButtons button) { }
    public void PointerMove(PointF p) { }
    public void PointerUp(PointF p, MouseButtons button) { }
    public void FocusLost() { }
    public void SaveSettings() => Settings.Save();
    public void Shutdown() => Settings.Save();
}
