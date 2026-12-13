using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vladmiro.Core;
using Vladmiro.Systems.BossPatterns;

namespace Vladmiro.Entities;

public abstract class Entity : IUpdatable, IRenderable
{
    public Guid Id { get; } = Guid.NewGuid();
    public Vector2 Position { get; set; }
    public Vector2 Velocity { get; set; }
    public float Rotation { get; set; }
    public float Scale { get; set; } = 1f;
    public Color Tint { get; set; } = Color.White;
    public bool IsActive { get; set; } = true;
    public bool IsVisible { get; set; } = true;
    public int RenderLayer { get; set; }
    public int BoundWidth { get; set; } = 32;
    public int BoundHeight { get; set; } = 32;
    public Rectangle Bounds => new(
        (int)(Position.X - BoundWidth / 2),
        (int)(Position.Y - BoundHeight / 2),
        BoundWidth,
        BoundHeight);
    public Dictionary<string, object> Tags { get; } = new();
    public EntityType Type { get; protected set; }
    public float Health { get; set; }
    public float MaxHealth { get; set; }
    public bool IsPlayer { get; set; }
    public bool IsEnemy { get; set; }
    public bool IsCollectible { get; set; }
    public bool IsBoss { get; set; }
    public int ContactDamage { get; set; }
    public float InvincibilityTime { get; set; }

    public Vector2 Facing { get; set; } = Vector2.UnitX;

    public virtual void Update(GameContext context, float dt)
    {
        if (InvincibilityTime > 0) InvincibilityTime -= dt;

        Position += Velocity * dt;
    }

    public virtual void Draw(GameContext context, SpriteBatch batch)
    {
        if (!IsVisible || context.PixelTexture == null) return;

        var shakeOffset = context.GetScreenShakeOffset();
        var drawPos = Position + shakeOffset;

        batch.Draw(context.PixelTexture,
            new Rectangle((int)drawPos.X - Bounds.Width / 2, (int)drawPos.Y - Bounds.Height / 2, Bounds.Width, Bounds.Height),
            null, Tint, Rotation, Vector2.Zero, SpriteEffects.None, 0);
    }

    public virtual void OnCollision(Entity other, GameContext context) { }
    public virtual void OnDamage(float amount, GameContext context)
    {
        if (IsPlayer)
        {
            context.Shield = Math.Max(0, context.Shield - amount);
            Health = context.Shield;
            return;
        }
        Health -= amount;
        if (Health <= 0 && MaxHealth > 0) OnDeath(context);
    }
    public virtual void OnDeath(GameContext context) { IsActive = false; }
}

public enum EntityType
{
    Player,
    Rival,
    Boss,
    Part,
    Obstacle,
    Particle,
    Effect
}

public sealed class PlayerEntity : Entity
{
    public ChairType ChairType { get; set; }
    public ChairStats Stats { get; set; }
    public float DashCooldown { get; set; }
    public float DashTime { get; set; }
    public float GraceTime { get; set; }
    public bool IsDrifting { get; set; }
    public SynergyType ActiveSynergy { get; set; }
    public Dictionary<PartSlot, Part> EquippedParts { get; } = new();

    public PlayerEntity()
    {
        Type = EntityType.Player;
        IsPlayer = true;
        RenderLayer = 10;
        BoundWidth = 44; BoundHeight = 44;
        Health = 100;
        MaxHealth = 100;
    }

    public override void Update(GameContext context, float dt)
    {
        // Position is integrated by PhysicsSystem (with collision steps); do not call base.Update here.
        if (InvincibilityTime > 0) InvincibilityTime -= dt;

        DashCooldown = Math.Max(0, DashCooldown - dt);
        DashTime = Math.Max(0, DashTime - dt);
        GraceTime = Math.Max(0, GraceTime - dt);

        Health = context.Shield;
        MaxHealth = context.MaxShield;
    }
}

