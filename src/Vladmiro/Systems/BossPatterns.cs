using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vladmiro.Core;
using Vladmiro.Entities;

namespace Vladmiro.Systems.BossPatterns;

public abstract class BossPattern
{
    public virtual void OnEnter(BossEntity boss, GameContext context) { }
    public virtual void OnExit(BossEntity boss, GameContext context) { }
    public abstract void Update(BossEntity boss, GameContext context, float dt);
}

public sealed class OrbitPattern : BossPattern
{
    private float _timer;
    private int _spawnCount;

    public override void Update(BossEntity boss, GameContext context, float dt)
    {
        _timer += dt;

        // Spawn orbiting projectiles
        if (_timer > 1.5f && _spawnCount < 8)
        {
            _timer = 0;
            _spawnCount++;

            var angle = _spawnCount * MathF.PI * 2 / 8;
            var pos = boss.Position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 100f;

            context.AddEntity(new OrbitProjectileEntity(pos, boss.Position, angle));
        }

        // Reset spawn count periodically
        if (_timer > 10f)
        {
            _spawnCount = 0;
        }
    }
}

public sealed class ChargePattern : BossPattern
{
    private float _chargeTimer;
    private bool _charging;
    private Vector2 _chargeTarget;
    private Vector2 _chargeStart;

    public override void OnEnter(BossEntity boss, GameContext context)
    {
        _chargeTimer = 0;
        _charging = false;
    }

    public override void Update(BossEntity boss, GameContext context, float dt)
    {
        if (context.Entities.OfType<PlayerEntity>().FirstOrDefault() is not { } player) return;

        _chargeTimer += dt;

        if (!_charging && _chargeTimer > 3f)
        {
            // Start charge
            _charging = true;
            _chargeStart = boss.Position;
            _chargeTarget = player.Position;
            _chargeTimer = 0;

            // Telegraph
            context.TriggerScreenShake(5f, 1f);

            for (int i = 0; i < 10; i++)
            {
                context.AddParticle(new Entities.Particle
                {
                    Position = boss.Position,
                    Velocity = new Vector2(context.Rng.NextSingle() - 0.5f, context.Rng.NextSingle() - 0.5f) * 50f,
                    Color = Color.Yellow,
                    EndColor = Color.Transparent,
                    LifeTime = 1f,
                    MaxLifeTime = 1f,
                    Size = 8f,
                    EndSize = 0f
                });
            }
        }
        else if (_charging)
        {
            if (_chargeTimer < 0.5f)
            {
                // Dash toward target
                var dir = Vector2.Normalize(_chargeTarget - _chargeStart);
                boss.Velocity = dir * 800f;
                _chargeTimer += dt;
            }
            else
            {
                // End charge
                _charging = false;
                boss.Velocity = Vector2.Zero;
                _chargeTimer = 0;
                context.TriggerScreenShake(10f, 0.3f);

                // Shockwave
                for (int i = 0; i < 16; i++)
                {
                    float angle = i * MathF.PI * 2 / 16;
                    context.AddEntity(new ShockwaveEntity(boss.Position, angle));
                }
            }
        }
    }
}

public sealed class SprayPattern : BossPattern
{
    private float _timer;
    private int _burstCount;
    private const int BurstsPerPhase = 3;
    private const float BurstInterval = 0.1f;
    private const float PhaseInterval = 4f;

    public override void Update(BossEntity boss, GameContext context, float dt)
    {
        _timer += dt;

        if (_timer > PhaseInterval && _burstCount == 0)
        {
            _timer = 0;
            _burstCount = 1;
        }

        if (_burstCount > 0)
        {
            if (_timer > BurstInterval)
            {
                _timer = 0;
                _burstCount++;

                // Spray projectiles in a cone toward player
                if (context.Entities.OfType<PlayerEntity>().FirstOrDefault() is { } player)
                {
                    var baseAngle = MathF.Atan2(player.Position.Y - boss.Position.Y, player.Position.X - boss.Position.X);
                    int projectileCount = 5 + boss.Phase * 2;

                    for (int i = 0; i < projectileCount; i++)
                    {
                        float spread = MathF.PI / 3f; // 60 degree cone
                        float angle = baseAngle - spread / 2 + (spread / (projectileCount - 1)) * i;

                        context.AddEntity(new SprayProjectileEntity(boss.Position, angle));
                    }
                }

                if (_burstCount > BurstsPerPhase)
                {
                    _burstCount = 0;
                }
            }
        }
    }
}

public sealed class OrbitProjectileEntity : Entity
{
    private Vector2 _center;
    private float _angle;
    private float _radius = 100f;
    private float _speed = 1.5f;
    private float _lifeTime = 15f;

    public OrbitProjectileEntity(Vector2 position, Vector2 center, float initialAngle)
    {
        Type = EntityType.Effect;
        Position = position;
        _center = center;
        _angle = initialAngle;
        RenderLayer = 6;
        BoundWidth = 16; BoundHeight = 16;
        Tint = Color.Cyan;
    }

