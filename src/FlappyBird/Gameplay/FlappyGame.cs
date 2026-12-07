using System;
using System.Drawing;
using System.Windows.Forms;
using FlappyBird.Core;

namespace FlappyBird.Gameplay;

internal enum GameState
{
    Title,
    GetReady,
    Playing,
    Dying,
    GameOver,
}

/// <summary>
/// Oyunun ana durum makinesi: menü, hazırlık, oyun, ölüm ve oyun sonu ekranları.
/// Tüm koordinatlar 288x512 sanal tuval üzerindedir.
/// </summary>
internal sealed class FlappyGame
{
    public const int Width = 288;
    public const int Height = 512;
    private const float BirdStartX = 66f;
    private const float BirdStartY = 236f;
    private const float FadeSpeed = 5.5f;

    public event Action? FullscreenToggleRequested;
    public event Action? ExitRequested;

    public SaveData Settings { get; }

    private readonly Art _art = new();
    private readonly Bird _bird = new();
    private readonly PipeField _pipes = new();
    private readonly Scenery _scenery = new();
    private readonly Particles _particles = new();
    private readonly Random _rng = new();
    private readonly AudioEngine _audio = new();

    private GameState _state = GameState.Title;
    private GameMode _mode = GameMode.Classic;
    private Art.ThemeArt _theme;
    private float _time;
    private float _stateTime;

    // Skor
    private int _score;
    private int _bestAtStart;
    private bool _newBest;
    private bool _newBestAnnounced;
    private float _scorePop;

    // Demo (kendi kendine oynama) modu
    private bool _demo;
    private float _idleTime;
    private PointF _lastPointer = new(-100f, -100f);
    private const float DemoDelay = 12f;

    // Duraklatma
    private bool _paused;
    private float _resumeCountdown;

    // Oyun hissi: beyaz flaş, ekran sarsıntısı, çarpışma anında kısa donma
    private float _flash;
    private float _shake;
    private float _shakeTimer;
    private int _shakeX;
    private int _shakeY;
    private float _hitStop;

    // Ekran geçişi (siyaha kararıp açılma)
    private float _fade;
    private int _fadeDirection;
    private Action? _fadeAction;

    // Kısa bildirimler
    private string _toast = string.Empty;
    private float _toastTime;

    // Ölüm
    private bool _landed;
    private float _landedTime;
    private float _pendingDieSound;

    // Oyun sonu animasyonu
    private int _displayScore;
    private Medal _medal;
    private bool _countDone;
    private float _countTimer;
    private float _countDoneTime;
    private float _sparkleTimer;
    private PointF _sparklePos;

    private readonly UiButton _playButton;
    private readonly UiButton _modeButton;
    private readonly UiButton _skinButton;
    private readonly UiButton _themeButton;
    private readonly UiButton _retryButton;
    private readonly UiButton _menuButton;
    private readonly UiButton[] _titleButtons;
    private readonly UiButton[] _gameOverButtons;

    private static readonly Rectangle PauseHitArea = new(4, 4, 28, 26);
    private static readonly Rectangle SoundHitArea = new(254, 4, 30, 22);

    private static readonly Color BlueFace = Color.FromArgb(64, 152, 214);
    private static readonly Color PurpleFace = Color.FromArgb(150, 104, 206);

