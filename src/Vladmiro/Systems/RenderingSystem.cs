using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.IO;
using Vladmiro.Core;
using Vladmiro.Entities;
using Vladmiro.Content;

namespace Vladmiro.Systems;

public sealed class RenderingSystem : ISystem
{
    public int Priority => 10;

    private Texture2D[] _proceduralActors = null!;
    private Texture2D? _atlas;
    private Rectangle[] _playerFrames = Array.Empty<Rectangle>();
    private Rectangle[] _rivalFrames = Array.Empty<Rectangle>();
    private Rectangle[] _bossFrames = Array.Empty<Rectangle>();
    private Rectangle[] _chairFrames = Array.Empty<Rectangle>();
    private float _animationClock;
    private readonly Dictionary<string, Texture2D> _uiTextures = new();

    // User-provided character art (Assets/Sprites/*.png, 256x256 transparent).
    // Loaded per-file; missing files fall back to the procedural actors below.
    private readonly Dictionary<string, Texture2D> _sprites = new();
    private static readonly string[] PlayerSpriteByChair =
    {
        "jogador_comum.png", "jogador_esportiva.png", "jogador_eletrica.png", "jogador_blindada.png",
        "jogador_infernal.png", "jogador_gravitacional.png", "jogador_lendaria.png"
    };

    public void Update(GameContext context, float dt)
    {
        _animationClock += dt;

        // Update screen shake
        context.ApplyScreenShake(dt);
    }

    public void Draw(GameContext context, SpriteBatch batch)
    {
        batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: GetScreenShakeMatrix(context));

        GraphicsDevice graphics = context.GraphicsDevice;
        graphics.Clear(new Color(20, 22, 30));

        switch (context.State)
        {
            case GameState.MainMenu:
                DrawMainMenu(context, batch);
                break;
            case GameState.Garage:
                DrawGarage(context, batch);
                break;
            case GameState.Playing:
                DrawGameplay(context, batch);
                break;
            case GameState.Reward:
                DrawReward(context, batch);
                break;
            case GameState.Paused:
                DrawGameplay(context, batch);
                DrawPauseOverlay(context, batch);
                break;
            case GameState.GameOver:
                DrawGameplay(context, batch);
                DrawGameOver(context, batch);
                break;
            case GameState.Victory:
                DrawVictory(context, batch);
                break;
            case GameState.Settings:
                DrawSettings(context, batch);
                break;
            case GameState.Credits:
                DrawCredits(context, batch);
                break;
        }