public sealed class RivalEntity : Entity
{
    public int Stage { get; set; }
    public string Variant { get; set; } = "";
    public float Aggression { get; set; } = 1f;
    public Vector2 TargetPosition { get; set; }

    public RivalEntity()
    {
        Type = EntityType.Rival;
        IsEnemy = true;
        RenderLayer = 5;
        BoundWidth = 36; BoundHeight = 36;
        Health = 1;
        MaxHealth = 1;
        ContactDamage = 10;
    }

    public override void Update(GameContext context, float dt)
    {
        base.Update(context, dt);

        if (context.Entities.OfType<PlayerEntity>().FirstOrDefault() is { } player)
        {
            var delta = player.Position - Position;
            var dist = delta.Length();

            if (dist > 24)
            {
                var speed = (45 + Stage * 15) * Aggression;
                Velocity = Vector2.Normalize(delta) * speed;
            }
            else
            {
                Velocity = Vector2.Zero;
                if (player.GraceTime <= 0 && player.DashTime <= 0 && player.InvincibilityTime <= 0)
                {
                    player.OnDamage(ContactDamage, context);
                    player.GraceTime = 1f;
                    player.InvincibilityTime = 0.5f;
                }
            }
        }
    }
}

public sealed class BossEntity : Entity
{
    public int Phase { get; set; } = 1;
    public int MaxPhases { get; set; } = 3;
    public float PhaseClock { get; set; }
    public BossPattern? CurrentPattern { get; set; }
    public List<BossPattern> Patterns { get; } = new();
    public Vector2 CenterPosition { get; set; }
    public float OrbitRadius { get; set; } = 300f;
    public float OrbitSpeed { get; set; } = 0.4f;

    public BossEntity()
    {
        Type = EntityType.Boss;
        IsEnemy = true;
        IsBoss = true;
        RenderLayer = 8;
        BoundWidth = 72; BoundHeight = 72;
        Health = 300;
        MaxHealth = 300;
        ContactDamage = 20;
    }

    public override void Update(GameContext context, float dt)
    {
        base.Update(context, dt);

        PhaseClock += dt;

        // Orbit pattern
        var angle = PhaseClock * (OrbitSpeed + Phase * 0.2f);
        Position = CenterPosition + new Vector2(
            MathF.Cos(angle) * OrbitRadius,
            MathF.Sin(angle * 0.7f) * (OrbitRadius * 0.6f)
        );

        // Phase transitions
        var targetPhase = 1 + Math.Min(MaxPhases - 1, (int)(PhaseClock / 15f));
        if (targetPhase != Phase)
        {
            Phase = targetPhase;
            SwitchPattern(context);
            context.TriggerScreenShake(10f, 0.5f);
        }

        // Pattern behavior
        CurrentPattern?.Update(this, context, dt);

        // Damage player on contact
        if (context.Entities.OfType<PlayerEntity>().FirstOrDefault() is { } player)
        {
            if (Vector2.Distance(Position, player.Position) < 35 && player.GraceTime <= 0 && player.DashTime <= 0)
            {
                player.OnDamage(ContactDamage, context);
                player.GraceTime = 1f;
                player.InvincibilityTime = 0.5f;
            }
        }
    }

    private void SwitchPattern(GameContext context)
    {
        if (Patterns.Count > 0)
        {
            CurrentPattern = Patterns[Math.Min(Phase - 1, Patterns.Count - 1)];
            CurrentPattern.OnEnter(this, context);
        }
    }
}

public sealed class PartEntity : Entity
{
    public Part PartData { get; set; }
    public float BobOffset { get; set; }
    public float BobSpeed { get; set; } = 2f;
    public float BobAmplitude { get; set; } = 4f;

    public PartEntity()
    {
        Type = EntityType.Part;
        IsCollectible = true;
        RenderLayer = 3;
        BoundWidth = 24; BoundHeight = 24;
        Health = 1;
        MaxHealth = 1;
    }