    public override void Update(GameContext context, float dt)
    {
        base.Update(context, dt);
        _lifeTime -= dt;
        if (_lifeTime <= 0) { IsActive = false; return; }

        _angle += _speed * dt;
        _radius = Math.Max(50, _radius - 2f * dt);

        Position = _center + new Vector2(MathF.Cos(_angle), MathF.Sin(_angle)) * _radius;

        // Check player collision
        if (context.Entities.OfType<PlayerEntity>().FirstOrDefault() is { } player)
        {
            if (Vector2.Distance(Position, player.Position) < 20 && player.InvincibilityTime <= 0)
            {
                player.OnDamage(15f, context);
                player.GraceTime = 1f;
                player.InvincibilityTime = 0.5f;
                IsActive = false;
            }
        }
    }

    public override void Draw(GameContext context, SpriteBatch batch)
    {
        if (!IsVisible || context.PixelTexture == null) return;

        var shakeOffset = context.GetScreenShakeOffset();
        var drawPos = Position + shakeOffset;

        batch.Draw(context.PixelTexture,
            new Rectangle((int)drawPos.X - 8, (int)drawPos.Y - 8, 16, 16),
            null, Tint * (_lifeTime / 15f), Rotation, Vector2.Zero, SpriteEffects.None, 0);
    }
}

public sealed class ShockwaveEntity : Entity
{
    private float _radius;
    private float _maxRadius = 200f;
    private float _speed = 400f;
    private float _lifeTime = 0.5f;

    public ShockwaveEntity(Vector2 center, float angle)
    {
        Type = EntityType.Effect;
        Position = center;
        RenderLayer = 7;
        BoundWidth = 1; BoundHeight = 1;
        Tint = Color.Orange;
        Velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * _speed;
    }

    public override void Update(GameContext context, float dt)
    {
        base.Update(context, dt);
        _lifeTime -= dt;
        _radius += _speed * dt;

        if (_lifeTime <= 0 || _radius > _maxRadius)
        {
            IsActive = false;
            return;
        }

        // Check player collision
        if (context.Entities.OfType<PlayerEntity>().FirstOrDefault() is { } player)
        {
            if (Vector2.Distance(Position, player.Position) < _radius + 20 &&
                Vector2.Distance(Position, player.Position) > _radius - _speed * dt - 20 &&
                player.InvincibilityTime <= 0)
            {
                player.OnDamage(20f, context);
                player.GraceTime = 1f;
                player.InvincibilityTime = 0.5f;
            }
        }
    }

    public override void Draw(GameContext context, SpriteBatch batch)
    {
        if (!IsVisible || context.PixelTexture == null) return;

        var shakeOffset = context.GetScreenShakeOffset();
        var drawPos = Position + shakeOffset;

        float alpha = _lifeTime / 0.5f;
        int thickness = 4;

        // Draw ring
        for (int i = 0; i < thickness; i++)
        {
            float r = _radius + i;
            // Draw circle approximation with rectangles
            int segments = 32;
            for (int s = 0; s < segments; s++)
            {
                float a1 = s * MathF.PI * 2 / segments;
                float a2 = (s + 1) * MathF.PI * 2 / segments;
                var p1 = drawPos + new Vector2(MathF.Cos(a1), MathF.Sin(a1)) * r;
                var p2 = drawPos + new Vector2(MathF.Cos(a2), MathF.Sin(a2)) * r;

                // Simple line approximation
                batch.Draw(context.PixelTexture,
                    new Rectangle((int)p1.X, (int)p1.Y, 2, 2),
                    null, Tint * alpha, 0, Vector2.Zero, SpriteEffects.None, 0);
            }
        }
    }
}

public sealed class SprayProjectileEntity : Entity
{
    private float _speed = 300f;
    private float _lifeTime = 3f;
    private Vector2 _velocity;

    public SprayProjectileEntity(Vector2 position, float angle)
    {
        Type = EntityType.Effect;
        Position = position;
        _velocity = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * _speed;
        RenderLayer = 6;
        BoundWidth = 12; BoundHeight = 12;
        Tint = Color.Red;
    }

    public override void Update(GameContext context, float dt)
    {
        base.Update(context, dt);
        _lifeTime -= dt;
        if (_lifeTime <= 0) { IsActive = false; return; }

        Position += _velocity * dt;

        // Check player collision
        if (context.Entities.OfType<PlayerEntity>().FirstOrDefault() is { } player)
        {
            if (Vector2.Distance(Position, player.Position) < 18 && player.InvincibilityTime <= 0)
            {
                player.OnDamage(12f, context);
                player.GraceTime = 1f;
                player.InvincibilityTime = 0.5f;
                IsActive = false;
            }
        }

        // Check world bounds
        if (Position.X < 0 || Position.X > 960 || Position.Y < 0 || Position.Y > 540)
        {
            IsActive = false;
        }
    }

    public override void Draw(GameContext context, SpriteBatch batch)
    {
        if (!IsVisible || context.PixelTexture == null) return;

        var shakeOffset = context.GetScreenShakeOffset();
        var drawPos = Position + shakeOffset;

        batch.Draw(context.PixelTexture,
            new Rectangle((int)drawPos.X - 6, (int)drawPos.Y - 6, 12, 12),
            null, Tint, Rotation, Vector2.Zero, SpriteEffects.None, 0);
    }
}