    private static readonly TextStyle LogoStyle = new(3, Color.FromArgb(255, 232, 96), Color.FromArgb(246, 132, 22),
        Palette.White, 1, Palette.Outline, 2, Palette.Outline, 2);
    private static readonly TextStyle GetReadyStyle = new(3, Color.FromArgb(132, 226, 92), Color.FromArgb(62, 162, 64),
        Palette.White, 1, Palette.Outline, 2, Palette.Outline, 2);
    private static readonly TextStyle GameOverStyle = new(3, Color.FromArgb(255, 176, 72), Color.FromArgb(232, 92, 28),
        Palette.White, 1, Palette.Outline, 2, Palette.Outline, 2);
    private static readonly TextStyle ScoreStyle = TextStyle.Outlined(4, Palette.White, Palette.Outline, 2, 2);
    private static readonly TextStyle PanelDigitStyle = TextStyle.Outlined(2, Palette.White, Palette.Outline, 1, 1);
    private static readonly TextStyle SmallWhite = TextStyle.Outlined(1, Palette.White, Palette.Outline, 1, 1);
    private static readonly TextStyle HintStyle = TextStyle.Plain(1, Palette.Outline);
    private static readonly TextStyle CreditStyle = TextStyle.Plain(1, Color.FromArgb(150, 132, 88));
    private static readonly TextStyle ToastStyle = TextStyle.Outlined(2, Color.FromArgb(255, 226, 90), Palette.Outline, 1, 1);
    private static readonly TextStyle PausedStyle = new(3, Palette.White, Color.FromArgb(206, 230, 240),
        Palette.Outline, 2, Color.Empty, 0, Palette.Outline, 2);
    private static readonly TextStyle CountdownStyle = TextStyle.Outlined(5, Palette.White, Palette.Outline, 2, 2);
    private static readonly TextStyle HardTagStyle = TextStyle.Outlined(1, Color.FromArgb(255, 120, 96), Palette.Outline, 1, 1);

    public FlappyGame()
    {
        Settings = SaveData.Load();
        _audio.Muted = Settings.Muted;
        _theme = _art.Day;

        _playButton = new UiButton("PLAY", new Rectangle(84, 232, 120, 36), Palette.Orange) { Clicked = () => BeginRun(fromTitle: true) };
        _modeButton = new UiButton("CLASSIC", new Rectangle(30, 280, 110, 28), BlueFace) { Clicked = ToggleMode };
        _skinButton = new UiButton("RANDOM", new Rectangle(148, 280, 110, 28), Palette.Orange) { Clicked = CycleSkin };
        _themeButton = new UiButton("AUTO", new Rectangle(89, 314, 110, 28), PurpleFace) { Clicked = CycleTheme };
        _retryButton = new UiButton("PLAY", new Rectangle(32, 322, 104, 36), Palette.Orange) { Clicked = () => BeginRun(fromTitle: false) };
        _menuButton = new UiButton("MENU", new Rectangle(152, 322, 104, 36), BlueFace) { Clicked = () => Transition(EnterTitle) };
        _titleButtons = new[] { _playButton, _modeButton, _skinButton, _themeButton };
        _gameOverButtons = new[] { _retryButton, _menuButton };

        EnterTitle();
        // İlk açılışta ekran siyahtan açılsın.
        _fade = 1f;
        _fadeDirection = -1;
    }

    // ================================================================= durumlar

    private int CurrentBest
    {
        get => _mode == GameMode.Hard ? Settings.BestHard : Settings.BestClassic;
        set
        {
            if (_mode == GameMode.Hard) Settings.BestHard = value;
            else Settings.BestClassic = value;
        }
    }

    private void ApplyPreferences()
    {
        _mode = Settings.HardMode ? GameMode.Hard : GameMode.Classic;
        _bird.Skin = Settings.Skin < 0 ? _rng.Next(Art.SkinNames.Length) : Settings.Skin;
        int theme = Settings.Theme < 0 ? _rng.Next(2) : Settings.Theme;
        _theme = theme == 1 ? _art.Night : _art.Day;
        RefreshTitleLabels();
    }

    private void RefreshTitleLabels()
    {
        _modeButton.Label = Settings.HardMode ? "HARD" : "CLASSIC";
        _modeButton.Face = Settings.HardMode ? Palette.Red : BlueFace;
        _skinButton.Label = Settings.Skin < 0 ? "RANDOM" : Art.SkinNames[Settings.Skin];
        _themeButton.Label = Settings.Theme switch { 0 => "DAY", 1 => "NIGHT", _ => "AUTO" };
    }

    private void EnterTitle()
    {
        _state = GameState.Title;
        _stateTime = 0f;
        _paused = false;
        _demo = false;
        _idleTime = 0f;
        _score = 0;
        _pipes.Reset(_mode);
        _particles.Clear();
        ApplyPreferences();
        _bird.Reset(Width / 2f, 186f);
        foreach (var b in _titleButtons) { b.Visible = true; b.Alpha = 1f; b.Reset(); }
        foreach (var b in _gameOverButtons) { b.Visible = false; b.Reset(); }
    }

