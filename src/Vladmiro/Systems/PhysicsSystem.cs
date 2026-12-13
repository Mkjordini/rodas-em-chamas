using Microsoft.Xna.Framework;
using Vladmiro.Core;
using Vladmiro.Entities;
using Vladmiro.Content;
using Vladmiro.Movement;

namespace Vladmiro.Systems;

public sealed class PhysicsSystem : ISystem
{
    public int Priority => 90;

    public void Update(GameContext context, float dt)
    {
        // The simulation only runs during gameplay; menus/garage/reward stay frozen.
        if (context.State is not (GameState.Playing or GameState.GameOver or GameState.Victory))
            return;

        // Move entities; PlayerEntity is moved by player physics below with
        // collision steps, so skip its free movement. Boss/projectiles use base movement.
        foreach (var entity in context.Entities)
        {
            if (entity.IsActive && entity is not PlayerEntity && entity is not ObstacleEntity)
            {
                entity.Update(context, dt);
            }
        }

        foreach (var entity in context.EntitiesToAdd)
            context.Entities.Add(entity);
        context.EntitiesToAdd.Clear();

        foreach (var entity in context.EntitiesToRemove)
            context.Entities.Remove(entity);
        context.EntitiesToRemove.Clear();

        context.Entities.RemoveAll(e => !e.IsActive);

        if (context.Entities.OfType<PlayerEntity>().FirstOrDefault() is { } player)
            UpdatePlayerPhysics(player, context, dt);

        // Particles
        foreach (var particle in context.Particles)
        {
            if (particle.IsActive)
                particle.Update(context, dt);
        }
        context.Particles.RemoveAll(p => !p.IsActive);

        HandleCollisions(context);
    }

    private void UpdatePlayerPhysics(PlayerEntity player, GameContext context, float dt)
    {
        var stats = context.CurrentChairStats;
        var input = GetInputVector(context);

        if (input != Vector2.Zero)
        {
            input.Normalize();
            player.Facing = input;
        }

        if (player.DashTime > 0)
            player.DashTime -= dt;

        float maxSpeed = stats.Speed;
        float grip = stats.Grip;
        foreach (var part in context.EquippedParts.Values)
        {
            maxSpeed += part.SpeedBonus;
            grip += part.GripBonus * 0.01f;
        }
        if (maxSpeed < 0) maxSpeed = 0;

        var mover = new PlayerMovement(new MovementConfig
        {
            MaxSpeed = maxSpeed,
            Acceleration = stats.Acceleration,
            Grip = grip,
            Radius = Math.Max(10f, player.Bounds.Width / 2f),
            DashSpeed = 650f
        });

        var result = mover.Update(
            player.Position, player.Velocity, input,
            player.IsDrifting, player.DashTime > 0, dt,
            context.Obstacles, context.WorldBounds);

        player.Position = result.Position;
        player.Velocity = result.Velocity;
        player.IsDrifting = result.IsDrifting;

        // Apply active synergy continuous effects (drift trail, road rage, etc.)
        if (player.ActiveSynergy != SynergyType.None)
        {
            var cfg = Vladmiro.Content.GameContent.Synergies.FirstOrDefault(s => s.Type == player.ActiveSynergy);
            if (cfg.Type != SynergyType.None)
                cfg.OnUpdate(player, context, dt);
        }

        player.Update(context, dt); // timers + shield sync (does NOT integrate position)
        context.Shield = player.Health;
    }

