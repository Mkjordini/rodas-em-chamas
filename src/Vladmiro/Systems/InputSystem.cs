using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Vladmiro.Core;
using Vladmiro.Content;

namespace Vladmiro.Systems;

public sealed class InputSystem : ISystem
{
    public int Priority => 100;

    public void Update(GameContext context, float dt)
    {
        context.CurrentKeyboard = Keyboard.GetState();
        context.CurrentGamepad = GamePad.GetState(PlayerIndex.One);
        context.CurrentMouse = Mouse.GetState();

        // Global keys (old menu): F11 fullscreen, M mute.
        if (context.IsKeyPressed(Keys.F11) || context.IsButtonPressed(Buttons.Back))
            context.ToggleFullScreen?.Invoke();
        if (context.IsKeyPressed(Keys.M))
            context.SoundMuted = !context.SoundMuted;

        // Global escape handling (menu pages handle their own Esc/B below)
        if ((context.State is GameState.Playing or GameState.Garage or GameState.Credits)
            && (context.IsKeyPressed(Keys.Escape) || context.IsButtonPressed(Buttons.Start)))
        {
            HandleEscape(context);
        }

        // State-specific input
        switch (context.State)
        {
            case GameState.MainMenu:
                UpdateMainMenu(context);
                break;
            case GameState.Garage:
                UpdateGarage(context);
                break;
            case GameState.Playing:
                UpdatePlaying(context, dt);
                break;
            case GameState.Reward:
                UpdateReward(context);
                break;
            case GameState.Paused:
                UpdatePaused(context);
                break;
            case GameState.GameOver:
            case GameState.Victory:
                UpdateGameOver(context);
                break;
            case GameState.Settings:
                UpdateSettings(context);
                break;
            case GameState.Credits:
                UpdateCredits(context);
                break;
        }

        context.PreviousKeyboard = context.CurrentKeyboard;
        context.PreviousGamepad = context.CurrentGamepad;
        context.PreviousMouse = context.CurrentMouse;
    }

    private static Rectangle MenuRow(int row) => new(240, 216 + row * 42, 480, 34);
    private static readonly Rectangle ControlsBack = new(240, 434, 480, 37);
    private static int MenuItemCount(GameContext context) => context.State == GameState.Paused ? 5 : 6;

    private void HandleEscape(GameContext context)
    {
        switch (context.State)
        {
            case GameState.Playing:
                context.State = GameState.Paused;
                context.MenuSelection = 0;
                break;
            case GameState.Garage:
                context.State = GameState.MainMenu;
                break;
            case GameState.Credits:
                context.State = GameState.MainMenu;
                break;
        }
    }

    // Old menu behavior: keyboard/gamepad navigation + mouse hover/click.
    private void UpdateMainMenu(GameContext context)
    {
        bool back = context.IsKeyPressed(Keys.Escape) || context.IsButtonPressed(Buttons.B);
        bool confirm = context.IsKeyPressed(Keys.Enter) || context.IsButtonPressed(Buttons.A);
        bool click = context.CurrentMouse.LeftButton == ButtonState.Pressed
            && context.PreviousMouse.LeftButton == ButtonState.Released;
        bool moved = context.CurrentMouse.Position != context.PreviousMouse.Position;
        int count = MenuItemCount(context);

        if (back)
        {
            // Esc/B on the main menu does nothing (as in the original); the
            // pause page handles Esc inside UpdatePausedMenu.
        }

        bool shift = context.IsKeyDown(Keys.LeftShift) || context.IsKeyDown(Keys.RightShift);
        bool tab = context.IsKeyPressed(Keys.Tab);
        if (context.IsKeyPressed(Keys.Up) || context.IsKeyPressed(Keys.W) || context.IsButtonPressed(Buttons.DPadUp) || (tab && shift))
            context.MenuSelection = (context.MenuSelection + count - 1) % count;
        if (context.IsKeyPressed(Keys.Down) || context.IsKeyPressed(Keys.S) || context.IsButtonPressed(Buttons.DPadDown) || (tab && !shift))
            context.MenuSelection = (context.MenuSelection + 1) % count;

        int hover = -1;
        for (int i = 0; i < count; i++)
            if (MenuRow(i).Contains(context.CurrentMouse.Position)) hover = i;

        if ((moved || click) && hover >= 0) context.MenuSelection = hover;
        if (!confirm && !(click && hover >= 0)) return;

        ActivateMenuItem(context, context.MenuSelection);
    }