    private void BeginRun(bool fromTitle)
    {
        _demo = false;
        Transition(EnterGetReady);
    }

    private void StartDemo()
    {
        Transition(() =>
        {
            EnterGetReady();
            _demo = true;
            EnterPlaying();
        });
    }

    /// <summary>Demo modunda kuşu yöneten basit otopilot.</summary>
    private void DemoPilot()
    {
        Pipe? next = null;
        foreach (var p in _pipes.Pipes)
        {
            if (p.X + Art.PipeWidth > _bird.X - Bird.HitRadius)
            {
                next = p;
                break;
            }
        }
        float target = next != null ? next.GapTop + _pipes.Gap * 0.7f : BirdStartY;
        // Kısa bir öngörüyle (0.1 sn sonraki konum) karar ver: daha erken ve yumuşak tepki.
        float predicted = _bird.Y + _bird.VelocityY * 0.1f;
        if (predicted > target && _bird.VelocityY > -60f) FlapBird();
    }

    private void EnterGetReady()
    {
        _state = GameState.GetReady;
        _stateTime = 0f;
        _paused = false;
        _score = 0;
        _scorePop = 0f;
        _newBest = false;
        _newBestAnnounced = false;
        _flash = 0f;
        _shake = 0f;
        _particles.Clear();
        ApplyPreferences();
        _pipes.Reset(_mode);
        _bestAtStart = CurrentBest;
        _bird.Reset(BirdStartX, BirdStartY);
        foreach (var b in _titleButtons) { b.Visible = false; b.Reset(); }
        foreach (var b in _gameOverButtons) { b.Visible = false; b.Reset(); }
    }

    private void EnterPlaying()
    {
        _state = GameState.Playing;
        _stateTime = 0f;
        _pipes.Start(Width + 64f);
        FlapBird();
    }

    private void Die(bool hitPipe)
    {
        _state = GameState.Dying;
        _stateTime = 0f;
        _paused = false;
        Sound(Sfx.Hit);
        _flash = 1f;
        _shake = hitPipe ? 5f : 4f;
        _hitStop = 0.07f;
        _particles.Feathers(_bird.X, _bird.Y, _art.BirdColors[_bird.Skin]);
        if (hitPipe)
        {
            _landed = false;
            _bird.VelocityY = MathF.Min(_bird.VelocityY, 0f) * 0.2f;
            _pendingDieSound = 0.28f;
        }
        else
        {
            _landed = true;
            _landedTime = 0f;
            _pendingDieSound = 0f;
            _particles.Dust(_bird.X, Art.GroundY);
        }
    }

    private void EnterGameOver()
    {
        _state = GameState.GameOver;
        _stateTime = 0f;
        Sound(Sfx.Swoosh);

        _medal = MedalFor(_score);
        if (_demo)
        {
            // Demo sonuçları rekorlara ve istatistiklere yazılmaz.
            _newBest = false;
            _displayScore = 0;
            _countDone = false;
            _countTimer = 0f;
            foreach (var b in _gameOverButtons) { b.Visible = false; b.Reset(); }
            return;
        }
        _newBest = _score > _bestAtStart && _score > 0;
        if (_newBest) CurrentBest = _score;

        Settings.GamesPlayed++;
        Settings.TotalPipes += _score;
        switch (_medal)
        {
            case Medal.Bronze: Settings.MedalsBronze++; break;
            case Medal.Silver: Settings.MedalsSilver++; break;
            case Medal.Gold: Settings.MedalsGold++; break;
            case Medal.Platinum: Settings.MedalsPlatinum++; break;
        }
        Settings.Save();

        _displayScore = 0;
        _countDone = false;
        _countTimer = 0f;
        _sparkleTimer = 0f;
        foreach (var b in _gameOverButtons) { b.Visible = true; b.Alpha = 0f; b.Reset(); }
    }

    private static Medal MedalFor(int score) => score switch
    {
        >= 40 => Medal.Platinum,
        >= 30 => Medal.Gold,
        >= 20 => Medal.Silver,
        >= 10 => Medal.Bronze,
        _ => Medal.None,
    };

    // ================================================================= güncelleme

