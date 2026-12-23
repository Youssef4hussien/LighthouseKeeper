using OpenTK.Mathematics;

namespace LighthouseKeeper;

public enum GameState { Menu, Playing, Paused, GameOver }

/// <summary>
/// Owns every game object and runs the game rules: states, spawning, beam detection, collisions,
/// docking, weather effects, score, lives and difficulty. Rendering of each object is delegated to the
/// object itself; UI drawing is delegated to UIManager.
/// </summary>
public sealed class GameManager
{
    public const int StartingLives = 3;

    private readonly Renderer2D _r;
    private readonly VectorFont _font = new VectorFont();
    private readonly UIManager _ui;
    private readonly MenuScene _menu = new MenuScene();
    private readonly Random _rng = new Random(99);

    private readonly Ocean _ocean = new Ocean();
    private readonly Island _island;
    private readonly Lighthouse _lighthouse;
    private readonly Harbor _harbor = new Harbor();
    private readonly List<Rock> _rocks = new List<Rock>();
    private readonly List<CircleObstacle> _obstacles = new List<CircleObstacle>();
    private readonly List<Ship> _ships = new List<Ship>();
    private readonly List<Cloud> _clouds = new List<Cloud>();
    private readonly WeatherSystem _weather = new WeatherSystem();
    private readonly ParticleSystem _particles = new ParticleSystem();
    private readonly ShipSpawner _spawner = new ShipSpawner();

    private float _time;
    private float _shake;
    private int _lastLevel;
    private float _statusTimer;

    public GameState State { get; private set; } = GameState.Menu;
    public bool QuitRequested { get; private set; }

    public int Score { get; private set; }
    public int Lives { get; private set; } = StartingLives;
    public int ShipsDocked { get; private set; }
    public int ShipsLost { get; private set; }
    public int Level { get; private set; }
    public int BestScore { get; private set; }
    public float ElapsedTime { get; private set; }
    public string GameOverReason { get; private set; } = "";
    public string StatusText { get; private set; } = "";
    public Color4 StatusColor { get; private set; } = Col.UiText;
    public float StatusAlpha => Math.Clamp(_statusTimer / 0.6f, 0f, 1f);

    public WeatherSystem Weather => _weather;
    public Lighthouse Lighthouse => _lighthouse;
    public int ShipsOnScreen
    {
        get
        {
            int n = 0;
            foreach (Ship s in _ships) if (s.State == ShipState.Sailing) n++;
            return n;
        }
    }

    public GameManager(Renderer2D renderer)
    {
        _r = renderer;
        _ui = new UIManager(_font);

        _island = new Island(new Vector2(560f, 360f), 74f);
        _lighthouse = new Lighthouse(_island.Position);

        // Fixed rock layout leaves a safe channel to the harbour (checked by the steering code).
        AddRock(250, 300, 34); AddRock(270, 470, 28); AddRock(430, 210, 30); AddRock(420, 520, 36);
        AddRock(720, 215, 26); AddRock(730, 505, 32); AddRock(850, 285, 30); AddRock(880, 440, 26);
        AddRock(940, 205, 28); AddRock(960, 530, 34); AddRock(150, 150, 24); AddRock(180, 590, 30);
        AddRock(600, 120, 26); AddRock(560, 610, 28);
        _obstacles.Add(new CircleObstacle(_island.Position, _island.CollisionRadius));

        for (int i = 0; i < 9; i++)
            _clouds.Add(new Cloud(_rng, _rng.NextFloat(-200f, 1400f), _rng.NextFloat(80f, 640f), _rng.NextFloat(0.8f, 1.6f), _rng.NextFloat(6f, 18f)));
    }

    private void AddRock(float x, float y, float radius)
    {
        var rock = new Rock(new Vector2(x, y), radius, _rocks.Count * 31 + 5);
        _rocks.Add(rock);
        _obstacles.Add(new CircleObstacle(rock.Position, rock.CollisionRadius));
    }

    // ================================================================== game flow

    private void StartGame()
    {
        Score = 0;
        Lives = StartingLives;
        ShipsDocked = 0;
        ShipsLost = 0;
        Level = 0;
        _lastLevel = 0;
        ElapsedTime = 0f;
        GameOverReason = "";
        _ships.Clear();
        _particles.Clear();
        _weather.Reset();
        _lighthouse.Reset();
        _spawner.Reset();
        _shake = 0f;
        SetStatus("GUIDE THE SHIPS TO THE HARBOR!", Col.Gold, 4f);
        State = GameState.Playing;
    }

    private void SetStatus(string text, Color4 color, float seconds = 3f)
    {
        StatusText = text;
        StatusColor = color;
        _statusTimer = seconds;
    }

    // ================================================================== update

