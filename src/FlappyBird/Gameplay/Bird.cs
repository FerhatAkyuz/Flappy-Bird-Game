using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using FlappyBird.Core;

namespace FlappyBird.Gameplay;

/// <summary>Kuş: fizik, dönüş ve kanat animasyonu.</summary>
internal sealed class Bird
{
    // Orijinale yakın değerler (piksel/saniye): FlapPyBird ayarlarının 60 FPS karşılığı.
    public const float Gravity = 900f;
    public const float FlapVelocity = -270f;
    public const float MaxFallSpeed = 300f;
    public const float DeadMaxFallSpeed = 520f;
    public const float HitRadius = 6f;
    public const float CeilingY = -32f;

    private static readonly int[] FlapCycle = { 0, 1, 2, 1 };

    public float X;
    public float Y;
    public float VelocityY;
    public float Angle;
    public int Skin;

    private float _animTimer;
    private int _cycleIndex = 1;
    private float _bobTimer;
    private float _bobBaseY;

    public int Frame => FlapCycle[_cycleIndex];

    public void Reset(float x, float y)
    {
        X = x;
        Y = y;
        _bobBaseY = y;
        VelocityY = 0f;
        Angle = 0f;
        _bobTimer = 0f;
        _animTimer = 0f;
        _cycleIndex = 1;
    }

    public void Flap()
    {
        VelocityY = FlapVelocity;
        // Kanat çırpışı anında animasyonu "yukarı kanat"tan başlat: tepki hissi güçlenir.
        _cycleIndex = 0;
        _animTimer = 0f;
    }

    /// <summary>Menü ve "Get Ready" ekranında yerinde süzülme.</summary>
    public void UpdateHover(float dt)
    {
        _bobTimer += dt;
        Y = _bobBaseY + MathF.Sin(_bobTimer * 6.5f) * 4f;
        Angle = 0f;
        Animate(dt, 0.1f);
    }

    public void UpdateFlight(float dt)
    {
        VelocityY = MathF.Min(VelocityY + Gravity * dt, MaxFallSpeed);
        Y += VelocityY * dt;
        if (Y < CeilingY)
        {
            Y = CeilingY;
            if (VelocityY < 0f) VelocityY = 0f;
        }

        // Yükselirken burun yukarıda; yeterince hızlı düşerken hızla dalışa geçer.
        if (VelocityY < 110f) Angle = MathF.Max(Angle - 1080f * dt, -25f);
        else Angle = MathF.Min(Angle + 430f * dt, 90f);

        if (Angle >= 55f) _cycleIndex = 1;
        else Animate(dt, VelocityY < 0f ? 0.06f : 0.09f);
    }

    /// <summary>Çarpışmadan sonra yere düşüş. Yere değdiği karede true döner.</summary>
    public bool UpdateFalling(float dt, float groundY)
    {
        Angle = MathF.Min(Angle + 900f * dt, 90f);
        _cycleIndex = 1;
        float floor = groundY - 8f;
        if (Y >= floor)
        {
            Y = floor;
            VelocityY = 0f;
            return false;
        }
        VelocityY = MathF.Min(VelocityY + Gravity * 1.4f * dt, DeadMaxFallSpeed);
        Y += VelocityY * dt;
        if (Y >= floor)
        {
            Y = floor;
            VelocityY = 0f;
            return true;
        }
        return false;
    }

    private void Animate(float dt, float frameTime)
    {
        _animTimer += dt;
        while (_animTimer >= frameTime)
        {
            _animTimer -= frameTime;
            _cycleIndex = (_cycleIndex + 1) % FlapCycle.Length;
        }
    }

    public void Draw(Graphics g, Art art, float offsetX = 0f, float offsetY = 0f)
    {
        var sprite = art.Birds[Skin][Frame];
        var state = g.Save();
        // Piksel ızgarasına hizala; dönüş merkezi gövdenin ortası.
        g.TranslateTransform(MathF.Round(X + offsetX), MathF.Round(Y + offsetY));
        if (MathF.Abs(Angle) > 0.5f) g.RotateTransform(Angle);
        g.DrawImage(sprite, new RectangleF(-sprite.Width / 2f, -sprite.Height / 2f, sprite.Width, sprite.Height),
            new RectangleF(0, 0, sprite.Width, sprite.Height), GraphicsUnit.Pixel);
        g.Restore(state);
    }
}
