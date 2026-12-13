using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Content;
using Vladmiro.Core;
using Vladmiro.Entities;

namespace Vladmiro.Core;

public sealed class GameContext
{
    public GameState State { get; set; } = GameState.MainMenu;
    public ChairType SelectedChair { get; set; } = ChairType.Common;
    public int CurrentStage { get; set; } = 1;
    public int Score { get; set; } = 0;
    public float Shield { get; set; } = 100f;
    public float MaxShield { get; set; } = 100f;
    public Vector2 PlayerPosition { get; set; }
    public Vector2 PlayerVelocity { get; set; }
    public Vector2 PlayerFacing { get; set; } = Vector2.UnitX;
    public float DashCooldown { get; set; }
    public float DashTime { get; set; }
    public float GraceTime { get; set; }
    public float ScreenShakeIntensity { get; set; }
    public float ScreenShakeTime { get; set; }
    public ChairStats CurrentChairStats { get; set; }
    public Dictionary<PartSlot, Part> EquippedParts { get; } = new();
    public List<Part> AvailableParts { get; } = new();
    public Part[] RewardOffers { get; set; } = Array.Empty<Part>();
    public int RewardChoice { get; set; } = -1;
    public bool IsDrifting { get; set; }
    public SynergyType ActiveSynergy { get; set; } = SynergyType.None;
    public BiomeType CurrentBiome { get; set; }
    public Progression Progression { get; set; } = new();
    public Random Rng { get; } = new();
    public ContentManager Content { get; set; } = null!;
    public GraphicsDevice GraphicsDevice { get; set; } = null!;
    public SpriteBatch SpriteBatch { get; set; } = null!;
    public Texture2D PixelTexture { get; set; } = null!;
    public Dictionary<string, Texture2D> Textures { get; } = new();
    public Dictionary<string, DebugTextFont> Fonts { get; } = new();
    public KeyboardState CurrentKeyboard { get; set; }
    public KeyboardState PreviousKeyboard { get; set; }
    public MouseState CurrentMouse { get; set; }
    public MouseState PreviousMouse { get; set; }
    public Action? RequestQuit { get; set; }
    public Action? ToggleFullScreen { get; set; }
    public GamePadState CurrentGamepad { get; set; }
    public GamePadState PreviousGamepad { get; set; }
    public List<Entity> Entities { get; } = new();
    public List<Entity> EntitiesToAdd { get; } = new();
    public List<Entity> EntitiesToRemove { get; } = new();
    public List<Particle> Particles { get; } = new();
    public float GameTime { get; set; }
    public float StageTime { get; set; }
    public bool BossActive { get; set; }
    public BossEntity? BossEntity { get; set; }
    public int BossPhase { get; set; }
    public float BossClock { get; set; }
    public Rectangle WorldBounds { get; set; } = new(15, 15, 930, 510);
    public List<Rectangle> Obstacles { get; } = new();
    public Action<string>? LogAction { get; set; }
    public bool DebugMode { get; set; }
    public int MenuSelection { get; set; } // index into the current menu page (main/pause)
    public bool SoundMuted { get; set; }
    public bool IsFullScreen { get; set; }
    public bool ControlsFromPause { get; set; }
    public float MasterVolume { get; set; } = 1f;
    public float SfxVolume { get; set; } = 1f;
    public float MusicVolume { get; set; } = 1f;

    public bool IsKeyPressed(Keys key) => CurrentKeyboard.IsKeyDown(key) && PreviousKeyboard.IsKeyUp(key);
    public bool IsKeyDown(Keys key) => CurrentKeyboard.IsKeyDown(key);
    public bool IsButtonPressed(Buttons button) => CurrentGamepad.IsButtonDown(button) && PreviousGamepad.IsButtonUp(button);
    public bool IsButtonDown(Buttons button) => CurrentGamepad.IsButtonDown(button);
    public Vector2 GetGamepadLeftStick() => CurrentGamepad.ThumbSticks.Left;

    public void AddEntity(Entity entity) => EntitiesToAdd.Add(entity);
    public void RemoveEntity(Entity entity) => EntitiesToRemove.Add(entity);
    public void AddParticle(Particle particle) => Particles.Add(particle);
    public void TriggerScreenShake(float intensity, float duration)
    {
        ScreenShakeIntensity = Math.Max(ScreenShakeIntensity, intensity);
        ScreenShakeTime = Math.Max(ScreenShakeTime, duration);
    }

    public void ApplyScreenShake(float dt)
    {
        if (ScreenShakeTime > 0)
        {
            ScreenShakeTime -= dt;
            if (ScreenShakeTime <= 0) ScreenShakeIntensity = 0;
        }
    }

    public Vector2 GetScreenShakeOffset()
    {
        if (ScreenShakeTime <= 0) return Vector2.Zero;
        var angle = Rng.NextSingle() * MathF.PI * 2;
        var strength = ScreenShakeIntensity * (ScreenShakeTime / 0.5f);
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * strength;
    }
}
