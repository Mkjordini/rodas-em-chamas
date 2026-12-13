using Microsoft.Xna.Framework;
using Vladmiro.Core;
using Vladmiro.Entities;

namespace Vladmiro.Systems;

public sealed class PhysicsSystem : ISystem
{
    public int Priority => 90;

    public void Update(GameContext context, float dt)
    {
        // Move entities; PlayerEntity is moved by player physics below with
        // collision steps, so skip its free movement. Boss/projectiles use base movement.
        foreach (var entity in context.Entities)
        {
            if (entity.IsActive && entity is not PlayerEntity)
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
        {
            player.Velocity = player.Facing * 650f;
            player.DashTime -= dt;
        }
        else
        {
            if (input != Vector2.Zero)
                player.Velocity += input * stats.Acceleration * dt;

            float friction = player.IsDrifting ? 1.4f : 4f;
            player.Velocity *= MathF.Exp(-friction * dt);

            float maxSpeed = stats.Speed;
            foreach (var part in context.EquippedParts.Values)
                maxSpeed += part.SpeedBonus;
            if (maxSpeed < 0) maxSpeed = 0;

            if (player.Velocity.Length() > maxSpeed)
                player.Velocity = Vector2.Normalize(player.Velocity) * maxSpeed;
        }

        int steps = Math.Max(1, (int)Math.Ceiling(player.Velocity.Length() * dt / 4f));
        for (int step = 0; step < steps; step++)
        {
            var nextPos = player.Position + player.Velocity * dt / steps;
            nextPos = Vector2.Clamp(nextPos, new Vector2(15, 15), new Vector2(945, 525));

            bool blocked = false;
            var bounds = new Rectangle(
                (int)nextPos.X - player.Bounds.Width / 2,
                (int)nextPos.Y - player.Bounds.Height / 2,
                player.Bounds.Width,
                player.Bounds.Height);
            foreach (var obs in context.Obstacles)
            {
                if (obs.Intersects(bounds)) { blocked = true; break; }
            }

            if (blocked) { player.Velocity = Vector2.Zero; break; }
            player.Position = nextPos;
        }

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
            if (dist < minDist)
            {
                if (player.GraceTime <= 0 && player.DashTime <= 0 && player.InvincibilityTime <= 0)
                {
                    player.OnDamage(rival.ContactDamage, context);
                    player.GraceTime = 1f;
                    player.InvincibilityTime = 0.5f;
                    context.TriggerScreenShake(8f, 0.2f);
                    SpawnHitParticles(context, player.Position, Color.Red);
                }

                if (dist > 0.01f)
                {
                    var knockbackDir = (player.Position - rival.Position) / dist;
                    player.Velocity += knockbackDir * 200f;
                }
            }
        }

        if (context.BossEntity is { } boss && boss.IsActive)
        {
            if (Vector2.Distance(player.Position, boss.Position) < (player.Bounds.Width + boss.Bounds.Width) / 2f)
            {
                if (player.GraceTime <= 0 && player.DashTime <= 0 && player.InvincibilityTime <= 0)
                {
                    player.OnDamage(boss.ContactDamage, context);
                    player.GraceTime = 1f;
                    player.InvincibilityTime = 0.5f;
                    context.TriggerScreenShake(12f, 0.3f);
                    SpawnHitParticles(context, player.Position, Color.Red);
                }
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

    private void SpawnHitParticles(GameContext context, Vector2 pos, Color color)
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
