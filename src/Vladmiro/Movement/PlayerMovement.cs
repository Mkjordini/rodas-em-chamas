// ============================================================
// PlayerMovement.cs — movimentação, colisão e derrapagem
// Pronto para colar no Rodas em Chamas (MonoGame / .NET 8).
// Uso: var mover = new PlayerMovement(...); a cada frame chame mover.Update(...).
// Exemplo completo de integração no final do arquivo.
// ============================================================
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Vladmiro.Movement;

/// <summary>Configuração do movimento (mesmos valores de GameContent.ChairStats).</summary>
public sealed class MovementConfig
{
    public float MaxSpeed { get; init; } = 320f;      // px/s
    public float Acceleration { get; init; } = 900f;  // px/s²
    public float Grip { get; init; } = 1f;            // 1 = normal; maior = gruda mais no chão
    public float FrictionNormal { get; init; } = 4.2f; // 1/s — freio quando não há input
    public float FrictionDrift { get; init; } = 1.4f;  // 1/s — desliza quando derrapa
    public float Radius { get; init; } = 22f;          // raio da colisão do jogador (caixa usaria metade do tamanho)
    public float DashSpeed { get; init; } = 650f;      // px/s durante o dash
    public float DashFriction { get; init; } = 4f;     // 1/s — freio ao fim do dash
}

/// <summary>Dados de entrada já resolvidos (teclado/gamepad) para um frame.</summary>
public readonly record struct MoveInput(Vector2 Direction); // normalizado ou zero

/// <summary>Resultado de um passo de movimento.</summary>
public readonly record struct MoveResult(
    Vector2 Position,
    Vector2 Velocity,
    bool HitSomething,          // bateu em parede/obstáculo neste frame
    bool IsDrifting);

/// <summary>
/// Movimento com aceleração + atrito exponencial (independente de FPS),
/// derrapagem com Shift que reduz o atrito, e colisão círculo-vs-retângulo
/// com resolução por eixo + substeps para não atravessar paredes finas.
/// </summary>
public sealed class PlayerMovement
{
    private readonly MovementConfig _cfg;
    public PlayerMovement(MovementConfig cfg) => _cfg = cfg ?? new MovementConfig();

    public bool IsDrifting { get; private set; }

    /// <summary>
    /// Avança um frame. Sobrecarga sem dash (dashing = false).
    /// </summary>
    public MoveResult Update(
        Vector2 position,
        Vector2 velocity,
        Vector2 input,
        bool driftPressed,
        float dt,
        IReadOnlyList<Rectangle> solids,
        Rectangle worldBounds)
        => Update(position, velocity, input, driftPressed, false, dt, solids, worldBounds);

    /// <summary>
    /// Avança um frame.
    /// </summary>
    /// <param name="position">Posição atual (centro do jogador).</param>
    /// <param name="velocity">Velocidade atual (px/s).</param>
    /// <param name="input">Direção desejada (será normalizada; zero = sem input).</param>
    /// <param name="driftPressed">Shift segurado.</param>
    /// <param name="dashing">Dash ativo: mantém DashSpeed na direção da velocidade e ignora o input.</param>
    /// <param name="dt">Tempo do frame em segundos.</param>
    /// <param name="solids">Retângulos sólidos (obstáculos/paredes) no mundo.</param>
    /// <param name="worldBounds">Limites do mundo; o jogador é preso dentro deles.</param>
    public MoveResult Update(
        Vector2 position,
        Vector2 velocity,
        Vector2 input,
        bool driftPressed,
        bool dashing,
        float dt,
        IReadOnlyList<Rectangle> solids,
        Rectangle worldBounds)
    {
        if (dt <= 0f) return new MoveResult(position, velocity, false, IsDrifting);

        IsDrifting = driftPressed && (input.LengthSquared() > 0.01f || velocity.LengthSquared() > 900f);

        if (dashing)
        {
            // Dash: velocidade fixa na direção atual (ou no input, se parado).
            Vector2 dashDir = velocity.LengthSquared() > 1f
                ? Vector2.Normalize(velocity)
                : (input.LengthSquared() > 0.0001f ? Vector2.Normalize(input) : Vector2.UnitX);
            velocity = dashDir * _cfg.DashSpeed;
        }
        else
        {
            Vector2 dir = input.LengthSquared() > 0.0001f ? Vector2.Normalize(input) : Vector2.Zero;

            // 1) Aceleração na direção do input.
            if (dir != Vector2.Zero)
                velocity += dir * (_cfg.Acceleration * _cfg.Grip * dt);

            // 2) Atrito exponencial: v *= exp(-f * dt)
            //    Derrapando o atrito cai -> o jogador desliza. Grip maior = freia mais rápido ao soltar.
            float friction = (IsDrifting ? _cfg.FrictionDrift : _cfg.FrictionNormal) * _cfg.Grip;
            velocity *= MathF.Exp(-friction * dt);

            // 3) Limita a velocidade máxima.
            float speed = velocity.Length();
            if (speed > _cfg.MaxSpeed)
                velocity *= _cfg.MaxSpeed / speed;
        }

        // 4) Integra com substeps + colisão (não atravessa parede fina em alta velocidade).
        bool hit = IntegrateWithCollision(ref position, ref velocity, dt, solids, worldBounds);

        return new MoveResult(position, velocity, hit, IsDrifting);
    }