    private void ActivateMenuItem(GameContext context, int index)
    {
        bool paused = context.State == GameState.Paused;
        int action = paused && index > 0 ? index + 1 : index;
        switch (action)
        {
            case 0: // Jogar / Continuar
                if (!paused)
                {
                    if (!context.Progression.IsChairUnlocked(context.SelectedChair))
                        context.SelectedChair = ChairType.Common;
                    StartRun(context);
                }
                else context.State = GameState.Playing;
                break;
            case 1: // Garagem / (pause page has no entry here)
                if (!paused) context.State = GameState.Garage;
                break;
            case 2: // Controles
                context.ControlsFromPause = paused;
                context.State = GameState.Settings;
                break;
            case 3: // Som
                context.SoundMuted = !context.SoundMuted;
                break;
            case 4: // Tela cheia
                context.ToggleFullScreen?.Invoke();
                break;
            case 5: // Sair
                context.Progression.Save();
                context.RequestQuit?.Invoke();
                break;
        }
    }

    private void UpdatePausedInput(GameContext context)
    {
        // Pause page shares the main-menu navigation; Esc/Start resumes.
        if (context.IsKeyPressed(Keys.Escape) || context.IsButtonPressed(Buttons.Start))
        {
            context.State = GameState.Playing;
            return;
        }
        UpdateMainMenu(context);
    }

    private void UpdateGarage(GameContext context)
    {
        // Chair selection
        if (context.IsKeyPressed(Keys.Right) || context.IsButtonPressed(Buttons.DPadRight) ||
            context.GetGamepadLeftStick().X > 0.5f && context.PreviousGamepad.ThumbSticks.Left.X <= 0.5f)
        {
            var next = (int)context.SelectedChair + 1;
            if (next >= Enum.GetValues<ChairType>().Length) next = 0;
            context.SelectedChair = (ChairType)next;
        }

        if (context.IsKeyPressed(Keys.Left) || context.IsButtonPressed(Buttons.DPadLeft) ||
            context.GetGamepadLeftStick().X < -0.5f && context.PreviousGamepad.ThumbSticks.Left.X >= -0.5f)
        {
            var prev = (int)context.SelectedChair - 1;
            if (prev < 0) prev = Enum.GetValues<ChairType>().Length - 1;
            context.SelectedChair = (ChairType)prev;
        }

        // Unlock chair (debug: U key)
        if (context.IsKeyPressed(Keys.U))
        {
            var cost = GameContent.ChairUnlockCosts[(int)context.SelectedChair];
            context.Progression.UnlockChair(context.SelectedChair, cost);
        }

        // Start run
        if (context.IsKeyPressed(Keys.Enter) || context.IsButtonPressed(Buttons.A))
        {
            if (context.Progression.IsChairUnlocked(context.SelectedChair))
            {
                StartRun(context);
            }
        }
    }

    private void StartRun(GameContext context)
    {
        context.State = GameState.Playing;
        context.CurrentStage = 1;
        context.Score = 0;
        context.Progression.Runs++;
        context.Progression.TotalPlayTimeSeconds = 0;

        var stats = GameContent.ChairStats[(int)context.SelectedChair];
        context.CurrentChairStats = stats;
        context.MaxShield = stats.Integrity;
        context.Shield = stats.Integrity;

        context.EquippedParts.Clear();
        context.ActiveSynergy = SynergyType.None;
        context.BossActive = false;
        context.BossEntity = null;
        context.Entities.Clear();
        context.EntitiesToAdd.Clear();
        context.EntitiesToRemove.Clear();
        context.Obstacles.Clear();
        context.Particles.Clear();
        context.RewardChoice = -1;
        context.RewardOffers = Array.Empty<Part>();

        // Create player entity
        var player = new Entities.PlayerEntity
        {
            Position = new Vector2(480, 270),
            ChairType = context.SelectedChair,
            Stats = stats,
            Health = stats.Integrity,
            MaxHealth = stats.Integrity
        };
        context.Entities.Add(player);

        // Generate arena
        GenerateArena(context);
    }

