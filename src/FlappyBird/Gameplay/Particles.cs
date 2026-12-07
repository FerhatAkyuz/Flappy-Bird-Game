using System;
using System.Collections.Generic;
using System.Drawing;
using FlappyBird.Core;

namespace FlappyBird.Gameplay;

/// <summary>Basit parçacık sistemi: tüyler, toz, parıltılar.</summary>
internal sealed class Particles
{
    private struct Particle
    {
        public float X, Y, VX, VY, Gravity, Drag;
        public float Life, MaxLife;
        public int Size;
        public Color Color;
        public bool Sparkle;
    }

    private readonly List<Particle> _items = new(256);
    private readonly Random _rng = new();

    public void Clear() => _items.Clear();

    private float Range(float min, float max) => min + (float)_rng.NextDouble() * (max - min);

    /// <summary>Çarpışmada saçılan tüyler.</summary>
    public void Feathers(float x, float y, Color[] colors)
    {
        for (int i = 0; i < 18; i++)
        {
            float angle = Range(0f, MathF.PI * 2f);
            float speed = Range(40f, 150f);
            _items.Add(new Particle
            {
                X = x, Y = y,
                VX = MathF.Cos(angle) * speed - 30f,
                VY = MathF.Sin(angle) * speed - 60f,
                Gravity = 380f, Drag = 1.6f,
                Life = 0f, MaxLife = Range(0.5f, 1.0f),
                Size = _rng.Next(1, 3),
                Color = i % 4 == 0 ? Palette.White : colors[_rng.Next(colors.Length)],
            });
        }
    }

    /// <summary>Kanat çırpışında kuşun arkasından çıkan küçük hava pufları.</summary>
    public void FlapPuff(float x, float y)
    {
        for (int i = 0; i < 3; i++)
        {
            _items.Add(new Particle
            {
                X = x - 7f + Range(-1f, 1f), Y = y + 3f + Range(-2f, 2f),
                VX = Range(-70f, -40f), VY = Range(20f, 60f),
                Gravity = 0f, Drag = 4f,
                Life = 0f, MaxLife = Range(0.18f, 0.3f),
                Size = 2,
                Color = Color.FromArgb(230, 255, 255, 255),
            });
        }
    }

    /// <summary>Yere çakılınca kalkan toz.</summary>
    public void Dust(float x, float y)
    {
        for (int i = 0; i < 12; i++)
        {
            _items.Add(new Particle
            {
                X = x + Range(-6f, 6f), Y = y,
                VX = Range(-60f, 60f), VY = Range(-70f, -20f),
                Gravity = 160f, Drag = 3f,
                Life = 0f, MaxLife = Range(0.35f, 0.6f),
                Size = _rng.Next(1, 3),
                Color = i % 2 == 0 ? Palette.Sand : Palette.SandDark,
            });
        }
    }

    /// <summary>Skor arttığında puanın etrafında parıltı.</summary>
    public void Burst(float x, float y, Color color, int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = Range(0f, MathF.PI * 2f);
            float s = Range(speed * 0.4f, speed);
            _items.Add(new Particle
            {
                X = x, Y = y,
                VX = MathF.Cos(angle) * s, VY = MathF.Sin(angle) * s,
                Gravity = 60f, Drag = 3.5f,
                Life = 0f, MaxLife = Range(0.3f, 0.55f),
                Size = 1 + _rng.Next(2),
                Color = color,
                Sparkle = _rng.NextDouble() < 0.4,
            });
        }
    }

    public void Update(float dt)
    {
        for (int i = _items.Count - 1; i >= 0; i--)
        {
            var p = _items[i];
            p.Life += dt;
            if (p.Life >= p.MaxLife)
            {
                _items.RemoveAt(i);
                continue;
            }
            float drag = MathF.Max(0f, 1f - p.Drag * dt);
            p.VX *= drag;
            p.VY = p.VY * drag + p.Gravity * dt;
            p.X += p.VX * dt;
            p.Y += p.VY * dt;
            if (p.Y > Art.GroundY - 1 && p.Gravity > 0f)
            {
                p.Y = Art.GroundY - 1;
                p.VY *= -0.25f;
                p.VX *= 0.5f;
            }
            _items[i] = p;
        }
    }

    public void Draw(Graphics g, int shakeX, int shakeY)
    {
        foreach (var p in _items)
        {
            float t = p.Life / p.MaxLife;
            float alpha = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            var brush = BrushCache.Brush(p.Color, alpha);
            int x = (int)MathF.Round(p.X) + shakeX;
            int y = (int)MathF.Round(p.Y) + shakeY;
            if (p.Sparkle)
            {
                g.FillRectangle(brush, x - 1, y, 3, 1);
                g.FillRectangle(brush, x, y - 1, 1, 3);
            }
            else
            {
                g.FillRectangle(brush, x, y, p.Size, p.Size);
            }
        }
    }
}