        batch.End();
    }

    private Matrix GetScreenShakeMatrix(GameContext context)
    {
        if (context.ScreenShakeTime <= 0) return Matrix.Identity;

        var offset = context.GetScreenShakeOffset();
        return Matrix.CreateTranslation(offset.X, offset.Y, 0);
    }

    // Main menu — port of the CSS menu (browser-test): flame-gradient title,
    // rising embers, floating hero sprite and bordered menu buttons.
    private static readonly string[] MenuLabels = { "JOGAR", "GARAGEM", "COMO JOGAR", "CREDITOS" };
    private static readonly string[] MenuHints =
    {
        "ENTER: ir para a garagem e comecar a corrida",
        "ENTER: trocar de cadeira / desbloquear",
        "ENTER: controles e objetivos",
        "ENTER: ficha tecnica do jogo"
    };

    private void DrawMainMenu(GameContext context, SpriteBatch batch)
    {
        var pixel = context.PixelTexture;
        float t = _animationClock;

        // Background: dark blue with a warm glow at the top and cool glow at the bottom.
        batch.Draw(pixel, new Rectangle(0, 0, 960, 540), new Color(11, 14, 26));
        for (int i = 0; i < 22; i++)
        {
            float a = 1f - i / 22f;
            batch.Draw(pixel, new Rectangle(0, i * 8, 960, 8), new Color(255, 106, 0) * (0.028f * a));
            batch.Draw(pixel, new Rectangle(0, 540 - (i + 1) * 8, 960, 8), new Color(38, 198, 218) * (0.022f * a));
        }

        DrawEmbers(context, batch, t);

        // Title: flame gradient (per-glyph lerp gold -> orange).
        if (context.Fonts.TryGetValue("title", out var titleFont))
        {
            const string line1 = "RODAS EM";
            const string line2 = "CHAMAS";
            DrawGradientCentered(titleFont, batch, line1, new Vector2(480, 34), new Color(255, 224, 130), new Color(255, 150, 30), 1.35f);
            DrawGradientCentered(titleFont, batch, line2, new Vector2(480, 92), new Color(255, 180, 40), new Color(224, 72, 10), 1.35f);
        }

        if (context.Fonts.TryGetValue("normal", out var font))
        {
            var sub = "A BUSCA PELA RODA ABSOLUTA";
            font.DrawString(batch, sub, new Vector2(480, 128) - font.MeasureString(sub) / 2, new Color(255, 176, 46));
        }

        // Hero sprite floating above its shadow (falls back to procedural actor).
        float bob = MathF.Sin(t * 2.2f) * 8f;
        var heroPos = new Vector2(480, 228 + bob);
        batch.Draw(pixel, new Rectangle(432, 292, 96, 10), new Color(0, 0, 0) * 0.45f);
        if (!DrawSprite(context, batch, "jogador_esportiva.png", heroPos, 132f, false))
            DrawChair(context, batch, ChairType.Sport, heroPos, 84f, false);

        // Menu buttons.
        if (context.Fonts.TryGetValue("normal", out var btnFont))
        {
            for (int i = 0; i < MenuLabels.Length; i++)
            {
                bool selected = context.MenuSelection == i;
                float pulse = selected ? 1f + MathF.Sin(t * 5f) * 0.02f : 1f;
                var rect = new Rectangle(
                    (int)(480 - 150 * pulse), (int)(316 + i * 42), (int)(300 * pulse), 34);
                var fill = i == 0 ? new Color(160, 76, 0) : new Color(22, 28, 56);
                var border = selected || i == 0 ? new Color(255, 176, 46) : new Color(70, 80, 138);

                batch.Draw(pixel, rect, fill);
                DrawBorder(batch, pixel, rect, border, 2);
                if (selected)
                    DrawBorder(batch, pixel, new Rectangle(rect.X - 3, rect.Y - 3, rect.Width + 6, rect.Height + 6), border * 0.45f, 1);

                var label = MenuLabels[i];
                var labelPos = new Vector2(rect.X + rect.Width / 2f, rect.Y + rect.Height / 2f) - btnFont.MeasureString(label) / 2;
                btnFont.DrawString(batch, label, labelPos, selected ? Color.White : Color.White * 0.78f);
            }
        }

        // Footer: hint of the selected item + controls reminder.
        if (context.Fonts.TryGetValue("small", out var small))
        {
            var hint = MenuHints[Math.Clamp(context.MenuSelection, 0, MenuHints.Length - 1)];
            small.DrawString(batch, hint, new Vector2(480, 496) - small.MeasureString(hint) / 2, Color.White * 0.75f);
            var controls = "SETAS/W|S: navegar  ENTER/A: confirmar  |  WASD mover  Shift drift  Espaco dash  Q habilidade";
            small.DrawString(batch, controls, new Vector2(480, 518) - small.MeasureString(controls) / 2, Color.Gray * 0.85f);
        }
    }

    private void DrawEmbers(GameContext context, SpriteBatch batch, float t)
    {
        var pixel = context.PixelTexture;
        var rng = new Random(1234);
        for (int i = 0; i < 26; i++)
        {
            float x0 = rng.NextSingle() * 960f;
            float speed = 18f + rng.NextSingle() * 30f;
            float y = 540f - ((t * speed + rng.NextSingle() * 540f) % 540f);
            float sway = MathF.Sin(t * 1.7f + i * 1.3f) * 8f;
            int s = rng.Next(2, 5);
            var c = i % 3 == 0 ? new Color(255, 215, 106) : i % 3 == 1 ? new Color(255, 140, 20) : new Color(255, 176, 46);
            batch.Draw(pixel, new Rectangle((int)(x0 + sway), (int)y, s, s), c * 0.7f);
        }
    }

    private static void DrawGradientCentered(DebugTextFont font, SpriteBatch batch, string text, Vector2 topCenter, Color top, Color bottom, float scale)
    {
        var size = font.MeasureString(text) * scale;
        var pos = topCenter - new Vector2(size.X / 2f, 0);
        // Shadow pass (offset), then one 1px row per glyph row with its gradient color.
        for (int row = 0; row < 7; row++)
            font.DrawStringRow(batch, text, pos + new Vector2(2, 2 + row * 8 * scale), row, Color.Black * 0.55f, scale);
        for (int row = 0; row < 7; row++)
            font.DrawStringRow(batch, text, pos + new Vector2(0, row * 8 * scale), row, Color.Lerp(top, bottom, row / 6f), scale);
    }

    private static void DrawBorder(SpriteBatch batch, Texture2D pixel, Rectangle rect, Color color, int thickness)
    {
        batch.Draw(pixel, new Rectangle(rect.X, rect.Y, rect.Width, thickness), color);
        batch.Draw(pixel, new Rectangle(rect.X, rect.Bottom - thickness, rect.Width, thickness), color);
        batch.Draw(pixel, new Rectangle(rect.X, rect.Y, thickness, rect.Height), color);
        batch.Draw(pixel, new Rectangle(rect.Right - thickness, rect.Y, thickness, rect.Height), color);
    }

    private void DrawGarage(GameContext context, SpriteBatch batch)
    {
        var center = new Vector2(480, 270);

        // Background chair
        DrawChair(context, batch, context.SelectedChair, center, 112f, false);

        // Chair info
        if (context.Fonts.TryGetValue("normal", out var font) && context.Fonts.TryGetValue("small", out var smallFont))
        {
            var name = GameContent.ChairNames[(int)context.SelectedChair];
            var desc = GameContent.ChairDescriptions[(int)context.SelectedChair];
            var unlocked = context.Progression.IsChairUnlocked(context.SelectedChair);
            var cost = GameContent.ChairUnlockCosts[(int)context.SelectedChair];

            // Name
            var nameSize = font.MeasureString(name);
            font.DrawString(batch, name, center + new Vector2(0, -150) - nameSize / 2, Color.White);

            // Status
            string status = unlocked ? "DESBLOQUEADA" : $"BLOQUEADA - {cost} Engrenagens Douradas";
            var statusColor = unlocked ? Color.LimeGreen : Color.Orange;
            var statusSize = smallFont.MeasureString(status);
            smallFont.DrawString(batch, status, center + new Vector2(0, -100) - statusSize / 2, statusColor);

            // Description
            var descSize = smallFont.MeasureString(desc);
            smallFont.DrawString(batch, desc, center + new Vector2(0, -70) - descSize / 2, Color.Gray);

            // Stats
            var stats = GameContent.ChairStats[(int)context.SelectedChair];
            var statsText = $"Velocidade: {stats.Speed:0}  Aceleração: {stats.Acceleration:0}  Integridade: {stats.Integrity:0}  Recarga Dash: {stats.DashRecharge:0.1f}s";
            var statsSize = smallFont.MeasureString(statsText);
            smallFont.DrawString(batch, statsText, center + new Vector2(0, -20) - statsSize / 2, Color.White * 0.8f);

            // Controls
            var controls = "◄ ► : Trocar cadeira  |  ENTER: Iniciar corrida  |  U: Desbloquear (debug)  |  ESC: Menu";
            var ctrlSize = smallFont.MeasureString(controls);
            smallFont.DrawString(batch, controls, center + new Vector2(0, 100) - ctrlSize / 2, Color.Gray);

            // Currency
            var currency = $"Engrenagens Douradas: {context.Progression.GoldenGears}  |  Vitórias: {context.Progression.Victories}  |  Runs: {context.Progression.Runs}";
            var currSize = smallFont.MeasureString(currency);
            smallFont.DrawString(batch, currency, center + new Vector2(0, 140) - currSize / 2, Color.Gold);
        }
    }

    private void DrawGameplay(GameContext context, SpriteBatch batch)
    {
        // Draw obstacles
        foreach (var obs in context.Obstacles)
        {
            batch.Draw(context.PixelTexture, obs, Color.DarkSlateGray);
        }

        // Draw entities (sorted by render layer). Player/rivals/boss with
        // user art use the sprite; everything else keeps its own Draw.
        var entities = context.Entities.Where(e => e.IsVisible).OrderBy(e => e.RenderLayer).ToList();
        foreach (var entity in entities)
        {
            if (entity is PlayerEntity p && DrawPlayerSprite(context, batch, p)) continue;
            if (entity is RivalEntity r && DrawRivalSprite(context, batch, r)) continue;
            if (entity is BossEntity b && DrawBossSprite(context, batch, b)) continue;
            entity.Draw(context, batch);
        }

        // Draw particles
        foreach (var particle in context.Particles)
        {
            if (particle.IsActive)
            {
                particle.Draw(context, batch);
            }
        }

        // Draw boss health bar
        if (context.BossEntity is { } boss && boss.IsActive && context.Fonts.TryGetValue("small", out var smallFont))
        {
            var barWidth = 300;
            var barHeight = 8;
            var barX = 480 - barWidth / 2;
            var barY = 40;

            // Background
            batch.Draw(context.PixelTexture, new Rectangle(barX, barY, barWidth, barHeight), Color.DarkRed);

            // Health
            var healthWidth = (int)(barWidth * Math.Clamp(boss.Health / boss.MaxHealth, 0, 1));
            batch.Draw(context.PixelTexture, new Rectangle(barX, barY, healthWidth, barHeight), Color.Red);

            // Boss name
            var bossName = GameContent.Biomes[3].BossId.Replace("boss_", "").Replace("_", " ");
            var nameSize = smallFont.MeasureString(bossName);
            smallFont.DrawString(batch, bossName, new Vector2(480 - nameSize.X / 2, barY - 20), Color.White);
        }

        // Draw UI
        DrawGameplayUI(context, batch);
    }

    private void DrawGameplayUI(GameContext context, SpriteBatch batch)
    {
        if (!context.Fonts.TryGetValue("small", out var smallFont) ||
            !context.Fonts.TryGetValue("normal", out var normalFont)) return;

        // Shield bar
        var shieldWidth = 200;
        var shieldHeight = 8;
        var shieldX = 12;
        var shieldY = 12;

        batch.Draw(context.PixelTexture, new Rectangle(shieldX, shieldY, shieldWidth, shieldHeight), Color.DarkGreen);
        var healthWidth = (int)(shieldWidth * Math.Clamp(context.Shield / context.MaxShield, 0, 1));
        batch.Draw(context.PixelTexture, new Rectangle(shieldX, shieldY, healthWidth, shieldHeight), Color.LimeGreen);

        // Shield text
        var shieldText = $"Integridade: {context.Shield:0}/{context.MaxShield:0}";
        smallFont.DrawString(batch, shieldText, new Vector2(shieldX, shieldY + 12), Color.White);

        // Score
        var scoreText = $"Parafusos: {context.Score}";
        smallFont.DrawString(batch, scoreText, new Vector2(shieldX, shieldY + 30), Color.Gold);

        // Stage/Biome
        var biome = GameContent.Biomes[context.CurrentStage - 1];
        var stageText = $"{biome.Name} - Estágio {context.CurrentStage}/4";
        var stageSize = normalFont.MeasureString(stageText);
        normalFont.DrawString(batch, stageText, new Vector2(480 - stageSize.X / 2, 12), Color.White);

        // Boss phase
        if (context.BossActive && context.BossEntity != null)
        {
            var phaseText = $"Chefe - Fase {context.BossEntity.Phase}/{context.BossEntity.MaxPhases}";
            var phaseSize = smallFont.MeasureString(phaseText);
            smallFont.DrawString(batch, phaseText, new Vector2(480 - phaseSize.X / 2, 36), Color.Orange);
        }

        // Active synergy
        if (context.Entities.OfType<PlayerEntity>().FirstOrDefault() is { } player && player.ActiveSynergy != SynergyType.None)
        {
            var synergyName = GameContent.Synergies.First(s => s.Type == player.ActiveSynergy).Name;
            var synergyText = $"SINERGIA: {synergyName}";
            var synergySize = smallFont.MeasureString(synergyText);
            smallFont.DrawString(batch, synergyText, new Vector2(480 - synergySize.X / 2, 60), Color.Cyan);
        }

        // Controls hint
        var hintText = "WASD: Mover  |  Shift: Drift  |  Espaço: Dash  |  Q: Habilidade  |  ESC: Pausar";
        var hintSize = smallFont.MeasureString(hintText);
        smallFont.DrawString(batch, hintText, new Vector2(480 - hintSize.X / 2, 510), Color.Gray * 0.7f);

        // Equipped parts
        DrawEquippedParts(context, batch, smallFont);
    }

    private void DrawEquippedParts(GameContext context, SpriteBatch batch, DebugTextFont font)
    {
        var startX = 750;
        var startY = 12;
        var spacing = 22;

        int i = 0;
        foreach (var kvp in context.EquippedParts)
        {
            var part = kvp.Value;
            var text = $"{part.Slot}: {part.Name}";
            var color = part.Rarity switch
            {
                1 => Color.White,
                2 => Color.Cyan,
                3 => Color.Gold,
                _ => Color.White
            };
            font.DrawString(batch, text, new Vector2(startX, startY + i * spacing), color);
            i++;
        }
    }

    private void DrawReward(GameContext context, SpriteBatch batch)
    {
        DrawGameplay(context, batch);

        // Overlay
        batch.Draw(context.PixelTexture, new Rectangle(0, 0, 960, 540), new Color(0, 0, 0, 180));

        var center = new Vector2(480, 270);

        if (context.Fonts.TryGetValue("title", out var titleFont) &&
            context.Fonts.TryGetValue("normal", out var normalFont) &&
            context.Fonts.TryGetValue("small", out var smallFont))
        {
            var title = "ESCOLHA SUA RECOMPENSA";
            var titleSize = titleFont.MeasureString(title);
            titleFont.DrawString(batch, title, center - titleSize / 2 + new Vector2(0, -150), Color.Gold);

            for (int i = 0; i < context.RewardOffers.Length; i++)
            {
                var part = context.RewardOffers[i];
                var y = center.Y - 50 + i * 80;

                // Selection highlight
                if (i == context.RewardChoice)
                {
                    batch.Draw(context.PixelTexture, new Rectangle(200, (int)y - 30, 560, 70), Color.Gold * 0.3f);
                }

                // Part name and slot
                var nameText = $"{i + 1}. [{part.Slot}] {part.Name}";
                var nameSize = normalFont.MeasureString(nameText);
                normalFont.DrawString(batch, nameText, new Vector2(480 - nameSize.X / 2, y - 25), Color.White);

                // Description
                var descText = part.Description;
                var descSize = smallFont.MeasureString(descText);
                smallFont.DrawString(batch, descText, new Vector2(480 - descSize.X / 2, y + 5), Color.Gray);

                // Stats
                var stats = new List<string>();
                if (part.SpeedBonus > 0) stats.Add($"+{part.SpeedBonus:0} Vel");
                if (part.RepairAmount > 0) stats.Add($"+{part.RepairAmount:0} Cura");
                if (part.GripBonus > 0) stats.Add($"+{part.GripBonus:0} Aderência");
                if (part.ImpactBonus > 0) stats.Add($"+{part.ImpactBonus:0} Impacto");
                if (part.DashBonus != 0) stats.Add($"{part.DashBonus:+0.0;-0.0} Dash");

                var statsText = string.Join("  |  ", stats);
                var statsSize = smallFont.MeasureString(statsText);
                smallFont.DrawString(batch, statsText, new Vector2(480 - statsSize.X / 2, y + 25), Color.Cyan);
            }

            // Controls
            var hint = "1/2/3 ou Setas: Escolher  |  Enter: Confirmar";
            var hintSize = smallFont.MeasureString(hint);
            smallFont.DrawString(batch, hint, center + new Vector2(0, 180) - hintSize / 2, Color.White * 0.7f);
        }
    }

    private void DrawPauseOverlay(GameContext context, SpriteBatch batch)
    {
        batch.Draw(context.PixelTexture, new Rectangle(0, 0, 960, 540), new Color(0, 0, 0, 150));

        var center = new Vector2(480, 270);

        if (context.Fonts.TryGetValue("title", out var titleFont) &&
            context.Fonts.TryGetValue("normal", out var normalFont))
        {
            var title = "PAUSADO";
            var titleSize = titleFont.MeasureString(title);
            titleFont.DrawString(batch, title, center - titleSize / 2 + new Vector2(0, -80), Color.White);

            var options = new[] { "Continuar (ESC)", "Configurações (S)", "Menu Principal (M)", "Sair (Q)" };
            for (int i = 0; i < options.Length; i++)
            {
                var optSize = normalFont.MeasureString(options[i]);
                normalFont.DrawString(batch, options[i], center - optSize / 2 + new Vector2(0, i * 40), Color.White);
            }
        }
    }

    private void DrawGameOver(GameContext context, SpriteBatch batch)
    {
        batch.Draw(context.PixelTexture, new Rectangle(0, 0, 960, 540), new Color(0, 0, 0, 200));

        var center = new Vector2(480, 270);

        if (context.Fonts.TryGetValue("title", out var titleFont) &&
            context.Fonts.TryGetValue("normal", out var normalFont) &&
            context.Fonts.TryGetValue("small", out var smallFont))
        {
            var title = "GAME OVER";
            var titleSize = titleFont.MeasureString(title);
            titleFont.DrawString(batch, title, center - titleSize / 2 + new Vector2(0, -80), Color.Red);

            var stats = $"Estágio alcançado: {context.CurrentStage}/4  |  Parafusos: {context.Score}";
            var statsSize = normalFont.MeasureString(stats);
            normalFont.DrawString(batch, stats, center - statsSize / 2 + new Vector2(0, 20), Color.White);

            var prompt = "ENTER: Voltar à Garagem  |  ESC: Menu Principal";
            var promptSize = smallFont.MeasureString(prompt);
            smallFont.DrawString(batch, prompt, center - promptSize / 2 + new Vector2(0, 80), Color.Gray);
        }
    }

    private void DrawVictory(GameContext context, SpriteBatch batch)
    {
        var center = new Vector2(480, 270);

        if (context.Fonts.TryGetValue("title", out var titleFont) &&
            context.Fonts.TryGetValue("normal", out var normalFont) &&
            context.Fonts.TryGetValue("small", out var smallFont))
        {
            // Victory animation background
            for (int i = 0; i < 20; i++)
            {
                float angle = _animationClock * 0.5f + i * MathF.PI * 2 / 20;
                float radius = 100 + MathF.Sin(_animationClock + i) * 30;
                var pos = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
                batch.Draw(context.PixelTexture, new Rectangle((int)pos.X - 2, (int)pos.Y - 2, 4, 4), Color.Gold);
            }

            var title = "VITÓRIA!";
            var titleSize = titleFont.MeasureString(title);
            titleFont.DrawString(batch, title, center - titleSize / 2 + new Vector2(0, -100), Color.Gold);

            var subtitle = "Você encontrou a Roda Absoluta!";
            var subSize = normalFont.MeasureString(subtitle);
            normalFont.DrawString(batch, subtitle, center - subSize / 2 + new Vector2(0, -30), Color.White);

            var stats = $"Parafusos finais: {context.Score}  |  Engrenagens ganhas: +{context.Score / 10 + 10}";
            var statsSize = smallFont.MeasureString(stats);
            smallFont.DrawString(batch, stats, center - statsSize / 2 + new Vector2(0, 40), Color.Gold);

            var prompt = "ENTER: Voltar à Garagem";
            var promptSize = smallFont.MeasureString(prompt);
            smallFont.DrawString(batch, prompt, center - promptSize / 2 + new Vector2(0, 100), Color.Gray);
        }
    }

    private void DrawSettings(GameContext context, SpriteBatch batch)
    {
        var center = new Vector2(480, 270);

        if (context.Fonts.TryGetValue("title", out var titleFont) &&
            context.Fonts.TryGetValue("normal", out var normalFont) &&
            context.Fonts.TryGetValue("small", out var smallFont))
        {
            var title = "CONFIGURAÇÕES";
            var titleSize = titleFont.MeasureString(title);
            titleFont.DrawString(batch, title, center - titleSize / 2 + new Vector2(0, -180), Color.White);

            var options = new[]
            {
                $"Volume Geral: {(int)(context.MasterVolume * 100)}%",
                $"Volume SFX: {(int)(context.SfxVolume * 100)}%",
                $"Volume Música: {(int)(context.MusicVolume * 100)}%",
                $"Modo Debug: {(context.DebugMode ? "ON" : "OFF")}",
                "Voltar (ESC)"
            };

            for (int i = 0; i < options.Length; i++)
            {
                var optSize = normalFont.MeasureString(options[i]);
                normalFont.DrawString(batch, options[i], center - optSize / 2 + new Vector2(0, i * 40 - 60), Color.White);
            }
        }
    }

    private void DrawCredits(GameContext context, SpriteBatch batch)
    {
        var center = new Vector2(480, 270);

        if (context.Fonts.TryGetValue("title", out var titleFont) &&
            context.Fonts.TryGetValue("normal", out var normalFont) &&
            context.Fonts.TryGetValue("small", out var smallFont))
        {
            var title = "CRÉDITOS";
            var titleSize = titleFont.MeasureString(title);
            titleFont.DrawString(batch, title, center - titleSize / 2 + new Vector2(0, -200), Color.Gold);

            var credits = new[]
            {
                "Desenvolvido por: Mkjordini",
                "",
                "Engine: MonoGame 3.8 (.NET 8)",
                "Arquitetura: sistemas ECS-lite (Input/Physics/Render/Audio)",
                "Testes: xUnit",
                "",
                "Arte: pixel art procedural + atlas opcional (1536x1024)",
                "Música/SFX: pipeline pronta (assets em desenvolvimento)",
                "",
                "Agradecimentos especiais:",
                "Comunidade MonoGame",
                "Comunidade Roguelike",
                "",
                "ENTER/ESC: Voltar"
            };

            for (int i = 0; i < credits.Length; i++)
            {
                var font = credits[i].StartsWith("Desenvolvido") || credits[i].StartsWith("Agradecimentos") ? normalFont : smallFont;
                var color = credits[i].StartsWith("Desenvolvido") ? Color.Gold : Color.White;
                var textSize = font.MeasureString(credits[i]);
                font.DrawString(batch, credits[i], center - textSize / 2 + new Vector2(0, i * 25 - 150), color);
            }
        }
    }

    private bool DrawSprite(GameContext context, SpriteBatch batch, string? file, Vector2 position, float size, bool flip, Color? tint = null)
    {
        if (string.IsNullOrEmpty(file) || !_sprites.TryGetValue(file, out var tex)) return false;
        var shake = context.GetScreenShakeOffset();
        var drawPos = position + shake;
        batch.Draw(tex, drawPos, null, tint ?? Color.White, 0,
            new Vector2(tex.Width / 2f, tex.Height / 2f),
            size / Math.Max(tex.Width, tex.Height),
            flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        return true;
    }

    private bool DrawPlayerSprite(GameContext context, SpriteBatch batch, PlayerEntity player)
    {
        var file = PlayerSpriteByChair[(int)player.ChairType];
        bool flip = player.Facing.X < 0;
        // Invincibility blink
        Color? tint = player.InvincibilityTime > 0 && (int)(_animationClock * 12) % 2 == 0 ? Color.Red * 0.7f : null;
        return DrawSprite(context, batch, file, player.Position, 64f, flip, tint);
    }

    private bool DrawRivalSprite(GameContext context, SpriteBatch batch, RivalEntity rival)
    {
        string? file = rival.Variant switch
        {
            "tandem" => "rival_tandem.png",
            "scavenger" => "rival_catador.png",
            _ => rival.Stage switch { 2 => "rival_tandem.png", 1 => "rival_catador.png", _ => null }
        };
        bool flip = rival.Velocity.X < 0;
        return DrawSprite(context, batch, file, rival.Position, 56f, flip);
    }

    private bool DrawBossSprite(GameContext context, SpriteBatch batch, BossEntity boss)
    {
        string? file = context.CurrentStage switch
        {
            1 => "boss_entregador.png",
            3 => "boss_fantasmas.png",
            4 => "boss_rei.png",
            _ => null
        };
        bool flip = boss.Velocity.X < 0;
        bool ok = DrawSprite(context, batch, file, boss.Position, 110f, flip);
        if (!ok) return false;
        // Phase tint flash
        if ((int)(_animationClock * 6) % (boss.Phase + 2) == 0)
        {
            // subtle pulse overlay (alpha only)
            DrawSprite(context, batch, file, boss.Position, 112f, flip, new Color(255, 80, 80, 40));
        }
        return true;
    }

    private void DrawChair(GameContext context, SpriteBatch batch, ChairType chair, Vector2 position, float size, bool flip)
    {
        int index = (int)chair * 2;

        // User art first (garage preview), procedural below as fallback.
        if (DrawSprite(context, batch, PlayerSpriteByChair[(int)chair], position, size * 1.6f, flip)) return;

        if (_atlas != null)
        {
            int[] order = { 0, 1, 6, 4, 2, 3, 5 };
            var frame = _chairFrames[order[(int)chair]];
            float scale = size / Math.Max(frame.Width, frame.Height);
            batch.Draw(_atlas, position, frame, Color.White, 0, new Vector2(frame.Width / 2f, frame.Height / 2f), scale,
                flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        }
        else if (_proceduralActors != null && index < _proceduralActors.Length)
        {
            var texture = _proceduralActors[index];
            var rect = new Rectangle((int)position.X - (int)(size / 2), (int)position.Y - (int)(size / 2), (int)size, (int)size);
            batch.Draw(texture, rect, null, Color.White, 0, Vector2.Zero,
                flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        }
        else
        {
            // Fallback: simple rectangle
            var rect = new Rectangle((int)position.X - (int)(size / 2), (int)position.Y - (int)(size / 2), (int)size, (int)size);
            batch.Draw(context.PixelTexture, rect, Color.Cyan);
        }
    }

    public void Initialize(GraphicsDevice graphics)
    {
        // Generate procedural actors
        _proceduralActors = new Texture2D[18];
        for (int n = 0; n < _proceduralActors.Length; n++)
        {
            var data = new Color[32 * 32];
            Color accent = n < 14
                ? new[] { Color.Red, Color.Cyan, Color.Blue, Color.Gray, Color.Orange, Color.Purple, Color.Gold }[n / 2]
                : new[] { Color.Green, Color.Orange, Color.MediumPurple, Color.Goldenrod }[n - 14];

            void Put(int x, int y, Color c) { if (x >= 0 && x < 32 && y >= 0 && y < 32) data[y * 32 + x] = c; }
            void Fill(int x, int y, int w, int h, Color c) { for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Put(i, j, c); }
            void Wheel(int x, int y, int radius)
            {
                for (int j = -radius; j <= radius; j++)
                    for (int i = -radius; i <= radius; i++)
                    {
                        int d = i * i + j * j;
                        if (d <= radius * radius) Put(x + i, y + j, d >= (radius - 2) * (radius - 2) ? Color.Black : Color.DarkSlateGray);
                        if (d <= (radius - 3) * (radius - 3) && (i == 0 || j == 0 || i == j || i == -j)) Put(x + i, y + j, accent);
                    }
            }

            bool chair = n < 14;
            Wheel(9, 24, 7); Wheel(25, 25, chair ? 4 : 6);
            Fill(8, 19, 17, 3, accent); Fill(20, 16, 3, 9, Color.DarkSlateGray);
            Fill(12, 10, 9, 9, accent); Fill(15, 4, 8, 7, new Color(225, 170, 110));
            Fill(13, 2, 11, 4, chair ? Color.Black : accent); Fill(21, 7, 2, 2, Color.Black);
            Fill(18, 13 + (chair ? n % 2 : 0), 8, 3, new Color(225, 170, 110)); Fill(24, 15, 4, 2, Color.Black);
            Fill(13, 18, 10, 4, Color.DarkSlateGray); Fill(21, 20, 4, 4, Color.DarkSlateGray);
            if (chair) { Fill(7, 10, 3, 11, accent); Fill(23, 26, 6, 2, accent); }
            else { Fill(12, 23 + (n % 2), 6, 2, Color.Gray); }
            if (n >= 14) { Fill(10, 9, 4, 10, accent); Fill(14, 1, 10, 2, Color.Gold); }

            _proceduralActors[n] = new Texture2D(graphics, 32, 32);
            _proceduralActors[n].SetData(data);
        }

        LoadUserSprites(graphics);

        // Try load atlas
        LoadAtlas(graphics);
    }

    private void LoadUserSprites(GraphicsDevice graphics)
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "Assets", "Sprites");
        string[] files =
        {
            "jogador_comum.png", "jogador_esportiva.png", "jogador_eletrica.png", "jogador_blindada.png",
            "jogador_infernal.png", "jogador_gravitacional.png", "jogador_lendaria.png",
            "rival_tandem.png", "rival_catador.png",
            "boss_entregador.png", "boss_fantasmas.png", "boss_rei.png"
        };
        foreach (var file in files)
        {
            string path = Path.Combine(dir, file);
            if (!File.Exists(path)) continue;
            try
            {
                using var stream = File.OpenRead(path);
                var tex = Texture2D.FromStream(graphics, stream);
                _sprites[file] = tex;
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException)
            {
                Console.Error.WriteLine($"Sprite '{file}' falhou: {ex.Message}");
            }
        }
    }

    private void LoadAtlas(GraphicsDevice graphics)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "rodas_em_chamas_atlas_de_sprites.png");
        if (!File.Exists(path)) return;

        try
        {
            using var stream = File.OpenRead(path);
            _atlas = Texture2D.FromStream(graphics, stream);
            if (_atlas.Width != 1536 || _atlas.Height != 1024)
            {
                _atlas.Dispose();
                _atlas = null;
                return;
            }

            Rectangle[] Row(int y, int h, int[] edges) =>
                Enumerable.Range(0, edges.Length - 1)
                    .Select(i => new Rectangle(edges[i], y, edges[i + 1] - edges[i], h))
                    .ToArray();

            _playerFrames = Row(0, 192, new[] { 0, 180, 370, 550, 735, 935, 1130, 1340, 1536 });
            _rivalFrames = Row(192, 176, new[] { 0, 164, 340, 510, 685, 850, 1020, 1190, 1360, 1536 })
                .Concat(Row(368, 170, new[] { 0, 164, 340, 510, 685, 850, 1020, 1190, 1360, 1536 })).ToArray();
            _bossFrames = Row(538, 284, new[] { 0, 310, 605, 960, 1270, 1536 });
            _chairFrames = Row(822, 202, new[] { 0, 215, 440, 650, 880, 1090, 1310, 1536 });
        }
        catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException)
        {
            _atlas?.Dispose();
            _atlas = null;
        }
    }
}