using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using FlappyBird.Core;
using FlappyBird.Gameplay;

namespace FlappyBird;

/// <summary>
/// Oyun penceresi: 288x512 sanal tuvali en-boy oranını koruyarak ölçekler,
/// yüksek çözünürlüklü bir oyun döngüsü çalıştırır ve girdiyi oyuna iletir.
/// </summary>
internal sealed class GameForm : Form
{
    private readonly Bitmap _canvas;
    private readonly Graphics _canvasGraphics;
    private readonly FlappyGame _game;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly HashSet<Keys> _heldKeys = new();

    private double _lastFrameTime;
    private double _frameBudget = 1.0 / 60.0;
    private Rectangle _viewport;
    private bool _fullscreen;
    private Rectangle _windowedBounds;
    private FormWindowState _windowedState = FormWindowState.Normal;

    // Değişken kare süresi küçük alt adımlara bölünür: her yenileme hızında akıcı ve kararlı fizik.
    private const double MaxSubStep = 1.0 / 240.0;

    public GameForm()
    {
        Text = "Flappy Bird";
        BackColor = Palette.Letterbox;
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        UpdateStyles();

        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1280, 720);
        int clientHeight = Math.Max(FlappyGame.Height, (int)(area.Height * 0.86));
        int clientWidth = clientHeight * FlappyGame.Width / FlappyGame.Height;
        ClientSize = new Size(clientWidth, clientHeight);
        MinimumSize = SizeFromClientSize(new Size(FlappyGame.Width / 2, FlappyGame.Height / 2));

        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
        catch { /* simge yoksa varsayılan kullanılır */ }

        _canvas = new Bitmap(FlappyGame.Width, FlappyGame.Height, PixelFormat.Format32bppPArgb);
        _canvasGraphics = Graphics.FromImage(_canvas);
        PixelArt.Configure(_canvasGraphics);

        _game = new FlappyGame();
        _game.FullscreenToggleRequested += ToggleFullscreen;
        _game.ExitRequested += Close;