    public void Update(float dt)
    {
        _time += dt;
        UpdateFade(dt);
        if (_toastTime > 0f) _toastTime -= dt;
        _flash = MathF.Max(0f, _flash - dt * 3.2f);
        UpdateShake(dt);

        if (_paused)
        {
            if (_resumeCountdown > 0f)
            {
                _resumeCountdown -= dt;
                if (_resumeCountdown <= 0f)
                {
                    _resumeCountdown = 0f;
                    _paused = false;
                }
            }
            return;
        }

        if (_hitStop > 0f)
        {
            _hitStop -= dt;
            return;
        }

        _stateTime += dt;
        bool scrolling = _state is GameState.Title or GameState.GetReady or GameState.Playing;
        _scenery.Update(dt, _mode.Speed, scrolling);
        _particles.Update(dt);
        _scorePop = MathF.Max(0f, _scorePop - dt * 5f);

        switch (_state)
        {
            case GameState.Title:
                _bird.UpdateHover(dt);
                _idleTime += dt;
                if (_idleTime >= DemoDelay && _fadeDirection == 0) StartDemo();
                break;
            case GameState.GetReady:
                _bird.UpdateHover(dt);
                break;
            case GameState.Playing:
                UpdatePlaying(dt);
                break;
            case GameState.Dying:
                UpdateDying(dt);
                break;
            case GameState.GameOver:
                UpdateGameOver(dt);
                break;
        }
    }

    private void UpdatePlaying(float dt)
    {
        if (_demo) DemoPilot();
        _bird.UpdateFlight(dt);
        _pipes.Update(dt, _mode.Speed);

        int gained = _pipes.CollectScore(_bird.X);
        if (gained > 0)
        {
            _score += gained;
            OnScored();
        }

        if (_bird.Y + Bird.HitRadius >= Art.GroundY)
        {
            _bird.Y = Art.GroundY - Bird.HitRadius;
            Die(hitPipe: false);
            return;
        }
        if (_pipes.Collides(_bird.X, _bird.Y, Bird.HitRadius)) Die(hitPipe: true);
    }

    private void OnScored()
    {
        Sound(Sfx.Point);
        _scorePop = 1f;
        _particles.Burst(Width / 2f, 50f, Color.FromArgb(255, 236, 120), 7, 110f);

        if (!_demo && !_newBestAnnounced && _bestAtStart > 0 && _score == _bestAtStart + 1)
        {
            _newBestAnnounced = true;
            ShowToast("NEW BEST!");
            _particles.Burst(Width / 2f, 50f, Color.White, 16, 170f);
        }
        else if (_score is 10 or 20 or 30 or 40)
        {
            ShowToast(MedalFor(_score).ToString().ToUpperInvariant() + "!");
            Sound(Sfx.Medal);
        }
        else if (_score % 50 == 0)
        {
            ShowToast(_score + "!");
        }
    }

    private void UpdateDying(float dt)
    {
        if (_pendingDieSound > 0f)
        {
            _pendingDieSound -= dt;
            if (_pendingDieSound <= 0f) Sound(Sfx.Die);
        }

        if (!_landed)
        {
            if (_bird.UpdateFalling(dt, Art.GroundY))
            {
                _landed = true;
                _landedTime = 0f;
                _shake = 2.5f;
                _particles.Dust(_bird.X, Art.GroundY);
            }
        }
        else
        {
            _bird.UpdateFalling(dt, Art.GroundY);
            _landedTime += dt;
            if (_landedTime >= 0.5f) EnterGameOver();
        }
    }