    private void GenerateArena(GameContext context)
    {
        var biome = GameContent.Biomes[context.CurrentStage - 1];
        context.CurrentBiome = biome.Type;

        // Clear previous
        context.Entities.RemoveAll(e => e is Entities.RivalEntity or Entities.PartEntity or Entities.ObstacleEntity or Entities.BossEntity);
        context.Obstacles.Clear();

        // Generate obstacles
        for (int i = 0; i < 5 + context.CurrentStage; i++)
        {
            var obs = new Entities.ObstacleEntity
            {
                Position = new Vector2(
                    context.Rng.Next(200, 760),
                    context.Rng.Next(60, 480)
                ),
                BoundWidth = 32,
                BoundHeight = 32
            };
            context.Entities.Add(obs);
            context.Obstacles.Add(new Rectangle((int)obs.Position.X - 16, (int)obs.Position.Y - 16, 32, 32));
        }

        // Generate rivals
        int rivalCount = context.Rng.Next(biome.MinRivals, biome.MaxRivals + 1);
        for (int i = 0; i < rivalCount; i++)
        {
            var rival = new Entities.RivalEntity
            {
                Position = new Vector2(
                    context.Rng.Next(60, 200),
                    context.Rng.Next(60, 480)
                ),
                Stage = context.CurrentStage,
                Variant = biome.EnemyTypes[context.Rng.Next(biome.EnemyTypes.Length)]
            };
            context.Entities.Add(rival);
        }

        // Generate parts
        for (int i = 0; i < biome.PartsCount; i++)
        {
            for (int attempt = 0; attempt < 50; attempt++)
            {
                var pos = new Vector2(
                    context.Rng.Next(240, 900),
                    context.Rng.Next(60, 480)
                );

                bool blocked = context.Obstacles.Any(o => o.Contains((int)pos.X, (int)pos.Y)) ||
                              context.Entities.OfType<Entities.PartEntity>().Any(p => Vector2.Distance(p.Position, pos) < 40);

                if (!blocked)
                {
                    var partData = GameContent.GetRandomPart(context.Rng, context.CurrentStage);
                    var partEntity = new Entities.PartEntity
                    {
                        Position = pos,
                        PartData = partData
                    };
                    context.Entities.Add(partEntity);
                    break;
                }
            }
        }

        // Spawn boss if final stage
        context.BossActive = false;
        context.BossEntity = null;
        if (context.CurrentStage == 4)
        {
            context.BossActive = true;
            context.BossPhase = 1;
            context.BossClock = 0f;

            var boss = new Entities.BossEntity
            {
                Position = new Vector2(850, 270),
                CenterPosition = new Vector2(480, 270),
                MaxPhases = 3,
                Phase = 1,
                Health = 300 + context.CurrentStage * 50,
                MaxHealth = 300 + context.CurrentStage * 50
            };
            boss.Patterns.Add(new BossPatterns.OrbitPattern());
            boss.Patterns.Add(new BossPatterns.ChargePattern());
            boss.Patterns.Add(new BossPatterns.SprayPattern());

            context.Entities.Add(boss);
            context.BossEntity = boss;
        }
    }

    private void UpdatePlaying(GameContext context, float dt)
    {
        if (context.Entities.OfType<Entities.PlayerEntity>().FirstOrDefault() is not { } player) return;

        // Movement input
        Vector2 input = Vector2.Zero;

        // Keyboard
        if (context.IsKeyDown(Keys.D) || context.IsKeyDown(Keys.Right)) input.X += 1;
        if (context.IsKeyDown(Keys.A) || context.IsKeyDown(Keys.Left)) input.X -= 1;
        if (context.IsKeyDown(Keys.S) || context.IsKeyDown(Keys.Down)) input.Y += 1;
        if (context.IsKeyDown(Keys.W) || context.IsKeyDown(Keys.Up)) input.Y -= 1;

        // Gamepad
        var stick = context.GetGamepadLeftStick();
        if (stick.Length() > 0.1f)
        {
            input += stick;
        }

        if (input != Vector2.Zero)
        {
            input.Normalize();
            player.Facing = input;
        }

        // Drift
        player.IsDrifting = context.IsKeyDown(Keys.LeftShift) || context.IsKeyDown(Keys.RightShift) ||
                           context.IsButtonDown(Buttons.LeftShoulder) || context.IsButtonDown(Buttons.RightShoulder);

        // Dash
        if ((context.IsKeyPressed(Keys.Space) || context.IsButtonPressed(Buttons.A)) && player.DashCooldown <= 0)
        {
            player.DashTime = 0.18f;
            player.DashCooldown = 1.5f / player.Stats.DashRecharge;
            context.TriggerScreenShake(5f, 0.1f);

            // Dash particles
            for (int i = 0; i < 10; i++)
            {
                context.AddParticle(new Entities.Particle
                {
                    Position = player.Position,
                    Velocity = -player.Facing * context.Rng.NextSingle() * 200f +
                              new Vector2(context.Rng.NextSingle() - 0.5f, context.Rng.NextSingle() - 0.5f) * 50f,
                    Color = Color.White,
                    EndColor = Color.Transparent,
                    LifeTime = 0.3f,
                    MaxLifeTime = 0.3f,
                    Size = 6f,
                    EndSize = 0f
                });
            }
        }

        // Synergy activation
        if (context.IsKeyPressed(Keys.Q) || context.IsButtonPressed(Buttons.X))
        {
            ActivateSynergy(player, context);
        }

        // Debug: damage self
        if (context.IsKeyPressed(Keys.K))
        {
            player.OnDamage(10f, context);
        }

        // Debug: heal
        if (context.IsKeyPressed(Keys.H))
        {
            context.Shield = Math.Min(context.MaxShield, context.Shield + 20f);
        }
    }