    public override void Update(GameContext context, float dt)
    {
        base.Update(context, dt);

        BobOffset += dt * BobSpeed;
        Position = new Vector2(Position.X, Position.Y + MathF.Sin(BobOffset) * BobAmplitude * dt * 10);

        // Check collection
        if (context.Entities.OfType<PlayerEntity>().FirstOrDefault() is { } player)
        {
            if (Vector2.Distance(Position, player.Position) < 22)
            {
                OnCollected(player, context);
            }
        }
    }

    private void OnCollected(PlayerEntity player, GameContext context)
    {
        context.Score++;
        context.AddEntity(new CollectEffectEntity(Position, PartData));
        IsActive = false;

        // Play collect sound
        if (context.LogAction != null)
            context.LogAction($"Collected {PartData.Name}");
    }
}

public sealed class ObstacleEntity : Entity
{
    public ObstacleEntity()
    {
        Type = EntityType.Obstacle;
        RenderLayer = 2;
        BoundWidth = 32; BoundHeight = 32;
        Health = float.MaxValue;
        MaxHealth = float.MaxValue;
    }
}

public sealed class CollectEffectEntity : Entity
{
    private float _lifeTime = 1f;
    private readonly Part _partData;

    public CollectEffectEntity(Vector2 position, Part partData)
    {
        Type = EntityType.Effect;
        Position = position;
        RenderLayer = 15;
        _partData = partData;
        BoundWidth = 32; BoundHeight = 32;
    }

    public override void Update(GameContext context, float dt)
    {
        _lifeTime -= dt;
        if (_lifeTime <= 0) IsActive = false;

        // Float up and fade
        Position += new Vector2(0, -30f * dt);
        Tint = Color.Lerp(Color.Transparent, Color.Gold, _lifeTime);
    }

    public override void Draw(GameContext context, SpriteBatch batch)
    {
        if (!IsVisible || context.PixelTexture == null) return;

        var shakeOffset = context.GetScreenShakeOffset();
        var drawPos = Position + shakeOffset;

        // Draw part name
        if (context.Fonts.TryGetValue("small", out var font))
        {
            font.DrawString(batch, _partData.Name, drawPos + new Vector2(0, -20), Tint);
        }
    }
}

public sealed class Particle : IUpdatable, IRenderable
{
    public Vector2 Position { get; set; }
    public Vector2 Velocity { get; set; }
    public Color Color { get; set; } = Color.White;
    public Color EndColor { get; set; } = Color.Transparent;
    public float LifeTime { get; set; }
    public float MaxLifeTime { get; set; }
    public float Size { get; set; } = 4f;
    public float EndSize { get; set; } = 0f;
    public float Rotation { get; set; }
    public float RotationSpeed { get; set; }
    public bool UseGravity { get; set; }
    public float Gravity { get; set; } = 200f;
    public int RenderLayer { get; set; } = 20;
    public bool IsActive { get; set; } = true;

    public void Update(GameContext context, float dt)
    {
        LifeTime -= dt;
        if (LifeTime <= 0) { IsActive = false; return; }

        var t = 1f - LifeTime / MaxLifeTime;

        Position += Velocity * dt;
        Velocity *= 0.98f; // drag

        if (UseGravity)
            Velocity += new Vector2(0, Gravity * dt);

        Rotation += RotationSpeed * dt;
    }

    public void Draw(GameContext context, SpriteBatch batch)
    {
        if (!IsActive || context.PixelTexture == null) return;

        var t = 1f - LifeTime / MaxLifeTime;
        var color = Color.Lerp(Color, EndColor, t);
        var size = Size + (EndSize - Size) * t;

        var shakeOffset = context.GetScreenShakeOffset();
        var drawPos = Position + shakeOffset;

        var rect = new Rectangle(
            (int)drawPos.X - (int)(size / 2),
            (int)drawPos.Y - (int)(size / 2),
            (int)size,
            (int)size
        );

        batch.Draw(context.PixelTexture, rect, null, color, Rotation, Vector2.Zero, SpriteEffects.None, 0);
    }
}