    public void Update(float dt, InputManager input)
    {
        _time += dt;

        switch (State)
        {
            case GameState.Menu:
                _menu.Update(dt);
                if (input.EscapePressed) QuitRequested = true;
                else if (input.StartPressed) StartGame();
                break;

            case GameState.Playing:
                if (input.EscapePressed) { State = GameState.Menu; break; }
                if (input.RestartPressed) { StartGame(); break; }
                if (input.PausePressed) { State = GameState.Paused; break; }
                UpdatePlaying(dt, input);
                break;

            case GameState.Paused:
                if (input.EscapePressed) State = GameState.Menu;
                else if (input.RestartPressed) StartGame();
                else if (input.PausePressed) State = GameState.Playing;
                break;

            case GameState.GameOver:
                UpdateAmbient(dt);
                _lighthouse.Update(dt, input, _weather);
                _lighthouse.Beam.UpdateEffects(dt, false, false);
                foreach (Ship s in _ships) s.Update(dt, _obstacles, _harbor, Vector2.Zero, 1f, 1f);
                _ships.RemoveAll(s => s.IsFinished);
                if (input.EscapePressed) State = GameState.Menu;
                else if (input.RestartPressed || input.StartPressed) StartGame();
                break;
        }
    }

    /// <summary>Animations that keep running regardless of the rules (sea, clouds, weather, particles).</summary>
    private void UpdateAmbient(float dt)
    {
        _ocean.Update(dt);
        _weather.Update(dt, Level);
        foreach (Cloud c in _clouds) c.Update(dt, _weather.Wind);
        _particles.Update(dt);
        _statusTimer = MathF.Max(0f, _statusTimer - dt);
        _shake = MathF.Max(0f, _shake - dt * 2.5f);
    }

    private void UpdatePlaying(float dt, InputManager input)
    {
        ElapsedTime += dt;

        // DIFFICULTY: a new level every 25 seconds -> more ships, faster ships, nastier weather.
        Level = (int)(ElapsedTime / 25f);
        if (Level > _lastLevel)
        {
            _lastLevel = Level;
            SetStatus($"LEVEL {Level + 1} - MORE TRAFFIC!", Col.Gold);
        }

        UpdateAmbient(dt);
        if (_weather.ChangedThisFrame)
            SetStatus($"WEATHER CHANGING: {_weather.Name}", _weather.Current == WeatherType.Storm ? Col.UiBad : Col.UiWarn);

        _lighthouse.Update(dt, input, _weather);

        // ---- Feature 1: ship / beam detection
        bool anyLit = false;
        foreach (Ship ship in _ships)
        {
            if (ship.State != ShipState.Sailing) { ship.IsLit = false; continue; }
            bool lit = _lighthouse.Beam.Contains(ship.Position, ship.CollisionRadius);
            if (lit && !ship.IsLit)
            {
                _particles.AddRing(ship.Position, Col.BeamHot, 55f, 0.6f, 3f);
                _particles.Burst(ship.Position, 10, Col.Gold, 40f, 110f, 0.7f, 5f);
            }
            if (lit && _rng.NextDouble() < dt * 28.0)
                _particles.Sparkle(ship.Position, ship.Length * 0.6f, Col.BeamHot);
            ship.IsLit = lit;
            anyLit |= lit;
        }
        _lighthouse.Beam.UpdateEffects(dt, input.FocusHeld, anyLit);

        // ---- spawning
        Ship spawned = _spawner.Update(dt, Level, _ships, _rocks);
        if (spawned != null) _ships.Add(spawned);

        // ---- ships, collisions, docking, time-outs
        float speedScale = ShipSpawner.SpeedScaleForLevel(Level);
        foreach (Ship ship in _ships)
        {
            ship.Update(dt, _obstacles, _harbor, _weather.Wind, _weather.GuidanceDecayMultiplier, speedScale);
            if (ship.State != ShipState.Sailing) continue;

            CollisionResult result = CollisionManager.Test(ship, _obstacles, _harbor);
            if (result == CollisionResult.HitObstacle) OnWreck(ship);
            else if (result == CollisionResult.Docked) OnDocked(ship);
            else if (ship.TimeLeft <= 0f) OnTimeout(ship);
        }
        _ships.RemoveAll(s => s.IsFinished);

        if (Lives <= 0)
        {
            BestScore = Math.Max(BestScore, Score);
            State = GameState.GameOver;
        }
    }