    private bool IntegrateWithCollision(
        ref Vector2 position, ref Vector2 velocity, float dt,
        IReadOnlyList<Rectangle> solids, Rectangle worldBounds)
    {
        bool hit = false;
        float travel = velocity.Length() * dt;
        int steps = Math.Max(1, (int)MathF.Ceiling(travel / 10f)); // máx. 10px por passo
        float sdt = dt / steps;

        for (int i = 0; i < steps; i++)
        {
            // Move um eixo de cada vez: desliza na parede em vez de grudar.
            position.X += velocity.X * sdt;
            ResolveAxis(ref position, ref velocity, solids, axisX: true, ref hit);

            position.Y += velocity.Y * sdt;
            ResolveAxis(ref position, ref velocity, solids, axisX: false, ref hit);

            // Prende dentro do mundo.
            float r = _cfg.Radius;
            if (position.X < worldBounds.Left + r) { position.X = worldBounds.Left + r; velocity.X = 0; hit = true; }
            if (position.X > worldBounds.Right - r) { position.X = worldBounds.Right - r; velocity.X = 0; hit = true; }
            if (position.Y < worldBounds.Top + r) { position.Y = worldBounds.Top + r; velocity.Y = 0; hit = true; }
            if (position.Y > worldBounds.Bottom - r) { position.Y = worldBounds.Bottom - r; velocity.Y = 0; hit = true; }
        }
        return hit;
    }

    /// <summary>
    /// Se o círculo do jogador encostar num retângulo sólido, empurra para
    /// fora apenas no eixo resolvido e zera a velocidade daquele eixo.
    /// </summary>
    private void ResolveAxis(
        ref Vector2 position, ref Vector2 velocity,
        IReadOnlyList<Rectangle> solids, bool axisX, ref bool hit)
    {
        float r = _cfg.Radius;
        foreach (var s in solids)
        {
            // Ponto mais próximo do centro dentro do retângulo.
            float cx = Math.Clamp(position.X, s.Left, s.Right);
            float cy = Math.Clamp(position.Y, s.Top, s.Bottom);
            float dx = position.X - cx, dy = position.Y - cy;
            if (dx * dx + dy * dy >= r * r) continue;

            hit = true;
            if (axisX)
            {
                position.X = velocity.X >= 0 ? s.Left - r : s.Right + r;
                velocity.X = 0;
            }
            else
            {
                position.Y = velocity.Y >= 0 ? s.Top - r : s.Bottom + r;
                velocity.Y = 0;
            }
        }
    }

    /// <summary>Verdadeiro se um círculo nessa posição encosta em algum sólido.</summary>
    public bool Collides(Vector2 position, IReadOnlyList<Rectangle> solids)
    {
        float r = _cfg.Radius;
        foreach (var s in solids)
        {
            float cx = Math.Clamp(position.X, s.Left, s.Right);
            float cy = Math.Clamp(position.Y, s.Top, s.Bottom);
            float dx = position.X - cx, dy = position.Y - cy;
            if (dx * dx + dy * dy < r * r) return true;
        }
        return false;
    }
}

// ============================================================
// EXEMPLO DE USO (dentro do seu Update de gameplay):
//
//   private readonly PlayerMovement _mover = new(new MovementConfig
//   {
//       MaxSpeed = stats.Speed, Acceleration = stats.Acceleration,
//       Grip = stats.Grip, Radius = 22f
//   });
//   private Vector2 _pos = new(480, 270), _vel = Vector2.Zero;
//   private readonly List<Rectangle> _solids = new();
//
//   // no Update:
//   Vector2 input = Vector2.Zero;
//   var ks = Keyboard.GetState();
//   if (ks.IsKeyDown(Keys.A) || ks.IsKeyDown(Keys.Left))  input.X -= 1;
//   if (ks.IsKeyDown(Keys.D) || ks.IsKeyDown(Keys.Right)) input.X += 1;
//   if (ks.IsKeyDown(Keys.W) || ks.IsKeyDown(Keys.Up))    input.Y -= 1;
//   if (ks.IsKeyDown(Keys.S) || ks.IsKeyDown(Keys.Down))  input.Y += 1;
//   bool drift = ks.IsKeyDown(Keys.LeftShift) || ks.IsKeyDown(Keys.RightShift);
//
//   var result = _mover.Update(_pos, _vel, input, drift, (float)gameTime.ElapsedGameTime.TotalSeconds, _solids, worldBounds);
//   _pos = result.Position; _vel = result.Velocity;
//   if (result.HitSomething) { /* som de batida / faíscas */ }
//   player.Facing = _vel.X < 0 ? -1 : 1;
// ============================================================