    private void UpdateGameOver(float dt)
    {
        _bird.UpdateFalling(dt, Art.GroundY);
        if (_demo)
        {
            if (_stateTime > 1.2f) Transition(EnterTitle);
            return;
        }

        if (_stateTime >= 0.95f && !_countDone)
        {
            _countTimer += dt;
            float interval = _score > 0 ? MathF.Min(0.05f, 0.8f / _score) : 0f;
            while (_displayScore < _score && _countTimer >= interval)
            {
                _countTimer -= interval;
                _displayScore++;
            }
            if (_displayScore >= _score)
            {
                _countDone = true;
                _countDoneTime = _stateTime;
                if (_medal != Medal.None || _newBest) Sound(Sfx.Medal);
                if (_newBest) _particles.Burst(31 + 170, 190 + 80, Color.White, 12, 120f);
            }
        }

        if (_countDone)
        {
            float a = Math.Clamp((_stateTime - _countDoneTime - 0.15f) / 0.2f, 0f, 1f);
            foreach (var b in _gameOverButtons) b.Alpha = a;

            if (_medal != Medal.None)
            {
                _sparkleTimer -= dt;
                if (_sparkleTimer <= 0f)
                {
                    _sparkleTimer = 0.32f;
                    float angle = (float)(_rng.NextDouble() * Math.PI * 2);
                    float r = (float)_rng.NextDouble() * 20f;
                    _sparklePos = new PointF(MathF.Cos(angle) * r, MathF.Sin(angle) * r);
                }
            }
        }
    }

    private void UpdateShake(float dt)
    {
        _shake = MathF.Max(0f, _shake - dt * 18f);
        _shakeTimer -= dt;
        if (_shakeTimer > 0f) return;
        _shakeTimer = 1f / 30f;
        if (_shake < 0.5f)
        {
            _shakeX = 0;
            _shakeY = 0;
            return;
        }
        int s = (int)MathF.Ceiling(_shake);
        _shakeX = _rng.Next(-s, s + 1);
        _shakeY = _rng.Next(-s, s + 1);
    }

    private void Transition(Action action)
    {
        if (_fadeDirection != 0) return;
        _fadeDirection = 1;
        _fadeAction = action;
        Sound(Sfx.Swoosh, 0.7f);
    }

    private void UpdateFade(float dt)
    {
        if (_fadeDirection > 0)
        {
            _fade += dt * FadeSpeed;
            if (_fade >= 1f)
            {
                _fade = 1f;
                var action = _fadeAction;
                _fadeAction = null;
                action?.Invoke();
                _fadeDirection = -1;
            }
        }
        else if (_fadeDirection < 0)
        {
            _fade -= dt * FadeSpeed;
            if (_fade <= 0f)
            {
                _fade = 0f;
                _fadeDirection = 0;
            }
        }
    }

    private void ShowToast(string text)
    {
        _toast = text;
        _toastTime = 1.3f;
    }

    // ================================================================= eylemler

    private void FlapBird()
    {
        _bird.Flap();
        Sound(Sfx.Wing, 0.9f);
        _particles.FlapPuff(_bird.X, _bird.Y);
    }

    /// <summary>Ana eylem tuşu (Boşluk / Yukarı / W / Enter / tıklama).</summary>
    private void PrimaryAction()
    {
        if (_fadeDirection > 0) return;
        if (_paused)
        {
            RequestResume();
            return;
        }
        switch (_state)
        {
            case GameState.Title:
                BeginRun(fromTitle: true);
                break;
            case GameState.GetReady:
                if (_fadeDirection == 0 || _fade < 0.5f) EnterPlaying();
                break;
            case GameState.Playing:
                FlapBird();
                break;
            case GameState.GameOver:
                if (GameOverInputReady) BeginRun(fromTitle: false);
                break;
        }
    }

    private bool GameOverInputReady => _state == GameState.GameOver && _countDone && _retryButton.Alpha >= 1f;

    private void Pause()
    {
        if (_state != GameState.Playing || _paused) return;
        _paused = true;
        _resumeCountdown = 0f;
        Sound(Sfx.Click);
    }

    private void RequestResume()
    {
        if (!_paused || _resumeCountdown > 0f) return;
        _resumeCountdown = 1.5f;
        Sound(Sfx.Click);
    }

    private void ToggleMode()
    {
        Settings.HardMode = !Settings.HardMode;
        _mode = Settings.HardMode ? GameMode.Hard : GameMode.Classic;
        RefreshTitleLabels();
        SaveSettings();
        ShowToast(Settings.HardMode ? "HARD: MOVING PIPES" : "CLASSIC MODE");
        Sound(Sfx.Click);
    }