    private void OnDocked(Ship ship)
    {
        ship.MarkDocked();
        ShipsDocked++;
        float bonus = 1f + 0.5f * Math.Clamp(ship.TimeLeft / ship.TimeLimit, 0f, 1f);
        int points = (int)MathF.Round(ship.Points * bonus / 10f) * 10;
        Score += points;
        _particles.Burst(ship.Position, 26, Col.Rgb(120, 255, 160), 40f, 160f, 1.0f, 6f);
        _particles.AddRing(ship.Position, Col.Rgb(120, 255, 160), 80f, 0.9f, 3f);
        _particles.AddPopup(ship.Position + new Vector2(0, 30), $"+{points}", Col.UiGood);
        SetStatus($"SHIP DOCKED SAFELY! +{points}", Col.UiGood);

        if (ShipsDocked % 5 == 0)
        {
            Score += 250;
            _particles.AddPopup(ship.Position + new Vector2(0, 62), "MILESTONE +250", Col.Gold);
            SetStatus($"MILESTONE: {ShipsDocked} SHIPS GUIDED HOME! +250", Col.Gold, 4f);
        }
    }

    private void OnWreck(Ship ship)
    {
        ship.MarkWrecked();
        Lives--;
        ShipsLost++;
        GameOverReason = "A SHIP WAS WRECKED ON THE ROCKS";
        _particles.Burst(ship.Position, 44, Col.Rgb(255, 150, 50), 50f, 230f, 1.1f, 7f);
        _particles.Burst(ship.Position, 22, Col.Rgb(80, 56, 40), 30f, 150f, 1.6f, 5f, additive: false);
        _particles.AddRing(ship.Position, Col.Rgb(255, 90, 60), 100f, 0.9f, 4f);
        _particles.AddPopup(ship.Position + new Vector2(0, 30), "WRECKED!", Col.UiBad);
        _shake = 1f;
        SetStatus(Lives > 0 ? "SHIP WRECKED ON THE ROCKS! -1 LIFE" : "SHIP WRECKED ON THE ROCKS!", Col.UiBad, 4f);
    }

    private void OnTimeout(Ship ship)
    {
        ship.MarkTimedOut();
        Lives--;
        ShipsLost++;
        GameOverReason = "A SHIP RAN OUT OF TIME";
        _particles.AddRing(ship.Position, Col.UiWarn, 70f, 0.9f, 3f);
        _particles.AddPopup(ship.Position + new Vector2(0, 30), "LOST AT SEA", Col.UiWarn);
        SetStatus(Lives > 0 ? "A SHIP RAN OUT OF TIME! -1 LIFE" : "A SHIP RAN OUT OF TIME!", Col.UiWarn, 4f);
    }

    // ================================================================== draw

    public void Draw()
    {
        switch (State)
        {
            case GameState.Menu:
                _menu.Draw(_r, _font);
                _ui.DrawMenu(_r, BestScore, _time);
                break;

            case GameState.Playing:
                DrawWorld();
                _ui.DrawHud(_r, this, _time);
                break;

            case GameState.Paused:
                DrawWorld();
                _ui.DrawHud(_r, this, _time);
                _ui.DrawPause(_r);
                break;

            case GameState.GameOver:
                DrawWorld();
                _ui.DrawHud(_r, this, _time);
                _ui.DrawGameOver(_r, this, _time);
                break;
        }
    }

    private void DrawWorld()
    {
        // screen shake: a small random TRANSLATION of the whole world
        Vector2 shake = _shake > 0f
            ? new Vector2(_rng.NextFloat(-1f, 1f), _rng.NextFloat(-1f, 1f)) * (9f * _shake)
            : Vector2.Zero;
        _r.Push(Transform2D.Translate(shake.X, shake.Y));

        _ocean.Draw(_r, _weather.WaveFactor);
        _harbor.Draw(_r, _font, _time);
        _ocean.DrawBuoys(_r);
        foreach (Rock rock in _rocks) rock.Draw(_r, _time);
        _island.Draw(_r, _time);

        foreach (Ship ship in _ships) ship.Draw(_r, _time, _weather.ShipVisibility);

        _lighthouse.Beam.Draw(_r);
        _lighthouse.Draw(_r, _time);
        _particles.Draw(_r, _font);

        for (int i = 0; i < _clouds.Count; i++)
        {
            float density = Math.Clamp(_weather.Cloudiness * _clouds.Count - i * 0.8f, 0f, 1f);
            _clouds[i].Draw(_r, density);
        }
        _weather.DrawRain(_r);
        _weather.DrawFog(_r);
        DrawVignette();
        _weather.DrawLightning(_r);

        _r.Pop();
    }

    private void DrawVignette()
    {
        const float W = Camera.VirtualWidth, H = Camera.VirtualHeight;
        Color4 dark = new Color4(0.01f, 0.02f, 0.06f, 0.55f);
        Color4 none = new Color4(0.01f, 0.02f, 0.06f, 0f);
        _r.HorizontalGradient(0, 0, 220, H, dark, none);
        _r.HorizontalGradient(W - 220, 0, 220, H, none, dark);
        _r.VerticalGradient(0, 0, W, 130, dark, none);
        _r.VerticalGradient(0, H - 130, W, 130, none, dark);
    }
}
