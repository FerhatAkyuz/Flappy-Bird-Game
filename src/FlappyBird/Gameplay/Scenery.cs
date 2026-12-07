using System;
using System.Drawing;
using FlappyBird.Core;

namespace FlappyBird.Gameplay;

/// <summary>Paralaks arka plan katmanları ve kayan zemin.</summary>
internal sealed class Scenery
{
    // Katman hızları, zemin hızına oranla (uzaktaki daha yavaş).
    private const float CloudFactor = 0.06f;
    private const float CityFactor = 0.14f;
    private const float BushFactor = 0.32f;

    private float _cloudOffset;
    private float _cityOffset;
    private float _bushOffset;
    private float _groundOffset;
    private float _time;

    public void Update(float dt, float speed, bool scrolling)
    {
        _time += dt;
        if (!scrolling) return;
        _cloudOffset = Wrap(_cloudOffset + speed * CloudFactor * dt, Art.WorldWidth);
        _cityOffset = Wrap(_cityOffset + speed * CityFactor * dt, Art.WorldWidth);
        _bushOffset = Wrap(_bushOffset + speed * BushFactor * dt, Art.WorldWidth);
        _groundOffset = Wrap(_groundOffset + speed * dt, Art.GroundTile);
    }

    private static float Wrap(float value, float period)
    {
        value %= period;
        return value < 0 ? value + period : value;
    }

    public void DrawBackground(Graphics g, Art.ThemeArt theme, int shakeX, int shakeY)
    {
        PixelArt.Blit(g, theme.Sky, shakeX, shakeY);

        if (theme.IsNight)
        {
            for (int i = 0; i < theme.Stars.Length; i++)
            {
                var s = theme.Stars[i];
                float twinkle = 0.45f + 0.55f * MathF.Abs(MathF.Sin(_time * (0.6f + (i % 7) * 0.23f) + i));
                g.FillRectangle(BrushCache.Brush(Color.White, twinkle), s.X + shakeX, s.Y + shakeY, 1, 1);
                if (i % 9 == 0 && twinkle > 0.9f)
                {
                    var faint = BrushCache.Brush(Color.White, 0.35f);
                    g.FillRectangle(faint, s.X - 1 + shakeX, s.Y + shakeY, 3, 1);
                    g.FillRectangle(faint, s.X + shakeX, s.Y - 1 + shakeY, 1, 3);
                }
            }
        }

        DrawLayer(g, theme.Clouds, theme.CloudsY, _cloudOffset, shakeX, shakeY);
        DrawLayer(g, theme.City, theme.CityY, _cityOffset, shakeX, shakeY);
        DrawLayer(g, theme.Bushes, theme.BushesY, _bushOffset, shakeX, shakeY);
    }

    private static void DrawLayer(Graphics g, Bitmap layer, int y, float offset, int shakeX, int shakeY)
    {
        int x = -(int)offset + shakeX;
        PixelArt.Blit(g, layer, x, y + shakeY);
        PixelArt.Blit(g, layer, x + layer.Width, y + shakeY);
        if (x > 0) PixelArt.Blit(g, layer, x - layer.Width, y + shakeY);
    }

    public void DrawGround(Graphics g, Art art, int shakeX, int shakeY)
    {
        int x = -(int)_groundOffset - Art.GroundTile + shakeX;
        PixelArt.Blit(g, art.Ground, x, Art.GroundY + shakeY);
    }
}