    private void CycleSkin()
    {
        Settings.Skin = Settings.Skin >= Art.SkinNames.Length - 1 ? -1 : Settings.Skin + 1;
        _bird.Skin = Settings.Skin < 0 ? _rng.Next(Art.SkinNames.Length) : Settings.Skin;
        RefreshTitleLabels();
        SaveSettings();
        Sound(Sfx.Click);
    }

    private void CycleTheme()
    {
        Settings.Theme = Settings.Theme >= 1 ? -1 : Settings.Theme + 1;
        int theme = Settings.Theme < 0 ? _rng.Next(2) : Settings.Theme;
        _theme = theme == 1 ? _art.Night : _art.Day;
        RefreshTitleLabels();
        SaveSettings();
        Sound(Sfx.Click);
    }

    private void ToggleMute()
    {
        Settings.Muted = !Settings.Muted;
        OnMuteChanged();
        SaveSettings();
        ShowToast(Settings.Muted ? "SOUND OFF" : "SOUND ON");
        Sound(Sfx.Click);
    }

    // ================================================================= girdi

    public void KeyDown(Keys key)
    {
        _idleTime = 0f;
        if (_demo && key != Keys.F11)
        {
            Transition(EnterTitle);
            return;
        }
        switch (key)
        {
            case Keys.Space:
            case Keys.Up:
            case Keys.W:
            case Keys.Enter:
                PrimaryAction();
                break;
            case Keys.P:
                if (_paused) RequestResume();
                else Pause();
                break;
            case Keys.Escape:
                if (_paused) RequestResume();
                else if (_state == GameState.Playing) Pause();
                else if (_state is GameState.GetReady || GameOverInputReady) Transition(EnterTitle);
                else if (_state == GameState.Title && _fadeDirection == 0) ExitRequested?.Invoke();
                break;
            case Keys.M:
                ToggleMute();
                break;
            case Keys.R:
                if (GameOverInputReady) BeginRun(fromTitle: false);
                break;
            case Keys.H:
            case Keys.Tab:
                if (_state == GameState.Title) ToggleMode();
                break;
            case Keys.C:
                if (_state == GameState.Title) CycleSkin();
                break;
            case Keys.T:
                if (_state == GameState.Title) CycleTheme();
                break;
            case Keys.F:
                FullscreenToggleRequested?.Invoke();
                break;
        }
    }

    public void PointerDown(PointF p, MouseButtons button)
    {
        _idleTime = 0f;
        if (_demo)
        {
            Transition(EnterTitle);
            return;
        }
        if (_fadeDirection > 0) return;
        if (_state == GameState.Title && SoundHitArea.Contains(Point.Truncate(p)))
        {
            ToggleMute();
            return;
        }
        if (_paused)
        {
            RequestResume();
            return;
        }
        switch (_state)
        {
            case GameState.Title:
                foreach (var b in _titleButtons) b.PointerDown(p);
                break;
            case GameState.GetReady:
                PrimaryAction();
                break;
            case GameState.Playing:
                if (PauseHitArea.Contains(Point.Truncate(p))) Pause();
                else FlapBird();
                break;
            case GameState.GameOver:
                foreach (var b in _gameOverButtons) b.PointerDown(p);
                break;
        }
    }

    public void PointerMove(PointF p)
    {
        // Windows imleç kıpırdamadan da WM_MOUSEMOVE gönderebilir: sadece gerçek harekette boşta sayacını sıfırla.
        if (MathF.Abs(p.X - _lastPointer.X) + MathF.Abs(p.Y - _lastPointer.Y) > 2f) _idleTime = 0f;
        _lastPointer = p;
        foreach (var b in _titleButtons) b.PointerMove(p);
        foreach (var b in _gameOverButtons) b.PointerMove(p);
    }

    public void PointerUp(PointF p, MouseButtons button)
    {
        if (_state == GameState.Title)
        {
            foreach (var b in _titleButtons)
                if (b.PointerUp(p)) break;
        }
        else if (_state == GameState.GameOver)
        {
            foreach (var b in _gameOverButtons)
                if (b.PointerUp(p)) break;
        }
    }

    public void FocusLost()
    {
        if (!_demo) Pause();
    }

    public void SaveSettings() => Settings.Save();

    public void Shutdown()
    {
        Settings.Save();
        OnShutdownAudio();
    }

    // ================================================================= ses