    private void ActivateSynergy(Entities.PlayerEntity player, GameContext context)
    {
        var synergyConfig = GameContent.Synergies.FirstOrDefault(s => s.Type == player.ActiveSynergy);
        if (synergyConfig.Type != SynergyType.None)
        {
            synergyConfig.OnActivate(player, context);
            context.TriggerScreenShake(8f, 0.2f);
        }
    }

    private void UpdateReward(GameContext context)
    {
        if (context.RewardChoice >= 0) return;

        if (context.IsKeyPressed(Keys.D1) || context.IsKeyPressed(Keys.NumPad1)) context.RewardChoice = 0;
        else if (context.IsKeyPressed(Keys.D2) || context.IsKeyPressed(Keys.NumPad2)) context.RewardChoice = 1;
        else if (context.IsKeyPressed(Keys.D3) || context.IsKeyPressed(Keys.NumPad3)) context.RewardChoice = 2;

        // Gamepad
        if (context.IsButtonPressed(Buttons.DPadUp)) context.RewardChoice = 0;
        else if (context.IsButtonPressed(Buttons.DPadRight)) context.RewardChoice = 1;
        else if (context.IsButtonPressed(Buttons.DPadDown)) context.RewardChoice = 2;

        if (context.RewardChoice >= 0 && context.RewardChoice < context.RewardOffers.Length)
        {
            var part = context.RewardOffers[context.RewardChoice];
            context.EquippedParts[part.Slot] = part;

            // Apply part bonuses
            context.Shield = Math.Min(context.MaxShield, context.Shield + part.RepairAmount);
            if (context.Entities.OfType<Entities.PlayerEntity>().FirstOrDefault() is { } p)
            {
                p.EquippedParts[part.Slot] = part;
                var synergy = GameContent.CheckSynergies(context.SelectedChair, context.EquippedParts.Values);
                p.ActiveSynergy = synergy;
                context.ActiveSynergy = synergy;
                if (synergy != SynergyType.None)
                {
                    var cfg = GameContent.Synergies.First(s => s.Type == synergy);
                    cfg.OnActivate(p, context);
                }
            }

            context.Progression.GoldenGears += 3;
            context.RewardChoice = -1;

            if (context.CurrentStage == 4)
            {
                context.State = GameState.Victory;
                context.Progression.Victories++;
                context.Progression.HighestStageReached = Math.Max(context.Progression.HighestStageReached, 4);
            }
            else
            {
                context.CurrentStage++;
                // Small repair between stages so late-game isn't a death spiral.
                context.Shield = Math.Min(context.MaxShield, context.Shield + 25f);
                if (context.Entities.OfType<Entities.PlayerEntity>().FirstOrDefault() is { } pl)
                {
                    pl.Position = new Vector2(480, 270);
                    pl.Velocity = Vector2.Zero;
                }
                context.State = GameState.Playing;
                GenerateArena(context);
            }
        }
    }

    private void UpdatePaused(GameContext context)
    {
        UpdatePausedInput(context);
    }

    private void UpdateGameOver(GameContext context)
    {
        if (context.IsKeyPressed(Keys.Enter) || context.IsKeyPressed(Keys.Space) ||
            context.IsButtonPressed(Buttons.A) || context.IsButtonPressed(Buttons.Start))
        {
            context.State = GameState.Garage;
        }
        else if (context.IsKeyPressed(Keys.Escape))
        {
            context.State = GameState.MainMenu;
        }
    }

    private void UpdateSettings(GameContext context)
    {
        // Controls page inside the menu panel: Enter/Esc/B or clicking VOLTAR returns.
        bool back = context.IsKeyPressed(Keys.Escape) || context.IsButtonPressed(Buttons.B);
        bool confirm = context.IsKeyPressed(Keys.Enter) || context.IsButtonPressed(Buttons.A);
        bool click = context.CurrentMouse.LeftButton == ButtonState.Pressed
            && context.PreviousMouse.LeftButton == ButtonState.Released;
        if (back || confirm || (click && ControlsBack.Contains(context.CurrentMouse.Position)))
            context.State = context.ControlsFromPause ? GameState.Paused : GameState.MainMenu;
    }

    private void UpdateCredits(GameContext context) => UpdateSettings(context);
}