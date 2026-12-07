using System;
using System.Drawing;
using FlappyBird.Core;

namespace FlappyBird.Gameplay;

/// <summary>Fare ve klavye ile kullanılabilen piksel-art düğme.</summary>
internal sealed class UiButton
{
    public Rectangle Bounds;
    public string Label;
    public Color Face;
    public bool Visible = true;
    public bool Enabled = true;
    public float Alpha = 1f;
    public Action? Clicked;

    private bool _hover;
    private bool _pressed;

    public UiButton(string label, Rectangle bounds, Color face)
    {
        Label = label;
        Bounds = bounds;
        Face = face;
    }

    private bool Active => Visible && Enabled && Alpha > 0.6f;

    public bool Contains(PointF p) => Bounds.Contains((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y));

    public void PointerMove(PointF p) => _hover = Active && Contains(p);

    public bool PointerDown(PointF p)
    {
        if (!Active || !Contains(p)) return false;
        _pressed = true;
        return true;
    }

    /// <summary>Basılıp düğmenin üzerinde bırakıldıysa tıklamayı tetikler.</summary>
    public bool PointerUp(PointF p)
    {
        bool fire = _pressed && Active && Contains(p);
        _pressed = false;
        if (fire) Clicked?.Invoke();
        return fire;
    }

    public void Reset()
    {
        _pressed = false;
        _hover = false;
    }

    public void Draw(Graphics g, Art art, int offsetY = 0)
    {
        if (!Visible || Alpha <= 0f) return;
        var bmp = art.Button(Label, Bounds.Width, Bounds.Height, Face, _hover);
        int press = _pressed ? 2 : 0;
        PixelArt.BlitAlpha(g, bmp, Bounds.X, Bounds.Y + offsetY + press, Alpha);
    }
}
