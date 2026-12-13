using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vladmiro.Core;
using Vladmiro.Systems;
using Vladmiro.Entities;
using Vladmiro.Content;

namespace Vladmiro;

public sealed class ArcadeGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private Texture2D _pixelTexture = null!;
    private DebugTextFont _fontNormal = null!;
    private DebugTextFont _fontSmall = null!;
    private DebugTextFont _fontTitle = null!;

    private readonly GameContext _context = new();
    private readonly InputSystem _inputSystem = new();
    private readonly PhysicsSystem _physicsSystem = new();
    private readonly RenderingSystem _renderingSystem = new();
    private readonly AudioSystem _audioSystem = new();
    private readonly List<ISystem> _systems = new();

    public ArcadeGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 960,
            PreferredBackBufferHeight = 540,
            SynchronizeWithVerticalRetrace = true
        };
        IsMouseVisible = true;
        Window.Title = "Rodas em Chamas";
        Window.AllowUserResizing = true;

        _systems.Add(_inputSystem);
        _systems.Add(_physicsSystem);
        _systems.Add(_audioSystem);
        _systems.Add(_renderingSystem);
        _systems.Sort((a, b) => b.Priority.CompareTo(a.Priority));
    }

    protected override void Initialize()
    {
        _context.GraphicsDevice = GraphicsDevice;
        _context.LogAction = msg => System.Diagnostics.Debug.WriteLine($"[RodasEmChamas] {msg}");

        _renderingSystem.Initialize(GraphicsDevice);
        _audioSystem.Initialize(_context);

        _fontNormal = new DebugTextFont(GraphicsDevice, scale: 2);
        _fontSmall = new DebugTextFont(GraphicsDevice, scale: 1);
        _fontTitle = new DebugTextFont(GraphicsDevice, scale: 4);
        _context.Fonts["normal"] = _fontNormal;
        _context.Fonts["small"] = _fontSmall;
        _context.Fonts["title"] = _fontTitle;

        _context.State = GameState.MainMenu;
        _context.RequestQuit = Exit;
        _context.ToggleFullScreen = () =>
        {
            _graphics.ToggleFullScreen();
            _context.IsFullScreen = _graphics.IsFullScreen;
        };
        _context.Progression = Progression.Load();
        _context.CurrentChairStats = GameContent.ChairStats[0];

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixelTexture = new Texture2D(GraphicsDevice, 1, 1);
        _pixelTexture.SetData(new[] { Color.White });

        _context.SpriteBatch = _spriteBatch;
        _context.PixelTexture = _pixelTexture;
        _context.Content = Content;

        _audioSystem.LoadContent(_context);
    }

    protected override void Update(GameTime gameTime)
    {
        float dt = Math.Min((float)gameTime.ElapsedGameTime.TotalSeconds, 0.05f);
        _context.GameTime += dt;

        if (_context.State == GameState.Playing || _context.State == GameState.Reward)
        {
            _context.StageTime += dt;
            _context.Progression.TotalPlayTimeSeconds = (int)_context.GameTime;
        }

        foreach (var system in _systems)
            system.Update(_context, dt);

        HandleStateTransitions();

        base.Update(gameTime);
    }

    private void HandleStateTransitions()
    {
        if (_context.State == GameState.Playing)
        {
            var rivalsRemaining = _context.Entities.OfType<RivalEntity>().Count(r => r.IsActive);
            var bossActive = _context.BossActive && _context.BossEntity?.IsActive == true;

            if (rivalsRemaining == 0 && !bossActive)
            {
                _context.State = GameState.Reward;
                _context.RewardOffers = GameContent.GenerateRewardOffers(_context.Rng, _context.CurrentStage, _context.EquippedParts);
                _context.RewardChoice = -1;
                _audioSystem.OnReward(_context);
            }

            if (_context.Shield <= 0)
            {
                _context.State = GameState.GameOver;
                _context.Progression.HighestScore = Math.Max(_context.Progression.HighestScore, _context.Score);
                _context.Progression.HighestStageReached = Math.Max(_context.Progression.HighestStageReached, _context.CurrentStage);
                _context.Progression.Save();
                _audioSystem.OnGameOver(_context);
            }
        }

        if (_context.State == GameState.Victory)
        {
            _context.Progression.HighestScore = Math.Max(_context.Progression.HighestScore, _context.Score);
            _context.Progression.Save();
        }

        Window.Title = _context.State switch
        {
            GameState.MainMenu => "Rodas em Chamas — Menu Principal",
            GameState.Garage => $"Garagem | {GameContent.ChairNames[(int)_context.SelectedChair]} | Engrenagens {_context.Progression.GoldenGears}",
            GameState.Playing => $"Rodas em Chamas | {GameContent.Biomes[_context.CurrentStage - 1].Name} | Integridade {_context.Shield:0} | Parafusos {_context.Score}",
            GameState.Reward => "Escolha sua recompensa",
            _ => "Rodas em Chamas"
        };
    }

    protected override void Draw(GameTime gameTime)
    {
        _renderingSystem.Draw(_context, _spriteBatch);
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _audioSystem.StopMusic();
        _pixelTexture?.Dispose();
        _spriteBatch?.Dispose();
        _fontNormal?.Dispose();
        _fontSmall?.Dispose();
        _fontTitle?.Dispose();
        base.UnloadContent();
    }
}
