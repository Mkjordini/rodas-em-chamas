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
            case GameState.Settings: // controls page, inside the menu panel
            case GameState.Credits:
                DrawMenuPage(context, batch, paused: false);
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

    // Main/pause menu — restored from the original ArcadeMenu.cs (metal panel,
    // asphalt grid + tracks, gear counter, layered buttons, controls page).
    private static readonly Color Asphalt = new(24, 26, 31);
    private static readonly Color Metal = new(74, 80, 96);
    private static readonly Color Flame = new(255, 94, 26);
    private static readonly Color Gold = new(255, 184, 0);
    private static readonly Color MutedText = new(152, 159, 175);
    private static readonly Rectangle ControlsBack = new(240, 434, 480, 37);
    private static readonly (string Action, string Keyboard, string Pad)[] Bindings =
    [
        ("Mover", "WASD / Setas", "Analogico"),
        ("Derrapar", "Shift", "LB / L1"),
        ("Impulso", "Espaco / Ctrl D", "RB / R1"),
        ("Recompensa", "1 / 2 / 3", "X / A / B"),
        ("Pausar", "Esc", "Start")
    ];

    private static Rectangle MenuRow(int row) => new(240, 216 + row * 42, 480, 34);
    private static int MenuCount(GameContext context) => context.State == GameState.Paused ? 5 : 6;

    private void Box(SpriteBatch batch, Texture2D pixel, int x, int y, int w, int h, Color color)
        => batch.Draw(pixel, new Rectangle(x, y, w, h), color);

    private static void Text(DebugTextFont font, SpriteBatch batch, string text, int x, int y, Color color)
        => font.DrawString(batch, text, new Vector2(x, y), color);

    private static string[] MenuLabelsFor(GameContext context)
    {
        string sound = context.SoundMuted ? "SOM: DESLIGADO" : "SOM: LIGADO";
        string screen = context.IsFullScreen ? "MODO JANELA [F11]" : "TELA CHEIA [F11]";
        return context.State == GameState.Paused
            ? new[] { "CONTINUAR", "CONTROLES", sound, screen, "SAIR DO JOGO" }
            : new[] { "JOGAR", "GARAGEM", "CONTROLES", sound, screen, "SAIR DO JOGO" };
    }

    private void DrawMainMenu(GameContext context, SpriteBatch batch) => DrawMenuPage(context, batch, paused: false);

    private void DrawMenuPage(GameContext context, SpriteBatch batch, bool paused)
    {
        var pixel = context.PixelTexture;
        if (!context.Fonts.TryGetValue("normal", out var font)) return;

        Box(batch, pixel, 0, 0, 960, 540, Asphalt);
        var grid = new Color(33, 35, 41);
        for (int x = 0; x < 960; x += 40) Box(batch, pixel, x, 0, 1, 540, grid);
        for (int y = 0; y < 540; y += 40) Box(batch, pixel, 0, y, 960, 1, grid);
        var track = new Color(14, 15, 18) * .7f;
        for (int x = -260; x < 1000; x += 202)
        {
            var origin = new Vector2(x, 540);
            batch.Draw(pixel, origin, null, track, -.44f, Vector2.Zero, new Vector2(680, 12), 0, 0);
            batch.Draw(pixel, origin + new Vector2(15, 22), null, track, -.44f, Vector2.Zero, new Vector2(680, 12), 0, 0);
        }

        Box(batch, pixel, 191, 16, 578, 512, new Color(12, 13, 17));
        Box(batch, pixel, 197, 21, 566, 498, Metal);
        Box(batch, pixel, 201, 25, 558, 490, new Color(34, 37, 45));
        Box(batch, pixel, 219, 61, 522, 1, Metal);
        DrawMenuGear(batch, pixel, new Vector2(240, 44));
        Text(font, batch, context.Progression.GoldenGears.ToString(), 261, 34, Gold);
        Text(font, batch, paused ? "PAUSADO" : "INDIE", paused ? 657 : 679, 34, MutedText);

        if (context.State == GameState.Settings)
        {
            DrawControls(batch, pixel, font);
            return;
        }

        DrawMenuTitle(font, batch, "RODAS EM", 78, 2, false);
        DrawMenuTitle(font, batch, "CHAMAS", 112, 3, true);
        Text(font, batch, "A BUSCA PELA CADEIRA LENDARIA", 480 - "A BUSCA PELA CADEIRA LENDARIA".Length * 11 / 2, 177, Flame);

        var labels = MenuLabelsFor(context);
        for (int i = 0; i < labels.Length; i++)
            DrawMenuButton(batch, pixel, font, MenuRow(i), labels[i], i == context.MenuSelection, i == 0, i == labels.Length - 1);

        Box(batch, pixel, 219, 477, 522, 1, Asphalt);
        Text(font, batch, "[W/S] NAVEGAR", 228, 487, MutedText);
        Text(font, batch, "[ENTER] CONFIRMAR", 402, 487, MutedText);
        Text(font, batch, "[M] MUDO", 627, 487, MutedText);
    }

    private void DrawControls(SpriteBatch batch, Texture2D pixel, DebugTextFont font)
    {
        Text(font, batch, "CONTROLES", 430, 91, Flame);
        Text(font, batch, "ACAO", 239, 135, Gold);
        Text(font, batch, "TECLADO", 425, 135, Gold);
        Text(font, batch, "CONTROLE", 597, 135, Gold);
        for (int i = 0; i < Bindings.Length; i++)
        {
            int y = 171 + 45 * i;
            Box(batch, pixel, 230, y - 5, 500, 31, new Color(44, 48, 58));
            Text(font, batch, Bindings[i].Action, 239, y, Color.White);
            Text(font, batch, Bindings[i].Keyboard, 425, y, Color.White);
            Text(font, batch, Bindings[i].Pad, 597, y, Color.White);
        }
        DrawMenuButton(batch, pixel, font, ControlsBack, "VOLTAR   ENTER / ESC / B", true, false, false);
    }

    private void DrawMenuButton(SpriteBatch batch, Texture2D pixel, DebugTextFont font, Rectangle row, string text, bool selected, bool primary, bool danger)
    {
        int x = row.X + (selected ? 6 : 0);
        Color focus = danger ? new Color(255, 107, 122) : Gold;
        Color border = selected ? focus : primary ? Flame : Metal;
        Color fill = selected ? new Color(56, 61, 74) : primary ? new Color(58, 36, 29) : new Color(44, 48, 58);
        Box(batch, pixel, x, row.Y + 4, row.Width, row.Height, new Color(17, 19, 23));
        Box(batch, pixel, x, row.Y, row.Width, row.Height, border);
        Box(batch, pixel, x + 2, row.Y + 2, row.Width - 4, row.Height - 4, fill);
        if (selected) Text(font, batch, ">", x + 14, row.Y + 7, focus);
        Text(font, batch, text, x + 37, row.Y + 7, selected ? focus : Color.White);
    }

    private void DrawMenuGear(SpriteBatch batch, Texture2D pixel, Vector2 center)
    {
        for (int i = 0; i < 8; i++)
        {
            float angle = i * MathHelper.TwoPi / 8 + _animationClock;
            var tooth = center + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 6;
            Box(batch, pixel, (int)tooth.X - 2, (int)tooth.Y - 2, 4, 4, Gold);
        }
        Box(batch, pixel, (int)center.X - 5, (int)center.Y - 5, 10, 10, Gold);
        Box(batch, pixel, (int)center.X - 2, (int)center.Y - 2, 4, 4, Asphalt);
    }

    private void DrawMenuTitle(DebugTextFont font, SpriteBatch batch, string title, int y, int scale, bool fiery)
    {
        var size = font.MeasureString(title) * scale;
        var pos = new Vector2((960 - size.X) / 2f, y);
        if (!fiery)
        {
            // Shadow, then solid white.
            font.DrawString(batch, title, pos + new Vector2(3 * scale, 4 * scale), Color.Black, scale);
            font.DrawString(batch, title, pos, Color.White, scale);
            return;
        }
        // Fiery title: dark shadow + pulsing flame halo, then per-row gradient.
        float glow = .32f + .12f * MathF.Sin(_animationClock * 3.5f);
        for (int row = 0; row < 7; row++)
            font.DrawStringRow(batch, title, pos + new Vector2(3 * scale, 4 * scale + row * 8 * scale), row, Color.Black, scale);
        for (int row = 0; row < 7; row++)
            font.DrawStringRow(batch, title, pos + new Vector2(0, 2 * scale + row * 8 * scale), row, Flame * glow, scale);
        var top = new Color(255, 240, 65);
        for (int row = 0; row < 7; row++)
            font.DrawStringRow(batch, title, pos + new Vector2(0, row * 8 * scale), row, Color.Lerp(top, Flame, row / 6f), scale);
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
        // Same old menu page as the main menu, in pause mode.
        DrawMenuPage(context, batch, paused: true);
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