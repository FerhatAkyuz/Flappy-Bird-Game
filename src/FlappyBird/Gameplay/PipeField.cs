using System;
using System.Collections.Generic;
using System.Drawing;
using FlappyBird.Core;

namespace FlappyBird.Gameplay;

/// <summary>Oyun modu ayarları.</summary>
internal sealed record GameMode(string Name, float Speed, float Gap, float Spacing, bool MovingPipes)
{
    public static readonly GameMode Classic = new("CLASSIC", 120f, 100f, 156f, false);
    public static readonly GameMode Hard = new("HARD", 138f, 92f, 148f, true);
}

internal sealed class Pipe
{
    public float X;
    public float GapTop;
    public float BaseGapTop;
    public float Amplitude;
    public float Phase;
    public bool Scored;
}

/// <summary>Boruların üretimi, kaydırılması, çarpışma testi ve çizimi.</summary>
internal sealed class PipeField
{
    private const float EdgeMargin = 56f;
    private const float MaxStep = 150f;

    private readonly List<Pipe> _pipes = new();
    private readonly Random _rng = new();
    private GameMode _mode = GameMode.Classic;
    private float _time;
    private int _spawned;

    public IReadOnlyList<Pipe> Pipes => _pipes;
    public float Gap => _mode.Gap;

    public void Reset(GameMode mode)
    {
        _mode = mode;
        _pipes.Clear();
        _time = 0f;
        _spawned = 0;
    }

    public void Start(float firstX) => Spawn(firstX);

    public void Update(float dt, float speed)
    {
        _time += dt;
        foreach (var p in _pipes)
        {
            p.X -= speed * dt;
            if (p.Amplitude > 0f) p.GapTop = p.BaseGapTop + MathF.Sin(_time * 1.7f + p.Phase) * p.Amplitude;
        }
        _pipes.RemoveAll(p => p.X < -Art.PipeWidth - 8);

        if (_pipes.Count > 0)
        {
            var last = _pipes[_pipes.Count - 1];
            float next = last.X + _mode.Spacing;
            if (next <= Art.WorldWidth + 8) Spawn(next);
        }
    }

    private void Spawn(float x)
    {
        float min = EdgeMargin;
        float max = Art.GroundY - EdgeMargin - _mode.Gap;

        float amplitude = 0f;
        if (_mode.MovingPipes && _spawned >= 4 && _rng.NextDouble() < 0.55)
        {
            amplitude = 14f + (float)_rng.NextDouble() * 12f;
            min += amplitude;
            max -= amplitude;
        }

        float gapTop = min + (float)_rng.NextDouble() * (max - min);
        if (_pipes.Count > 0)
        {
            // Ardışık borular arasında imkânsız sıçramaları engelle (adil zorluk).
            float prev = _pipes[_pipes.Count - 1].BaseGapTop;
            gapTop = Math.Clamp(gapTop, prev - MaxStep, prev + MaxStep);
            gapTop = Math.Clamp(gapTop, min, max);
        }

        _pipes.Add(new Pipe
        {
            X = x,
            GapTop = gapTop,
            BaseGapTop = gapTop,
            Amplitude = amplitude,
            Phase = (float)(_rng.NextDouble() * Math.PI * 2),
        });
        _spawned++;
    }

    /// <summary>Kuşu henüz geçmediği borulardan geçtiyse sayısını döndürür.</summary>
    public int CollectScore(float birdX)
    {
        int gained = 0;
        foreach (var p in _pipes)
        {
            if (!p.Scored && p.X + Art.PipeWidth / 2f < birdX)
            {
                p.Scored = true;
                gained++;
            }
        }
        return gained;
    }

    public bool Collides(float cx, float cy, float radius)
    {
        foreach (var p in _pipes)
        {
            if (cx + radius < p.X || cx - radius > p.X + Art.PipeWidth) continue;
            float topCapY = p.GapTop - Art.PipeCapHeight;
            float bottomY = p.GapTop + _mode.Gap;
            // Başlıklar 52, gövde 48 piksel genişliğinde: çarpışma görüntüyle birebir.
            if (CircleRect(cx, cy, radius, p.X + 2, -2000f, Art.PipeBodyWidth, topCapY + 2000f)) return true;
            if (CircleRect(cx, cy, radius, p.X, topCapY, Art.PipeWidth, Art.PipeCapHeight)) return true;
            if (CircleRect(cx, cy, radius, p.X, bottomY, Art.PipeWidth, Art.PipeCapHeight)) return true;
            if (CircleRect(cx, cy, radius, p.X + 2, bottomY + Art.PipeCapHeight, Art.PipeBodyWidth, 2000f)) return true;
        }
        return false;
    }

    private static bool CircleRect(float cx, float cy, float r, float rx, float ry, float rw, float rh)
    {
        float nx = Math.Clamp(cx, rx, rx + rw);
        float ny = Math.Clamp(cy, ry, ry + rh);
        float dx = cx - nx, dy = cy - ny;
        return dx * dx + dy * dy < r * r;
    }

    public void Draw(Graphics g, Art art, int shakeX, int shakeY)
    {
        foreach (var p in _pipes)
        {
            int x = (int)MathF.Round(p.X) + shakeX;
            int gapTop = (int)MathF.Round(p.GapTop) + shakeY;
            int gapBottom = gapTop + (int)_mode.Gap;

            // Üst boru: gövde ekranın üstünden başlığa kadar.
            int topBodyBottom = gapTop - Art.PipeCapHeight;
            int topBodyTop = Math.Min(0, shakeY) - 4;
            if (topBodyBottom > topBodyTop)
                PixelArt.BlitRegion(g, art.PipeBody, x + 2, topBodyTop,
                    new Rectangle(0, 0, Art.PipeBodyWidth, Math.Min(art.PipeBody.Height, topBodyBottom - topBodyTop)));
            PixelArt.Blit(g, art.PipeCapTop, x, topBodyBottom);

            // Alt boru: başlıktan zemine kadar.
            PixelArt.Blit(g, art.PipeCapBottom, x, gapBottom);
            int bottomBodyTop = gapBottom + Art.PipeCapHeight;
            int bottomBodyBottom = Art.GroundY + shakeY + 2;
            if (bottomBodyBottom > bottomBodyTop)
                PixelArt.BlitRegion(g, art.PipeBody, x + 2, bottomBodyTop,
                    new Rectangle(0, 0, Art.PipeBodyWidth, Math.Min(art.PipeBody.Height, bottomBodyBottom - bottomBodyTop)));
        }
    }
}