    private Vector2 GetInputVector(GameContext context)
    {
        Vector2 input = Vector2.Zero;

        if (context.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.D) || context.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Right)) input.X += 1;
        if (context.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.A) || context.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Left)) input.X -= 1;
        if (context.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.S) || context.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Down)) input.Y += 1;
        if (context.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.W) || context.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Up)) input.Y -= 1;

        var stick = context.GetGamepadLeftStick();
        if (stick.Length() > 0.1f)
            input += stick;

        if (input.LengthSquared() > 1) input.Normalize();
        return input;
    }

    private void HandleCollisions(GameContext context)
    {
        var player = context.Entities.OfType<PlayerEntity>().FirstOrDefault();
        if (player == null) return;

        foreach (var rival in context.Entities.OfType<RivalEntity>())
        {
            float dist = Vector2.Distance(player.Position, rival.Position);
            float minDist = (player.Bounds.Width + rival.Bounds.Width) / 2f;
            if (dist >= minDist || !rival.IsActive) continue;

            // Old combat rule: dashing (or very fast Armored) destroys the rival;
            // slow contact hurts the player instead.
            bool smash = player.DashTime > 0
                || (player.ChairType == ChairType.Armored && player.Velocity.LengthSquared() > 39000f);
            if (smash)
            {
                context.Score += 100;
                SpawnHitParticles(context, rival.Position, Color.OrangeRed);
                rival.OnDamage(9999f, context);
                continue;
            }

            if (player.GraceTime <= 0 && player.DashTime <= 0 && player.InvincibilityTime <= 0)
                HurtPlayer(context, player, rival.ContactDamage);

            if (dist > 0.01f)
            {
                var knockbackDir = (player.Position - rival.Position) / dist;
                player.Velocity += knockbackDir * 200f;
            }
        }

        if (context.BossEntity is { } boss && boss.IsActive)
        {
            float bossDist = Vector2.Distance(player.Position, boss.Position);
            float bossReach = (player.Bounds.Width + boss.Bounds.Width) / 2f;
            if (bossDist < bossReach)
            {
                // Old rule: dashing into the boss wounds it (+points, shake);
                // otherwise contact hurts the player.
                if (player.DashTime > 0 && player.GraceTime <= 0)
                {
                    boss.OnDamage(25f, context);
                    context.Score += boss.Health <= 0 ? 500 : 150;
                    player.GraceTime = 0.35f;
                    context.TriggerScreenShake(10f, 0.25f);
                    SpawnHitParticles(context, boss.Position, Color.Gold);
                    if (boss.Health <= 0) { context.BossActive = false; boss.IsActive = false; }
                }
                else if (player.GraceTime <= 0 && player.DashTime <= 0 && player.InvincibilityTime <= 0)
                {
                    HurtPlayer(context, player, boss.ContactDamage);
                }
            }
        }

        // Part pickups: collect on touch (score), like the old game.
        foreach (var part in context.Entities.OfType<PartEntity>().Where(p => p.IsActive))
        {
            if (Vector2.Distance(player.Position, part.Position) < 30f)
            {
                context.Score += 50;
                part.IsActive = false;
                SpawnHitParticles(context, part.Position, Color.Gold);
            }
        }

        // Rival separation
        var rivals = context.Entities.OfType<RivalEntity>().ToList();
        for (int i = 0; i < rivals.Count; i++)
        {
            for (int j = i + 1; j < rivals.Count; j++)
            {
                var r1 = rivals[i];
                var r2 = rivals[j];
                var delta = r1.Position - r2.Position;
                float dist = delta.Length();
                float minDist = (r1.Bounds.Width + r2.Bounds.Width) / 2f;
                if (dist < minDist && dist > 0.01f)
                {
                    var push = delta / dist * (minDist - dist) * 0.5f;
                    r1.Position += push;
                    r2.Position -= push;
                }
            }
        }
    }

    private static void HurtPlayer(GameContext context, PlayerEntity player, float damage)
    {
        player.OnDamage(damage, context);
        player.GraceTime = 1f;
        player.InvincibilityTime = 0.5f;
        context.TriggerScreenShake(8f, 0.2f);
        SpawnHitParticles(context, player.Position, Color.Red);
    }

    private static void SpawnHitParticles(GameContext context, Vector2 pos, Color color)
    {
        for (int i = 0; i < 8; i++)
        {
            context.AddParticle(new Particle
            {
                Position = pos,
                Velocity = new Vector2(context.Rng.NextSingle() - 0.5f, context.Rng.NextSingle() - 0.5f) * 150f,
                Color = color,
                EndColor = Color.Transparent,
                LifeTime = 0.4f,
                MaxLifeTime = 0.4f,
                Size = 6f,
                EndSize = 0f
            });
        }
    }
}