    private void Sound(Sfx sfx, float gain = 1f) => _audio.Play(sfx, gain);

    private void OnMuteChanged()
    {
        _audio.Muted = Settings.Muted;
        if (Settings.Muted) _audio.StopAll();
    }

    private void OnShutdownAudio() => _audio.Dispose();

    // ================================================================= çizim

    public void Draw(Graphics g)
    {
        g.ResetTransform();
        g.Clear(_theme.IsNight ? Palette.SkyNight : Palette.SkyDay);

        int sx = _shakeX, sy = _shakeY;
        _scenery.DrawBackground(g, _theme, sx, sy);
        if (_state != GameState.Title) _pipes.Draw(g, _art, sx, sy);
        _scenery.DrawGround(g, _art, sx, sy);
        _bird.Draw(g, _art, sx, sy);
        _particles.Draw(g, sx, sy);

        switch (_state)
        {
            case GameState.Title:
                DrawTitle(g);
                break;
            case GameState.GetReady:
                DrawGetReady(g);
                break;
            case GameState.Playing:
            case GameState.Dying:
                DrawScore(g);
                if (_demo) DrawDemoBanner(g);
                else if (_state == GameState.Playing && !_paused) PixelArt.Blit(g, _art.PauseIcon, 10, 10);
                break;
            case GameState.GameOver:
                if (_demo) DrawDemoBanner(g);
                else DrawGameOver(g);
                break;
        }

        if (_flash > 0f) g.FillRectangle(BrushCache.Brush(Color.White, _flash), 0, 0, Width, Height);
        if (_paused) DrawPause(g);
        DrawToast(g);
        if (_fade > 0f) g.FillRectangle(BrushCache.Brush(Color.Black, _fade), 0, 0, Width, Height);
    }

    private static void DrawCentered(Graphics g, string text, TextStyle style, int y, float alpha = 1f)
    {
        var bmp = PixelFont.Render(text, style);
        PixelArt.BlitAlpha(g, bmp, (Width - bmp.Width) / 2, y, alpha);
    }

    private static void DrawRightAligned(Graphics g, string text, TextStyle style, int right, int y)
    {
        var bmp = PixelFont.Render(text, style);
        PixelArt.Blit(g, bmp, right - bmp.Width, y);
    }

    private void DrawTitle(Graphics g)
    {
        int bob = (int)MathF.Round(MathF.Sin(_time * 2.4f) * 3f);
        DrawCentered(g, "FLAPPY BIRD", LogoStyle, 104 + bob);

        foreach (var b in _titleButtons) b.Draw(g, _art);

        string best = "BEST " + CurrentBest + "   GAMES " + Settings.GamesPlayed;
        DrawCentered(g, best, SmallWhite, 356);

        PixelArt.Blit(g, Settings.Muted ? _art.SoundOff : _art.SoundOn, 266, 10);

        DrawCentered(g, "SPACE / CLICK / UP  FLAP", HintStyle, 428);
        DrawCentered(g, "P PAUSE   M SOUND   F11 FULLSCREEN", HintStyle, 442);
        DrawCentered(g, "H MODE   C BIRD   T THEME", HintStyle, 456);
        DrawCentered(g, "2026 FERHAT AKYUZ", CreditStyle, 490);
    }

    private void DrawGetReady(Graphics g)
    {
        DrawScore(g);
        DrawCentered(g, "GET READY", GetReadyStyle, 132);

        int bob = (int)MathF.Round(MathF.Sin(_time * 5f) * 3f);
        PixelArt.Blit(g, _art.TapArrow, Width / 2 + 10 - _art.TapArrow.Width / 2, 222 + bob);
        var tap = PixelFont.Render("TAP", SmallWhite);
        PixelArt.Blit(g, tap, Width / 2 + 10 - tap.Width / 2, 238 + bob);
        DrawCentered(g, "SPACE OR CLICK TO FLAP", SmallWhite, 300);
        if (_mode == GameMode.Hard) DrawCentered(g, "HARD MODE", HardTagStyle, 316);
    }