        NativeMethods.timeBeginPeriod(1);
        Application.Idle += OnApplicationIdle;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _frameBudget = 1.0 / Math.Clamp(QueryRefreshRate(), 60, 360);
        if (_game.Settings.Fullscreen) ToggleFullscreen();
        _lastFrameTime = _clock.Elapsed.TotalSeconds;
    }

    // ---------------------------------------------------------------- döngü

    private void OnApplicationIdle(object? sender, EventArgs e)
    {
        while (!IsDisposed && IsApplicationIdle())
        {
            RunFrame();
        }
    }

    private void RunFrame()
    {
        double now = _clock.Elapsed.TotalSeconds;
        double elapsed = now - _lastFrameTime;
        if (elapsed < _frameBudget)
        {
            // Kalan süre uzunsa uyu, kısaysa bekle: CPU'yu yakmadan kare hızını sabitle.
            if (_frameBudget - elapsed > 0.002) Thread.Sleep(1);
            else Thread.Yield();
            return;
        }
        _lastFrameTime = now;

        double dt = Math.Min(elapsed, 0.1);
        int steps = Math.Max(1, (int)Math.Ceiling(dt / MaxSubStep));
        float step = (float)(dt / steps);
        for (int i = 0; i < steps; i++) _game.Update(step);

        _game.Draw(_canvasGraphics);
        Invalidate();
        Update();
    }

    private static bool IsApplicationIdle()
        => !NativeMethods.PeekMessage(out _, IntPtr.Zero, 0, 0, 0);

    private int QueryRefreshRate()
    {
        try
        {
            using var g = CreateGraphics();
            IntPtr hdc = g.GetHdc();
            try { return NativeMethods.GetDeviceCaps(hdc, NativeMethods.VREFRESH); }
            finally { g.ReleaseHdc(hdc); }
        }
        catch
        {
            return 60;
        }
    }

    // ---------------------------------------------------------------- çizim

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Arka plan OnPaint içinde çiziliyor (titremeyi önler).
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        UpdateViewport();
        g.CompositingMode = CompositingMode.SourceCopy;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;

        var bars = BrushCache.Brush(Palette.Letterbox);
        var client = ClientRectangle;
        if (_viewport.Left > 0) g.FillRectangle(bars, 0, 0, _viewport.Left, client.Height);
        if (_viewport.Right < client.Width) g.FillRectangle(bars, _viewport.Right, 0, client.Width - _viewport.Right, client.Height);
        if (_viewport.Top > 0) g.FillRectangle(bars, 0, 0, client.Width, _viewport.Top);
        if (_viewport.Bottom < client.Height) g.FillRectangle(bars, 0, _viewport.Bottom, client.Width, client.Height - _viewport.Bottom);

        g.DrawImage(_canvas, _viewport, 0, 0, FlappyGame.Width, FlappyGame.Height, GraphicsUnit.Pixel);
    }

    private void UpdateViewport()
    {
        var client = ClientRectangle;
        if (client.Width <= 0 || client.Height <= 0)
        {
            _viewport = Rectangle.Empty;
            return;
        }
        float scale = Math.Min(client.Width / (float)FlappyGame.Width, client.Height / (float)FlappyGame.Height);
        // Tam sayı ölçek yeterince yakınsa onu tercih et: pikseller kusursuz kare kalır.
        float integer = MathF.Floor(scale);
        if (integer >= 1f && integer / scale >= 0.9f) scale = integer;
        int w = Math.Max(1, (int)MathF.Round(FlappyGame.Width * scale));
        int h = Math.Max(1, (int)MathF.Round(FlappyGame.Height * scale));
        _viewport = new Rectangle((client.Width - w) / 2, (client.Height - h) / 2, w, h);
    }

    private PointF ToVirtual(Point p)
    {
        if (_viewport.Width <= 0 || _viewport.Height <= 0) return new PointF(-1, -1);
        return new PointF(
            (p.X - _viewport.X) * (float)FlappyGame.Width / _viewport.Width,
            (p.Y - _viewport.Y) * (float)FlappyGame.Height / _viewport.Height);
    }

    // ---------------------------------------------------------------- girdi

    protected override bool IsInputKey(Keys keyData) => true;

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // Ok tuşları ve Tab'ın form tarafından yutulmasını engelle.
        Keys key = keyData & Keys.KeyCode;
        if (key is Keys.Up or Keys.Down or Keys.Left or Keys.Right or Keys.Tab)
        {
            OnKeyDown(new KeyEventArgs(keyData));
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        e.Handled = true;
        e.SuppressKeyPress = true;

        if (e.KeyCode == Keys.F11 || (e.Alt && e.KeyCode == Keys.Enter))
        {
            if (_heldKeys.Add(e.KeyCode)) ToggleFullscreen();
            return;
        }
        // Basılı tutulan tuşun otomatik tekrarını yok say: her basış bir kanat çırpışı.
        if (!_heldKeys.Add(e.KeyCode)) return;
        _game.KeyDown(e.KeyCode);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        _heldKeys.Remove(e.KeyCode);
        if (e.KeyCode == Keys.Menu) e.Handled = true;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        _game.PointerDown(ToVirtual(e.Location), e.Button);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _game.PointerMove(ToVirtual(e.Location));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _game.PointerUp(ToVirtual(e.Location), e.Button);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        // Hızlı çift tıklama ikinci kanat çırpışını kaçırmasın.
        _game.PointerDown(ToVirtual(e.Location), e.Button);
    }

    protected override void OnDeactivate(EventArgs e)
    {
        base.OnDeactivate(e);
        _heldKeys.Clear();
        _game.FocusLost();
    }

    // ---------------------------------------------------------------- pencere

    private void ToggleFullscreen()
    {
        SuspendLayout();
        if (!_fullscreen)
        {
            _windowedState = WindowState;
            if (WindowState == FormWindowState.Normal) _windowedBounds = Bounds;
            WindowState = FormWindowState.Normal;
            FormBorderStyle = FormBorderStyle.None;
            Bounds = Screen.FromControl(this).Bounds;
            _fullscreen = true;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.Sizable;
            if (!_windowedBounds.IsEmpty) Bounds = _windowedBounds;
            WindowState = _windowedState;
            _fullscreen = false;
        }
        ResumeLayout();
        _game.Settings.Fullscreen = _fullscreen;
        _game.SaveSettings();
        Invalidate();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        Application.Idle -= OnApplicationIdle;
        _game.Shutdown();
        NativeMethods.timeEndPeriod(1);
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _canvasGraphics.Dispose();
            _canvas.Dispose();
        }
        base.Dispose(disposing);
    }

    private static class NativeMethods
    {
        public const int VREFRESH = 116;

        [StructLayout(LayoutKind.Sequential)]
        public struct NativeMessage
        {
            public IntPtr Handle;
            public uint Message;
            public IntPtr WParameter;
            public IntPtr LParameter;
            public uint Time;
            public Point Location;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool PeekMessage(out NativeMessage message, IntPtr window, uint filterMin, uint filterMax, uint remove);

        [DllImport("gdi32.dll")]
        public static extern int GetDeviceCaps(IntPtr hdc, int index);

        [DllImport("winmm.dll")]
        public static extern uint timeBeginPeriod(uint period);

        [DllImport("winmm.dll")]
        public static extern uint timeEndPeriod(uint period);
    }
}