    private void DrawScore(Graphics g)
    {
        var bmp = PixelFont.Render(_score.ToString(), ScoreStyle);
        int lift = (int)MathF.Round(MathF.Sin(_scorePop * MathF.PI) * 4f);
        PixelArt.Blit(g, bmp, (Width - bmp.Width) / 2, 30 - lift);
    }

    private void DrawGameOver(Graphics g)
    {
        float t = _stateTime;

        float ta = Math.Clamp(t / 0.3f, 0f, 1f);
        int titleY = 110 - (int)MathF.Round((1f - Easing.OutBack(ta)) * 18f);
        DrawCentered(g, "GAME OVER", GameOverStyle, titleY, ta);

        float tp = Math.Clamp((t - 0.35f) / 0.45f, 0f, 1f);
        if (tp > 0f)
        {
            const int panelX = 31;
            int panelY = (int)MathF.Round(Height + 10 + (190 - (Height + 10)) * Easing.OutCubic(tp));
            PixelArt.Blit(g, _art.Panel, panelX, panelY);

            DrawRightAligned(g, _displayScore.ToString(), PanelDigitStyle, panelX + 208, panelY + 30);
            int shownBest = _countDone ? CurrentBest : _bestAtStart;
            var bestBmp = PixelFont.Render(shownBest.ToString(), PanelDigitStyle);
            PixelArt.Blit(g, bestBmp, panelX + 208 - bestBmp.Width, panelY + 72);

            if (_countDone && _newBest)
                PixelArt.Blit(g, _art.NewBadge, panelX + 208 - bestBmp.Width - _art.NewBadge.Width - 4, panelY + 74);

            if (_countDone && _medal != Medal.None)
            {
                float ma = Math.Clamp((_stateTime - _countDoneTime) / 0.15f, 0f, 1f);
                var medal = _art.MedalBitmap(_medal);
                int mx = panelX + 49 - medal.Width;
                int my = panelY + 62 - medal.Height;
                PixelArt.BlitAlpha(g, medal, mx, my, ma, 2);

                // Orijinaldeki gibi madalya üzerinde gezinen parıltı.
                int frame = Math.Clamp((int)((0.32f - _sparkleTimer) / 0.32f * _art.Sparkle.Length), 0, _art.Sparkle.Length - 1);
                var sparkle = _art.Sparkle[frame];
                PixelArt.Blit(g, sparkle,
                    panelX + 49 + (int)_sparklePos.X - sparkle.Width / 2,
                    panelY + 62 + (int)_sparklePos.Y - sparkle.Height / 2);
            }
        }

        foreach (var b in _gameOverButtons) b.Draw(g, _art);
    }

    private void DrawDemoBanner(Graphics g)
    {
        bool blink = ((int)(_time * 2f) & 1) == 0;
        DrawCentered(g, "DEMO", GetReadyStyle, 120, blink ? 1f : 0.55f);
        DrawCentered(g, "PRESS ANY KEY", SmallWhite, 154);
    }

    private void DrawPause(Graphics g)
    {
        g.FillRectangle(BrushCache.Brush(Color.Black, 0.45f), 0, 0, Width, Height);
        if (_resumeCountdown > 0f)
        {
            int n = Math.Clamp((int)MathF.Ceiling(_resumeCountdown / 0.5f), 1, 3);
            DrawCentered(g, n.ToString(), CountdownStyle, 200);
            return;
        }
        DrawCentered(g, "PAUSED", PausedStyle, 190);
        DrawCentered(g, "PRESS P OR CLICK TO RESUME", SmallWhite, 236);
        DrawCentered(g, "SCORE " + _score, SmallWhite, 252);
    }

    private void DrawToast(Graphics g)
    {
        if (_toastTime <= 0f || string.IsNullOrEmpty(_toast)) return;
        float alpha = Math.Clamp(_toastTime / 0.3f, 0f, 1f);
        int rise = (int)MathF.Round((1.3f - _toastTime) * 8f);
        int y = _state == GameState.Title ? 384 : 150;
        DrawCentered(g, _toast, ToastStyle, y - rise, alpha);
    }
}

/// <summary>Animasyon yumuşatma fonksiyonları.</summary>
internal static class Easing
{
    public static float OutCubic(float t)
    {
        float u = 1f - t;
        return 1f - u * u * u;
    }

    public static float OutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
