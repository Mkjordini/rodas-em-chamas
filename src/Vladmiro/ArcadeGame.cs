using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Vladmiro;

public sealed partial class ArcadeGame : Game
{
    private readonly GraphicsDeviceManager graphics;
    private SpriteBatch batch = null!;
    private Texture2D pixel = null!;
    private Texture2D gameLogo = null!;
    private Texture2D[] heroSprites = null!;

    private Texture2D[] uniqueBosses = null!;
    private Texture2D[] rivalSprites = null!;
    private Texture2D boltSprite = null!;
    private Texture2D font = null!;
    private readonly AudioManager audio = new();
    private readonly PlayerSettings settings = PlayerSettings.Load();
    private Microsoft.Xna.Framework.Audio.SoundEffect pickup = null!, boost = null!, impact = null!, skid = null!, theme = null!, engine = null!;
    private Microsoft.Xna.Framework.Audio.SoundEffectInstance music = null!, engineInstance = null!;
    private readonly List<(Vector2 Position, Vector2 Velocity, float Life, Color Color)> particles = new();
    private readonly List<(Vector2 Position, Vector2 Velocity, float Life)> hazards = new();
    private GamePadState previousPad;
    private Vector2 attackDirection;
    private bool heroFacingRight;
    private float heroRoll, rivalMotionTime, bossRoll;
    private bool heroRolling, bossRolling;
    private float heroSuspension; // suspensão visual (positivo = afunda ao acelerar/frear)
    private bool heroWasStationary; // para detectar arrancada

    // Runtime layered animation (rodas pelo deslocamento, braços por IK).
    private ChairAnimation chairAnim = new();
    private ChairAnimation[] rivalAnims = Array.Empty<ChairAnimation>();
    private ChairAnimation bossAnim = new();
    private Dictionary<string, LayerConfig> layerConfigs = new();
    private float chairTravel; // signedTravel acumulado da cadeira do jogador (textura -> arena escala)
    private Rectangle ramp;
    private float bossLife, attackTimer, dashPulse, shake, hitstop, effectClock, skidCooldown;
    private int attackStep;
    private enum RebindTarget { None, MoveUp, MoveDown, MoveLeft, MoveRight, Drift, Dash }
    private RebindTarget rebinding;
    private float bannerTimer, bossMaxLife;
    private string bannerText = "", bannerSub = "";
    private bool bossVulnerable, bossStunned, seenMove, seenDrift, seenDash, seenBolts;
    private float driftBlend, lateralSlip;
    private Random rng = new();
    private static readonly Random fxRng = new();
    private int runSeed;
    private bool repeatSeed;
    private enum RivalKind { Sucata, Blindado, Neon }
    private enum RunMode { Campaign, Training, TimeTrial }
    private RunMode runMode;
    // rng: SOMENTE conteúdo reproduzível (arenas, rotas, ofertas, oficina).
    // fxRng: partículas, timers de comportamento e eventos de combate — fora da seed.
    private bool ttRecorded;
    private int timeTrialStage;
    private static readonly int[] TimeTrialSeeds = [0, 421337, 90210, 70707, 314159];
    private bool tookDamageThisStage, tookDamageThisRun, combo5Done, noHitBossDone, eliteDone;
    private enum DamageSource { None, Rival, Boss, Projectile, Wall }
    private DamageSource lastDamageSource = DamageSource.None;
    private string lastDamageDetail = "";
    private int dashHits, dashAttempts, damageRival, damageBoss, damageProjectile, damageWall, bossHits;
    private float firstBossKillTime = -1;
    private RivalKind[] rivalKinds = [];
    private float[] rivalTimers = [];
    private Vector2[] rivalLocks = [];
    private readonly List<Vector2> rivals = new();
private Vector2[] rivalPrevPos = [];
    private readonly List<Vector2> parts = new();
    private readonly List<Vector2> consumables = new();
    private readonly List<float> consumableTypes = new();
    private Vector2 position, velocity, facing = Vector2.UnitX;
    private KeyboardState previous;
    private int stage = 1, model;
    private float dashCooldown, dashTime, shield = 100, grace;
    private bool garage = true, reward, won, gameOver;
    private float bonus;
    private float damageFlash;
    private readonly ArcadeProgression progress = ArcadeProgression.Load();
    private readonly Dictionary<string,ArcadePart> equipped = new();
    private ArcadePart[] offers = Array.Empty<ArcadePart>();
    private Vector2 boss;
    private int bossPhase;
    private bool bossActive;
    private readonly string[] names = {"Comum","Esportiva","Eletrica","Blindada","Infernal","Gravitacional","Lendaria"};
    private readonly float[] speeds = {320,450,350,240,380,330,500};
    private readonly float[] acceleration = {900,1200,950,650,1000,850,1300};
    private readonly float[] integrity = {100,80,100,180,90,110,150};
    public ArcadeGame()
    {
        graphics = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 960, PreferredBackBufferHeight = 540 };
        IsMouseVisible = true;
        Window.Title = "Rodas em Chamas";
    }
    protected override void LoadContent()
    {
        batch = new SpriteBatch(GraphicsDevice);
        pixel = new Texture2D(GraphicsDevice,1,1);
        pixel.SetData(new[]{Color.White});
        LoadOriginalAtlas();
        LoadLayerConfig();
        heroSprites = Enumerable.Range(0, 7).Select(i => LoadSprite($"VladmiroArcadeMovimento{i}")).ToArray();
        rivalSprites = [LoadSprite("RivalSucataMovimento"), LoadSprite("RivalBlindadoMovimento"), LoadSprite("RivalNeonMovimento")];
        uniqueBosses = Enumerable.Range(0, 4).Select(i => LoadSprite($"ChefeExclusivo{i}")).ToArray();
        boltSprite = LoadSprite("Bolt0");
        font = LoadSprite("Font");
        gameLogo = LoadSprite("GameLogo");

        audio.Register("pickup", pickup = ArcadePresentation.Tone(1400, 700, .12f));
        audio.Register("boost", boost = ArcadePresentation.Tone(100, 520, .24f));
        audio.Register("impact", impact = ArcadePresentation.Tone(180, 48, .17f));
        audio.Register("skid", skid = ArcadePresentation.Tone(280, 155, .16f));
        audio.Register("theme", theme = ArcadePresentation.Tone(0, 0, 3.2f, true));
        music = audio.CreateInstance("theme", loop: true) ?? theme.CreateInstance();
        audio.Register("engine", engine = ArcadePresentation.Tone(120, 220, .4f, true));
        engineInstance = audio.CreateInstance("engine", loop: true) ?? engine.CreateInstance();
        engineInstance.IsLooped = true;
        music.IsLooped = true;
        music.Volume = .18f;
        audio.MusicEnabled = settings.MusicEnabled;
        if (!settings.SfxEnabled) audio.Muted = true;
        music.Play();

        ValidateAssets();
    }

    private void ValidateAssets()
    {
        var missing = new List<string>();
        foreach (var name in new[] { "VladmiroArcadeMovimento0", "VladmiroArcadeMovimento1", "VladmiroArcadeMovimento2", "VladmiroArcadeMovimento3",
                                     "VladmiroArcadeMovimento4", "VladmiroArcadeMovimento5", "VladmiroArcadeMovimento6", "RivalSucataMovimento", "RivalBlindadoMovimento", "RivalNeonMovimento",
                                     "ChefeExclusivo0", "ChefeExclusivo1", "ChefeExclusivo2", "ChefeExclusivo3",
                                     "Bolt0", "Font" })
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Sprites", name + ".png");
            if (!File.Exists(path)) missing.Add(name);
        }
        if (missing.Count > 0)
            Console.Error.WriteLine($"Sprites ausentes: {string.Join(", ", missing)}");
    }
    private void StartTraining()
    {
        runMode = RunMode.Training;
        garage = won = reward = gameOver = false;
        ResetRunExperience();
        endedRunFlag = false;
        resultReportStatus = null;
        runPoints = 0;
        stage = 1;
        route = Route.Standard;
        routeChoices = [];
        equipped.Clear();
        StartArenaCommon(training: true);
        Announce("TREINO", "Derrape, impulsione na rampa e acerte os alvos");
    }

    private void StartTimeTrial()
    {
        runMode = RunMode.TimeTrial;
        timeTrialStage = Math.Clamp(stage, 1, 4);
        repeatSeed = true;
        runSeed = TimeTrialSeeds[timeTrialStage];
        rng = new Random(runSeed);
        garage = won = reward = gameOver = false;
        ResetRunExperience();
        endedRunFlag = false;
        resultReportStatus = null;
        ttRecorded = false;
        runPoints = 0;
        runTimeTotal = 0;
        maxCombo = multiplier = 0;
        comboTime = 0;
        tookDamageThisStage = tookDamageThisRun = false;
        lastDamageSource = DamageSource.None;
        lastDamageDetail = "";
        dashHits = dashAttempts = damageRival = damageBoss = damageProjectile = damageWall = bossHits = 0;
        firstBossKillTime = -1;
        equipped.Clear();
        bonus = 0;
        shield = integrity[model];
        route = Route.Standard;
        routeChoices = [];
        StartArenaCommon(timeTrial: true);
        stageTime = 0;
        comboTime = 0;
        Announce("CONTRA O RELOGIO", $"Etapa {timeTrialStage} - mesmo layout sempre");
    }

    private void StartArenaCommon(bool training = false, bool timeTrial = false)
    {
        if (timeTrial) stage = timeTrialStage;
        else if (!training) stage = 1;
        tookDamageThisStage = false;
        position = new Vector2(480, 270);
        velocity = Vector2.Zero;
        dashTime = dashCooldown = 0;
        grace = 1;
        hazards.Clear();
        particles.Clear();
        oilPatches.Clear();
        oilFires.Clear();
        rivals.Clear();
        parts.Clear();
        pulseLife = rivalStun = 0;
        if (training)
        {
            bossActive = false;
            bossLife = 0;
            bossMaxLife = 0;
            bossIntroduction = false;
            ramp = new Rectangle(320, 144, 90, 40);
            oilPatches.Add(new Rectangle(560, 340, 170, 73));
            for (int i = 0; i < 3; i++)
                parts.Add(new Vector2(200 + i * 260, 220 + (i % 2) * 160));
            SpawnTrainingTargets();
            return;
        }
        bossPhase = 1;
        bossActive = true;
        boss = new Vector2(850, 270);
        bossLife = 3 + stage + Math.Min(progress.Runs / 3, 5);
        bossMaxLife = bossLife;
        attackStep = 0;
        attackTimer = 1.1f;
        ResetRouteEffects();
        bossIntroduction = route.Kind != RouteKind.Workshop;
        if (stage == 1 && !timeTrial)
        {
            seenMove = seenDrift = seenDash = seenBolts = false;
            Announce("COLETE OS 5 PARAFUSOS", "Depois derrote o chefe com o impulso");
        }
        ramp = stage is 3 or 4 ? new Rectangle(rng.Next(320, 590), 144, 90, 40) : Rectangle.Empty;
        SpawnRivals();
        SpawnCollectibles();
    }

    private void SpawnTrainingTargets()
    {
        for (int i = 0; i < 3; i++)
        {
            var spot = new Vector2(250 + i * 230, 200 + (i % 2) * 180);
            rivals.Add(spot);
            Array.Resize(ref rivalKinds, rivals.Count);
            Array.Resize(ref rivalTimers, rivals.Count);
            Array.Resize(ref rivalLocks, rivals.Count);
            rivalKinds[^1] = RivalKind.Sucata;
            rivalTimers[^1] = 999f;
        }
    }

    private void StartRun()
    {
        runMode = RunMode.Campaign;
        garage = won = reward = gameOver = false;
        ResetRunExperience();
        endedRunFlag = false;
        resultReportStatus = null;
        runPoints = 0;
        runTimeTotal = 0;
        maxCombo = gearsEarnedRun = 0;
        tookDamageThisRun = false;
        combo5Done = noHitBossDone = eliteDone = false;
        dashHits = dashAttempts = damageRival = damageBoss = damageProjectile = damageWall = bossHits = 0;
        firstBossKillTime = -1;
        lastDamageSource = DamageSource.None;
        lastDamageDetail = "";
        equipped.Clear();
        if (!repeatSeed) runSeed = rng.Next(100000, 1000000);
        rng = new Random(runSeed);
        rivalKinds = [];
        rivalTimers = [];
        rivalLocks = [];
        progress.Runs++;
        progress.Save();
        route = Route.Standard;
        routeChoices = [];
        workshopReport = "";
        bonus = shake = hitstop = 0;
        shield = integrity[model];
        damageFlash = 0;
        consumables.Clear();
        consumableTypes.Clear();
        StartArenaCommon();
    }

    private void Arena()
    {
        experienceCrystals.Clear();
        stageTime = comboTime = driftTime = 0;
        newStageRecord = false;
        tookDamageThisStage = false;
        position = new Vector2(480, 270);
        velocity = Vector2.Zero;
        dashTime = dashCooldown = 0;
        grace = 1;
        bossPhase = 1; bossActive = true; boss = new Vector2(850, 270);
        bossLife = 3 + stage + Math.Min(progress.Runs / 3, 5);
        bossMaxLife = bossLife;
        attackStep = 0;
        heroRoll = rivalMotionTime = bossRoll = 0;
        heroRolling = bossRolling = false;
        attackTimer = 1.1f;
        hazards.Clear();
        particles.Clear();
        ResetRouteEffects();
        bossIntroduction = route.Kind != RouteKind.Workshop;
        bossStunned = bossVulnerable = false;
        if (stage == 1)
        {
            seenMove = seenDrift = seenDash = seenBolts = false;
            Announce("COLETE OS 5 PARAFUSOS", "Depois derrote o chefe com o impulso");
        }
        ramp = stage is 3 or 4 ? new Rectangle(rng.Next(320, 590), 144, 90, 40) : Rectangle.Empty;
        rivals.Clear(); parts.Clear();
        Array.Resize(ref rivalPrevPos, rivals.Count);
        if (route.Kind == RouteKind.Workshop)
        {
            bossActive = false;
            bossLife = 0;
            return;
        }
        SpawnRivals();
        SpawnCollectibles();
    }

    private void SpawnRivals()
    {
        rivalKinds = [];
        rivalTimers = [];
        rivalLocks = [];
        rivalAnims = [];
        rivalPrevPos = [];
        for (int i = 0; i < RivalCount; i++)
        {
            var spot = new Vector2(rng.Next(40, 200), rng.Next(85, 500));
            rivals.Add(spot);
            RivalKind kind = (RivalKind)(i % 3);
            Array.Resize(ref rivalKinds, i + 1);
            Array.Resize(ref rivalTimers, i + 1);
            Array.Resize(ref rivalLocks, i + 1);
            Array.Resize(ref rivalAnims, i + 1);
            Array.Resize(ref rivalPrevPos, i + 1);
            rivalKinds[i] = kind;
            rivalTimers[i] = 1 + fxRng.NextSingle() * 2;
            rivalLocks[i] = Vector2.Zero;
            rivalAnims[i] = new ChairAnimation();
            rivalPrevPos[i] = rivals[i];
        }
        // Garante pelo menos um de cada tipo quando ha rivais suficientes.
        if (RivalCount >= 3)
        {
            rivalKinds[0] = RivalKind.Blindado;
            rivalKinds[1] = RivalKind.Neon;
            rivalKinds[2] = RivalKind.Sucata;
        }
    }

    private static readonly Rectangle ResultsGarage = new(170, 400, 300, 34);
    private static readonly Rectangle ResultsRetry = new(490, 400, 300, 34);
    private static readonly Rectangle ResultsSeed = new(170, 442, 300, 34);
    private static readonly Rectangle ResultsReport = new(490, 442, 300, 34);
    private string? resultReportStatus;
    private bool Press(KeyboardState k, Keys key) => k.IsKeyDown(key) && previous.IsKeyUp(key);
    protected override void Update(GameTime time)
    {
        var k = Keyboard.GetState();
        float dt = Math.Min((float)time.ElapsedGameTime.TotalSeconds,0.05f);
        var pad = GamePad.GetState(PlayerIndex.One);
        bool PadPress(Buttons button) => pad.IsButtonDown(button) && previousPad.IsButtonUp(button);
        if (Press(k, Keys.F11) || PadPress(Buttons.Back)) graphics.ToggleFullScreen();
        if (Press(k, Keys.M))
        {
            bool anyOn = settings.MusicEnabled || settings.SfxEnabled;
            settings.MusicEnabled = settings.SfxEnabled = !anyOn;
            audio.MusicEnabled = settings.MusicEnabled;
            audio.Muted = !settings.SfxEnabled;
            settings.Save();
        }
        bool clicked = Mouse.GetState().LeftButton == ButtonState.Pressed &&
            previousMouse.LeftButton == ButtonState.Released;
        menuClock = (menuClock + dt) % 120f;
        if (UpdateMenu(k, pad))
        {
            previous = k;
            previousPad = pad;
            base.Update(time);
            return;
        }
        effectClock += dt;
        bannerTimer = Math.Max(0, bannerTimer - dt);
        shake = Math.Max(0, shake - dt);
        if (hitstop > 0)
        {
            hitstop -= dt;
            return;
        }
        UpdateParticles(dt);
        if (garage)
        {
            UpdateGarage(k, pad, clicked);
        }
        else if (gameOver || won)
        {
            var mouse = Mouse.GetState().Position;
            if (Press(k, Keys.Enter) || PadPress(Buttons.A) || PadPress(Buttons.Y) ||
                (clicked && ResultsGarage.Contains(mouse)))
            {
                garage = true;
                gameOver = false;
            }
            else if (Press(k, Keys.R) || PadPress(Buttons.X) || (clicked && ResultsRetry.Contains(mouse)))
            {
                repeatSeed = false;
                if (runMode == RunMode.TimeTrial) StartTimeTrial();
                else StartRun();
            }
            else if (Press(k, Keys.S) || (clicked && ResultsSeed.Contains(mouse)))
            {
                repeatSeed = true;
                if (runMode == RunMode.TimeTrial) StartTimeTrial();
                else StartRun();
            }
            else if (Press(k, Keys.C) || (clicked && ResultsReport.Contains(mouse)))
            {
                try
                {
                    File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "bug-report.txt"), BuildBugReport());
                    resultReportStatus = "Relatorio salvo em bug-report.txt";
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    resultReportStatus = "Nao foi possivel salvar o relatorio";
                }
            }
        }

        else if (LevelChoicePending)
        {
            PickLevelUpgrade(k, pad, clicked);
        }
        else if (bossIntroduction)
        {
            if (Press(k, Keys.Enter) || PadPress(Buttons.A) ||
                (clicked && DialogueAction.Contains(Mouse.GetState().Position)))
                bossIntroduction = false;
        }
        else if (routeChoices.Length > 0)
        {
            PickRoute(k, pad, clicked);
        }
        else if(reward)
        {
            int choice = (Press(k, Keys.D1) || PadPress(Buttons.X)) ? 1 : (Press(k, Keys.D2) || PadPress(Buttons.A)) ? 2 : (Press(k, Keys.D3) || PadPress(Buttons.B)) ? 3 : 0;
            if (clicked)
                for (int i = 0; i < offers.Length; i++)
                    if (RewardCard(i).Contains(Mouse.GetState().Position)) choice = i + 1;
            if(choice!=0)
            {
                var picked = offers[choice - 1];
                string before = Catalog.Synergy(model, equipped.Values);
                Equip(picked);
                progress.GoldenGears += route.Gears;
                gearsEarnedRun += route.Gears;
                string after = Catalog.Synergy(model, equipped.Values);
                if (after.Length > 0 && after != before)
                {
                    Announce("SINERGIA: " + after, Catalog.SynergyDescription(after));
                    progress.RecordSynergy(after);
                }
                reward = false;
                if (stage == 4)
                {
                    won = true;
                    SaveRunScore();
                    endedRunFlag = true;
                    progress.Victories++;
                    progress.Save();
                }
                else OfferRoutes();
                progress.Save();
            }
        }
        else
        {
            Vector2 input = new((k.IsKeyDown(settings.MoveRight)?1:0)-(k.IsKeyDown(settings.MoveLeft)?1:0),(k.IsKeyDown(settings.MoveDown)?1:0)-(k.IsKeyDown(settings.MoveUp)?1:0));
            if (input == Vector2.Zero)
                input = new Vector2((k.IsKeyDown(Keys.Right) ? 1 : 0) - (k.IsKeyDown(Keys.Left) ? 1 : 0),
                    (k.IsKeyDown(Keys.Down) ? 1 : 0) - (k.IsKeyDown(Keys.Up) ? 1 : 0));
            if (input != Vector2.Zero) seenMove = true;
            if (input == Vector2.Zero) input = new Vector2(pad.ThumbSticks.Left.X, -pad.ThumbSticks.Left.Y);
            if (input.Length() < .12f) input = Vector2.Zero;
            if(input!=Vector2.Zero){if(input.LengthSquared()>1) input.Normalize();facing=Vector2.Normalize(input);}
            if (input.X != 0) heroFacingRight = input.X > 0;
            bool driftHeld = k.IsKeyDown(settings.Drift) || pad.IsButtonDown(Buttons.LeftShoulder);
            bool drift = driftHeld && velocity.LengthSquared() > 3600;
            if (drift && velocity.LengthSquared() > 10000) seenDrift = true;
            // driftBlend: entra em ~0,10s, sai (recupera aderencia) em ~0,18s.
            driftBlend = Math.Clamp(driftBlend + (driftHeld ? dt / .10f : -dt / .18f), 0f, 1f);

            // Áudio do motor: volume e pitch baseados na velocidade
            if (engineInstance != null && !audio.Muted)
            {
                float speedRatio = Math.Clamp(velocity.Length() / 400f, 0f, 1f);
                engineInstance.Volume = speedRatio * .15f;
                engineInstance.Pitch = MathHelper.Lerp(-.5f, .5f, speedRatio);
                if (speedRatio > .02f && engineInstance.State != SoundState.Playing)
                    engineInstance.Play();
                else if (speedRatio <= .02f && engineInstance.State == SoundState.Playing)
                    engineInstance.Stop();
            }

            // Som contínuo de derrapagem
            if (drift && velocity.LengthSquared() > 10000 && skidCooldown <= 0)
            {
                audio.Play("skid", .4f);
                skidCooldown = .35f;
            }
            dashCooldown=Math.Max(0,dashCooldown-dt);
            dashTime=Math.Max(0,dashTime-dt);
            grace=Math.Max(0,grace-dt);
            if ((Press(k, settings.Dash) || Press(k, Keys.RightControl) || PadPress(Buttons.RightShoulder)) && dashCooldown <= 0)
            {
                seenDash = true;
                dashTime = .18f;
                dashCooldown = DashDuration;
                dashPulse = 1;
                audio.Play("boost");
                // Efeito visual de ativação do impulso
                Burst(position, Color.Yellow, 15);
                Burst(position, Color.LightGoldenrodYellow, 8);
                if (equipped.ContainsKey("Propulsor") && equipped.ContainsKey("Rodas") &&
                    particles.Any(p => p.Color == Color.OrangeRed && Vector2.Distance(p.Position, position) < 36))
                {
                    int defeated = RemoveDefeatedRivals(r => Vector2.Distance(r, position) < 90);
                    AddPoints(100 + defeated * 40);
                    if (bossActive && Vector2.Distance(boss, position) < 90) HurtBoss();
                    Burst(position, Color.OrangeRed, 25);
                }
            }
            if (dashTime > 0)
            {
                // Impulso confiável: direção comandada agora, senão a última válida (facing).
                Vector2 dashDir = input != Vector2.Zero ? Vector2.Normalize(input) : facing;
                velocity = dashDir * (HasPart("Nitro Duplo") ? 845 : 650);
            }
            else
            {
                bool onOil = model != 5 && oilPatches.Any(patch => patch.Contains(position.ToPoint()));
                bool onRamp = ramp.Contains(position.ToPoint());
                float traction = 1f;
                if (onOil) traction = HasPart("Oleo Reaproveitado") ? .55f : .22f;
                if (HasPart("Volante Aliviado")) traction = Math.Min(1f, traction + .15f);
                if (model == 1) traction = Math.Min(1f, traction + .08f);
                float accel = acceleration[model] * (1f + .12f * UpgradeRank(LevelUpgrade.Acceleration)) * (HasPart("Rodas Igneas") ? 1.1f : 1f);
                float maxSpeed = (speeds[model] + bonus) * (1f + .08f * UpgradeRank(LevelUpgrade.Speed)) * (HasPart("Rodas Igneas") ? 1.15f : 1f) + (onRamp ? 130 : 0);
                Vector2 before = velocity;
                velocity = UpdateGroundVelocity(velocity, input, maxSpeed, accel, traction, driftBlend, dt);
                // Deslizamento lateral real (feedback de drift/skid).
                lateralSlip = 0;
                if (input != Vector2.Zero && before.LengthSquared() > 1)
                {
                    Vector2 dirN = Vector2.Normalize(input);
                    Vector2 lat = before - dirN * Vector2.Dot(before, dirN);
                    lateralSlip = lat.Length();
                }
                if (onRamp) velocity += facing * 550 * dt;
                if (onRamp && velocity.Length() > maxSpeed)
                    velocity = Vector2.Normalize(velocity) * maxSpeed;
            }
            Vector2 previousPosition = position;
            MoveChair(dt);

            Vector2 displacement = position - previousPosition;
            float distance = displacement.Length();
            float signedTravel = Vector2.Dot(displacement, facing);
            bool isPropelling = dashTime > 0f || (input != Vector2.Zero && Vector2.Dot(input, velocity) > 0f);
            if (layerConfigs.TryGetValue($"VladmiroArcadeMovimento{model}", out var chairCfg))
                chairAnim.Update(signedTravel, chairCfg.WheelRadius, chairCfg.WheelRadius * 2f * MathF.PI, isPropelling);

            // Suspensão visual: cadeira afunda ao acelerar/frear forte, sobe ao parado
            float accelInput = input != Vector2.Zero ? Vector2.Dot(input, velocity) / MathF.Max(velocity.Length(), 1f) : 0f;
            float targetSuspension = Math.Clamp(accelInput * 1.5f, -1f, 1f);
            heroSuspension = MathHelper.Lerp(heroSuspension, targetSuspension, 8f * dt);
            heroRolling = distance > .05f;

            // Partículas de arrancada ao sair da inércia
            bool stationaryNow = distance < 1f;
            if (!stationaryNow && heroWasStationary && input != Vector2.Zero)
                TrailAccel();
            heroWasStationary = stationaryNow;
            heroRoll = (heroRoll + distance / 39f) % 1;
            rivalMotionTime += dt;

            skidCooldown -= dt;
            if (dashTime > 0) Trail(Color.Orange, isDash: true);
            else if ((driftBlend > .35f || lateralSlip > 55) && velocity.LengthSquared() > 10000)
            {
                bool fire = model == 4 || HasPart("Rodas Igneas");
                Trail(fire ? Color.OrangeRed : Color.SlateGray);
                if (fire && model == 4)
                {
                    int burned = RemoveDefeatedRivals(rival => Vector2.DistanceSquared(rival, position - facing * 13) < 18 * 18);
                    AddPoints(burned * 40);
                }
                if (fxRng.Next(4) == 0) Burst(position - facing * 9, Color.Goldenrod, 1);
                if (skidCooldown <= 0)
                {
                    Play("skid");
                    skidCooldown = .18f;
                }
            }
            var synergy=Catalog.Synergy(model,equipped.Values);
            if(drift && synergy=="Curto-Circuito") grace=Math.Max(grace,.1f);
            if(drift && synergy=="Rastro de Asfalto") velocity*=1.005f;
            if((Press(k,Keys.Q) || PadPress(Buttons.B)) && synergy=="Buraco Negro Portatil") grace=2;
            UpdateScore(dt, drift);
            UpdatePartEffects(dt, drift);
            Vector2 previousBossPosition = boss;
            UpdateBoss(dt);
            float bossDistance = Vector2.Distance(previousBossPosition, boss);
            bossRolling = bossDistance > .05f;
            bossRoll = (bossRoll + bossDistance / 55f) % 1;
            for (int i = hazards.Count - 1; i >= 0; i--)
            {
                var h = hazards[i];
                h.Position += h.Velocity * dt;
                h.Life -= dt;
                if (Vector2.Distance(position, h.Position) < (h.Velocity == Vector2.Zero ? 21 : 13))
                    DamagePlayer(DamageSource.Projectile, h.Velocity == Vector2.Zero ? "mina do chefe" : "projetil do chefe");
                if (h.Life <= 0) hazards.RemoveAt(i);
                else hazards[i] = h;
            }
            for(int i=parts.Count-1;i>=0;i--)
                if (Vector2.Distance(position, parts[i]) < (HasPart("Ima de Sucata") ? 40 : 22))
                {
                    Burst(parts[i], Color.Gold, 8);
                    Play("pickup");
                    parts.RemoveAt(i);
                    AddExperience(3);
                    seenBolts = true;
                    AddPoints(50);
                    if (parts.Count == 0 && route.Kind == RouteKind.Elite && !bossActive && bossMaxLife > 0 && !eliteDone)
                    {
                        eliteDone = true;
                        if (progress.CompleteChallenge("elite"))
                            Announce("DESAFIO CONCLUIDO", "Arena de elite vencida");
                    }
                }
            for (int i = rivals.Count - 1; i >= 0; i--)
            {
                Vector2 delta = position - rivals[i];
                float dist = delta.Length();
                if (rivalStun > 0 && Vector2.DistanceSquared(rivals[i], pulseCenter) < pulseRadius * pulseRadius)
                    continue;
                RivalKind kind = i < rivalKinds.Length ? rivalKinds[i] : RivalKind.Sucata;
                float timer = i < rivalTimers.Length ? rivalTimers[i] : 0;
                if (kind == RivalKind.Neon)
                {
                    timer -= dt;
                    if (timer <= 0)
                    {
                        timer = 2.2f + fxRng.NextSingle() * 1.6f;
                        rivalLocks[i] = position;
                    }
                    rivalTimers[i] = timer;
                    bool lunging = timer < .7f;
                    Vector2 target = lunging ? rivalLocks[i] : position;
                    Vector2 dir = target - rivals[i];
                    float speed = lunging ? RivalSpeed * 3.2f : RivalSpeed * .55f;
                    if (dir.LengthSquared() > 1)
                        rivals[i] += Vector2.Normalize(dir) * speed * dt;
                }
                else if (kind == RivalKind.Sucata)
                {
                    if (dist > 24) rivals[i] += Vector2.Normalize(delta) * RivalSpeed * .85f * dt;
                }
                else if (dist > 24)
                {
                    Vector2 toPlayer = Vector2.Normalize(delta);
                    Vector2 perp = new(-toPlayer.Y, toPlayer.X);
                    Vector2 probe = rivals[i] + toPlayer * 46;
                    bool blocked = bossActive && Vector2.DistanceSquared(probe, boss) < 60 * 60;
                    Vector2 move = (blocked ? perp : toPlayer) * RivalSpeed * .7f * dt;
                    rivals[i] = Vector2.Clamp(rivals[i] + move, new Vector2(18, 85), new Vector2(942, 522));
                }

                // Atualiza a animação do rival (rodas pelo deslocamento).
                if (i < rivalKinds.Length && i < rivalAnims.Length && i < rivalPrevPos.Length)
                {
                    float rivPrevDist = Vector2.Distance(rivalPrevPos[i], rivals[i]);
                    Vector2 rivDelta = rivals[i] - rivalPrevPos[i];
                    float rivSigned = Vector2.Dot(rivDelta, facing);
                    rivalPrevPos[i] = rivals[i];
                    var rCfg = cfgForKind(kind);
                    rivalAnims[i].Update(rivSigned, rCfg.WheelRadius, rCfg.WheelRadius * 2f * MathF.PI, isPropelling);
                }

                if (Vector2.Distance(position, rivals[i]) <= 24)
                {
                    if (dashTime > 0 || (model == 3 && velocity.LengthSquared() > 39000))
                    {
                        Burst(rivals[i], Color.OrangeRed, 9);
                        Vector2 gone = rivals[i];
                        RemoveDefeatedRival(i);
                        AddPoints(model == 3 && dashTime <= 0 ? 150 : 100);
                        if (settings.ScreenShake) shake = .10f;
                        hitstop = .035f;
                        audio.Play("impact");
                        if (fxRng.Next(4) == 0) SpawnConsumable(gone);
                    }
                    else DamagePlayer(DamageSource.Rival, "colisao com rival");
                }
            }
            CollectExperience(dt);
            if(shield<=0 && !gameOver)
            {
                SaveRunScore();
                gameOver = true;
                endedRunFlag = true;
                damageFlash = 1f;
            }
            else if(parts.Count==0 && !bossActive && !LevelChoicePending) FinishArena();

            if (runMode == RunMode.Training && (Press(k, Keys.R) || PadPress(Buttons.X)))
                StartTraining();

            for (int i = consumables.Count - 1; i >= 0; i--)
            {
                if (Vector2.Distance(position, consumables[i]) < 22)
                {
                    consumables.RemoveAt(i);
                    consumableTypes.RemoveAt(i);
                    shield = Math.Min(integrity[model], shield + 25);
                    audio.Play("pickup");
                    AddPoints(30);
                    Burst(position, Color.Gold, 8);
                    continue;
                }
                consumableTypes[i] -= dt;
                if (consumableTypes[i] <= 0)
                {
                    consumables.RemoveAt(i);
                    consumableTypes.RemoveAt(i);
                }
            }
        }
        previous=k;
        previousPad=pad;
        base.Update(time);
    }
    partial void OnWallImpact()
    {
        shake = Math.Max(shake, .18f);
        Burst(position, Color.OrangeRed, 12);
        audio.Play("impact", .6f);
    }

    private void Play(string name, float volumeScale = 1f)
    {
        audio.Play(name, volumeScale);
    }

    private string BuildBugReport()
    {
        string parts = equipped.Count == 0 ? "(nenhuma)"
            : string.Join(", ", equipped.Values.Select(p => p.Name + " [" + p.Slot + "]"));
        string cause = lastDamageSource switch
        {
            DamageSource.Rival => "rival",
            DamageSource.Boss => "chefe " + Catalog.Bosses[stage - 1],
            DamageSource.Projectile => "projetil/mina",
            DamageSource.Wall => "parede",
            _ => lastDamageDetail.Length > 0 ? lastDamageDetail : "desconhecido"
        };
        return $"Rodas em Chamas v1 | Resultado: {(won ? "VITORIA" : "DERROTA")} | Etapa {stage}/4 | Seed {runSeed} | " +
               $"Cadeira {names[model]} | Rota {route.Name} | Pecas: {parts} | Pontos {runPoints} | " +
               $"Combo x{maxCombo} | Tempo {runTimeTotal:0}s | Ultimo dano: {cause} ({lastDamageDetail})";
    }

    // Velocidade arcade: aceleração/frenagem separadas da aderência lateral.
    // Entrada = velocidade anterior, direção comandada (com magnitude), limite,
    // aceleração da cadeira, aderência do terreno (1 = agarrado) e driftBlend.
    private static Vector2 UpdateGroundVelocity(
        Vector2 vel, Vector2 input, float maxSpeed, float accel, float traction, float driftBlend, float dt)
    {
        float inputMagnitude = input.Length();
        driftBlend = Math.Clamp(driftBlend, 0f, 1f);
        traction = Math.Clamp(traction, 0f, 1f);
        if (inputMagnitude < 0.001f)
        {
            float coastBrake = MathHelper.Lerp(6.5f, 2.2f, driftBlend);
            float sp = vel.Length();
            float nextSpeed = sp * MathF.Exp(-coastBrake * dt);
            return nextSpeed < 2f || sp < .001f ? Vector2.Zero : vel * (nextSpeed / sp);
        }
        Vector2 direction = input / inputMagnitude;
        float speed = vel.Length();
        float speedRatio = Math.Clamp(speed / MathF.Max(maxSpeed, 1f), 0f, 1f);
        float forwardSpeed = Vector2.Dot(vel, direction);
        Vector2 lateralVelocity = vel - direction * forwardSpeed;
        float targetSpeed = maxSpeed * MathF.Min(inputMagnitude, 1f);
        bool reversing = forwardSpeed < 0f;
        bool braking = reversing || forwardSpeed > targetSpeed;
        float driveRate = accel * (braking ? 1.8f : 1f);
        driveRate *= MathHelper.Lerp(0.45f, 1f, traction);
        float speedGoal = reversing ? 0f : targetSpeed;
        forwardSpeed += Math.Clamp(speedGoal - forwardSpeed, -driveRate * dt, driveRate * dt);
        float steeringGrip = MathHelper.Lerp(19f, 10f, speedRatio);
        float driftGrip = MathHelper.Lerp(8f, 3.5f, speedRatio);
        float lateralGrip = MathHelper.Lerp(steeringGrip, driftGrip, driftBlend);
        lateralGrip *= MathHelper.Lerp(0.25f, 1f, traction);
        lateralVelocity *= MathF.Exp(-lateralGrip * dt);
        Vector2 nextVelocity = direction * forwardSpeed + lateralVelocity;
        float nextSpeedSquared = nextVelocity.LengthSquared();
        float speedLimit = MathF.Max(speed, maxSpeed);
        if (nextSpeedSquared > speedLimit * speedLimit)
            nextVelocity *= speedLimit / MathF.Sqrt(nextSpeedSquared);
        return nextVelocity;
    }

    private void Announce(string title, string sub = "")
    {
        bannerText = title;
        bannerSub = sub;
        bannerTimer = 2.8f;
    }

    private void DamagePlayer(DamageSource source = DamageSource.Rival, string detail = "")
    {
        if (grace > 0 || dashTime > 0) return;
        lastDamageSource = source;
        lastDamageDetail = detail;
        tookDamageThisStage = tookDamageThisRun = true;
        switch (source)
        {
            case DamageSource.Rival: damageRival++; break;
            case DamageSource.Boss: damageBoss++; break;
            case DamageSource.Projectile: damageProjectile++; break;
            case DamageSource.Wall: damageWall++; break;
        }
        shield -= 10;
        comboTime = 0;
        grace = 1;
        if (settings.ScreenShake) shake = .22f;
        hitstop = .065f;
        damageFlash = .4f;
        Burst(position, Color.OrangeRed, 12);
        audio.Play("impact");
    }

    private void HurtBoss(float damage = 1)
    {
        bossHits++;
        int oldPhase = bossPhase;
        bossLife = Math.Max(0, bossLife - damage - .25f * UpgradeRank(LevelUpgrade.DashDamage));
        AddPoints(bossLife == 0 ? 500 : 150);
        dashPulse = 0;
        if (settings.ScreenShake) shake = .18f;
        hitstop = .06f;
        Play("impact");
        Burst(boss, Color.Gold, 14);
        bossActive = bossLife > 0;
        bossPhase = bossMaxLife > 0 && bossLife <= bossMaxLife / 2f ? 2 : 1;
        if (bossActive && bossPhase > oldPhase)
            Announce("FASE 2", stage is 2 or 4 ? "Mais projeteis!" : stage == 3 ? "Mais rivais!" : "Investida mais rapida!");
        if (!bossActive)
        {
            AddExperience(14);
            Announce("CHEFE DERROTADO", "+500 pontos");
            bool bossWasActive = bossLife <= 0;
            if (bossWasActive)
            {
                if (stage == 1 && firstBossKillTime < 0) firstBossKillTime = stageTime;
                if (!tookDamageThisStage && !noHitBossDone)
                {
                    noHitBossDone = true;
                    if (progress.CompleteChallenge("semtomardano"))
                        Announce("DESAFIO CONCLUIDO", "Chefe sem tomar dano");
                }
                if (route.Kind == RouteKind.Elite && parts.Count == 0 && !eliteDone)
                {
                    eliteDone = true;
                    if (progress.CompleteChallenge("elite"))
                        Announce("DESAFIO CONCLUIDO", "Arena de elite vencida");
                }
            }
        }
        else if (bossStunned) Announce("VULNERAVEL!", "Acerte com o impulso agora");
    }

    private void UpdateBoss(float dt)
    {
        if (!bossActive) return;
        bossPhase = bossMaxLife > 0 && bossLife <= bossMaxLife / 2f ? 2 : 1;
        attackTimer -= dt;
        if (attackTimer <= 0)
        {
            attackStep = (attackStep + 1) % 3;
            if (attackStep == 1)
            {
                bossVulnerable = bossStunned = false;
                var delta = position - boss;
                attackDirection = delta.LengthSquared() > 1 ? Vector2.Normalize(delta) : Vector2.UnitX;
                attackTimer = stage == 1 ? (bossPhase == 1 ? 1f : .75f) : bossPhase == 1 ? .85f : .60f;
            }
            else if (attackStep == 2)
            {
                attackTimer = .62f;
                if (stage == 2 || stage == 4)
                {
                    for (int i = -bossPhase; i <= bossPhase; i++)
                    {
                        var direction = Vector2.Transform(attackDirection, Matrix.CreateRotationZ(i * .26f));
                        hazards.Add((boss + direction * 20, direction * 180, 3f));
                    }
                    hazards.Add((boss + attackDirection * 130, Vector2.Zero, 2.3f));
                }
                if (stage == 3 || stage == 4)
                {
                    for (int i = 0; i < bossPhase + 1 && rivals.Count < 18; i++)
                    {
                        var spot = Vector2.Clamp(boss + new Vector2(i * 27 - 27, 50), new Vector2(18, 85), new Vector2(942, 522));
                        rivals.Add(spot);
                        Array.Resize(ref rivalKinds, rivals.Count);
                        Array.Resize(ref rivalTimers, rivals.Count);
                        Array.Resize(ref rivalLocks, rivals.Count);
                        rivalKinds[^1] = RivalKind.Sucata;
                        rivalTimers[^1] = 2f;
                    }
                }
            }
            else attackTimer = bossPhase == 1 ? 1.3f : .95f;
        }
        if (attackStep == 2 && (stage == 1 || stage == 4))
        {
            Vector2 next = boss + attackDirection * (bossPhase == 1 ? 510 : 640) * dt;
            boss = Vector2.Clamp(next, new Vector2(28, 91), new Vector2(932, 512));
            if (boss != next)
            {
                attackStep = 0;
                attackTimer = 1.4f;
                bossStunned = bossVulnerable = true;
                Burst(boss, Color.Goldenrod, 14);
                if (settings.ScreenShake) shake = .16f;
                Announce("VULNERAVEL!", "Acerte com o impulso agora");
            }
        }
        if (Vector2.Distance(position, boss) < (model == 2 && dashTime > 0 ? 46 : 36))
        {
            if (dashTime > 0 && dashPulse > 0)
            {
                float damage = (model == 3 ? 1.5f : 1f) + (HasPart("Parachoque Pesado") ? .5f : 0);
                if (bossVulnerable) damage *= 1.5f;
                HurtBoss(damage);
            }
            else DamagePlayer(DamageSource.Boss, "colisao com " + Catalog.Bosses[stage - 1]);
        }
    }

    private void Trail(Color color, bool isDash = false)
    {
        // Rastro de derrapagem/arrancada: partículas maiores e mais duráveis no impulso
        float life = isDash ? 1.2f : (color == Color.OrangeRed ? .75f : .26f);
        float speed = isDash ? 40f : 24f;
        particles.Add((position - facing * 13, -facing * speed, life, color));
        // Partícula extra de fumaça para derrapagem forte
        if (!isDash && color == Color.SlateGray && fxRng.Next(3) == 0)
        {
            float smokeAngle = fxRng.NextSingle() * MathHelper.TwoPi;
            var smokeDir = new Vector2(MathF.Cos(smokeAngle), MathF.Sin(smokeAngle)) * 6f;
            particles.Add((position - facing * 18, -facing * 12 + smokeDir, .4f, Color.DarkSlateGray));
        }
    }

    // Partículas de arrancada forte quando sai da inércia
    private void TrailAccel()
    {
        particles.Add((position - facing * 10, -facing * 30, 1f, Color.Yellow));
        particles.Add((position - facing * 14, -facing * 22, .8f, Color.LightYellow));
    }

    private void Burst(Vector2 center, Color color, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = fxRng.NextSingle() * MathHelper.TwoPi;
            var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            particles.Add((center, direction * (35 + fxRng.NextSingle() * 115), .18f + fxRng.NextSingle() * .18f, color));
        }
    }

    private void UpdateParticles(float dt)
    {
        for (int i = particles.Count - 1; i >= 0; i--)
        {
            var particle = particles[i];
            particle.Life -= dt;
            particle.Position += particle.Velocity * dt;
            if (particle.Life <= 0) particles.RemoveAt(i);
            else particles[i] = particle;
        }
    }

    private void Box(int x, int y, int width, int height, Color color)
        => batch.Draw(pixel, new Rectangle(x, y, width, height), color);

    private void Text(string value, int x, int y, Color? color = null)
        => ArcadePresentation.Text(batch, font, value, x, y, color ?? Color.White);

    private void Bar(int x, int y, int width, float amount, Color color)
    {
        Box(x, y, width, 7, new Color(42, 51, 65));
        Box(x, y, (int)(width * Math.Clamp(amount, 0f, 1f)), 7, color);
    }

    private void DrawInterface()
    {
        var panel = new Color(18, 25, 39, 245);
        var accent = new Color(86, 230, 201);
        if (garage)
        {
            DrawGarage();
            return;
        }

        Box(0, 0, 960, 64, panel);
        if (runMode != RunMode.Training)
            Text(Catalog.Tracks[stage - 1], 15, 42, MutedText);
        Text($"Integridade {Math.Max(0, shield):0}", 15, 7, accent);
        Bar(15, 33, 160, shield / integrity[model], accent);
        Text("Impulso", 195, 7, Color.SkyBlue);
        Bar(195, 33, 95, 1 - dashCooldown / DashDuration, Color.SkyBlue);
        Text($"Parafusos {CollectibleCount - parts.Count}/{CollectibleCount}", 315, 7, Color.Gold);
        Text($"Engrenagens {progress.GoldenGears}", 315, 32, Color.Gold);
        Text(route.Kind == RouteKind.Workshop ? "Box Clandestino" :
            Catalog.Bosses[stage - 1] + (bossActive ? $"  F{bossPhase}" : "  VENCIDO"), 570, 7);
        Bar(570, 33, 280, bossMaxLife > 0 && route.Kind != RouteKind.Workshop ? bossLife / bossMaxLife : 0, bossStunned ? Color.LawnGreen : Color.OrangeRed);
        if (bossActive && bossStunned) Text("VULNERAVEL!", 570, 42, Color.LawnGreen);
        var synergyLine = Catalog.Synergy(model, equipped.Values);
        if (synergyLine.Length > 0 && route.Kind != RouteKind.Workshop)
            Text("SINERGIA: " + synergyLine, 315, 46, Color.Turquoise);
        DrawScore();
        DrawExperience();
        if (LevelChoicePending && !gameOver && !won)
        {
            DrawLevelOffers();
            return;
        }
        if (bossIntroduction)
        {
            DrawBossIntroduction();
            return;
        }
        if (routeChoices.Length > 0)
        {
            DrawRoutes();
            return;
        }
        if (reward)
        {
            Box(0, 64, 960, 476, new Color(9, 13, 22, 230));
            Text("ESCOLHA UMA PECA", 387, 102, accent);
            Text($"{(newStageRecord ? "NOVO RECORDE" : "TEMPO DA ETAPA")}  {stageTime:0.00}s", 340, 135, Gold);
            string[] buttons = ["1 / X", "2 / A", "3 / B"];
            for (int i = 0; i < offers.Length; i++)
            {
                var part = offers[i];
                var card = RewardCard(i);
                int x = card.X;
                bool hover = card.Contains(Mouse.GetState().Position);
                var tryParts = equipped.Values.Where(p => p.Slot != part.Slot).Append(part);
                string completes = Catalog.Synergy(model, tryParts);
                Box(card.X, card.Y, card.Width, card.Height, hover ? new Color(55, 61, 74) : panel);
                Box(card.X, card.Y, card.Width, 3, completes.Length > 0 ? Gold : hover ? Gold : accent);
                Text(buttons[i], x + 17, 200, accent);
                DrawSprite(boltSprite, new Vector2(x + 236, 221), 42, Vector2.UnitX, Color.White);
                Text(part.Name, x + 17, 253);
                Text(part.Rare ? "RARA / " + part.Slot : part.Slot, x + 17, 282, accent);
                int lineY = 308;
                if (part.Detail.Length > 0) { Text(part.Detail, x + 17, lineY, Color.Gold); lineY += 24; }
                if (part.Speed > 0) { Text($"+{part.Speed:0} velocidade max.", x + 17, lineY); lineY += 24; }
                if (part.Repair > 0) { Text($"+{part.Repair:0} reparo imediato", x + 17, lineY); lineY += 24; }
                if (part.Slot == "Consumivel") Text("Consumo imediato: +50% integridade", x + 17, lineY);
                else if (equipped.TryGetValue(part.Slot, out var old)) Text($"Substitui: {old.Name}", x + 17, lineY, Color.OrangeRed);
                else Text("Slot livre: " + part.Slot, x + 17, lineY, MutedText);
                if (completes.Length > 0) { Text("SINERGIA: " + completes, x + 17, lineY + 24, Color.Turquoise); Text(Catalog.SynergyDescription(completes), x + 17, lineY + 44, Color.Turquoise); }
            }
            DrawScore();
            if (offers.Any(part => part.Slot is "Rodas" or "Propulsor"))
                Text("Rodas Igneas + Nitro Duplo: atravesse o fogo com impulso.", 160, 405, Color.Gold);
        }

        if (stage == 1 && !gameOver && !reward && routeChoices.Length == 0 && !bossIntroduction)
        {
            string hint;
            if (!seenMove) hint = $"Mova-se: [{settings.MoveLabel()}]";
            else if (!seenBolts) hint = $"Colete os parafusos dourados ({CollectibleCount - parts.Count}/{CollectibleCount})";
            else if (!seenDrift) hint = $"Derrape segurando [{settings.DriftLabel()}] em movimento";
            else if (!seenDash) hint = $"Impulsione com [{settings.DashLabel()}] para atacar";
            else if (bossActive) hint = "Acerte o chefe no impulso; ele se expoe apos bater na parede";
            else hint = "Arena limpa! Colete o que restou ou aguarde...";
            float pulse = .72f + .28f * MathF.Sin(effectClock * 4f);
            Text(hint, 15, 466, Color.Lerp(MutedText, Gold, pulse));
            Text("[M] MUDO   [ESC] PAUSAR   [F11] TELA CHEIA", 15, 488, MutedText);
        }

        if (bannerTimer > 0 && !bossIntroduction && !endedRunFlag)
        {
            float alpha = Math.Clamp(bannerTimer / .5f, 0f, 1f);
            Color bannerColor = Color.White * alpha;
            Text(bannerText, 480 - bannerText.Length * 11 / 2, 88, bannerColor);
            if (bannerSub.Length > 0) Text(bannerSub, 480 - bannerSub.Length * 11 / 2, 112, Gold * alpha);
        }

        if (gameOver || won)
        {
            Box(0, 64, 960, 476, new Color(9, 13, 22, 240));
            string title = won ? "VITORIA!" : "GAME OVER";
            Text(title, 480 - title.Length * 11 / 2, 150, won ? Gold : Color.OrangeRed);
            string resultLine = $"RESULTADO: {(won ? "VITORIA" : "DERROTA")}" + (runMode == RunMode.TimeTrial ? " (Contra o Relogio)" : runMode == RunMode.Training ? " (Treino)" : "") + (tookDamageThisRun && !won ? " | Dano sofrido: sim" : "");
            Text(resultLine, 480 - resultLine.Length * 11 / 2, 196);
            if (!won)
            {
                string cause = lastDamageSource switch
                {
                    DamageSource.Rival => "Rival",
                    DamageSource.Boss => "Chefe " + Catalog.Bosses[stage - 1],
                    DamageSource.Projectile => "Projetil/mina",
                    DamageSource.Wall => "Parede",
                    _ => (lastDamageDetail.Length > 0 ? lastDamageDetail : "Desconhecido")
                };
                string detail = lastDamageDetail.Length > 0 ? $" ({lastDamageDetail})" : "";
                string causeLine = $"Ultimo dano: {cause}{detail}";
                Text(causeLine, 480 - causeLine.Length * 11 / 2, 220, Color.OrangeRed);
            }
            Text($"Seed da partida: {runSeed}", 480 - 24 * 11 / 2, 172, Gold);
            Text($"Etapa alcancada: {stage} / 4", 480 - 24 * 11 / 2, 246);
            Text($"Pontuacao: {runPoints}    Recorde: {progress.BestScore}", 480 - 40 * 11 / 2, 272, Color.SkyBlue);
            Text($"Maior combo: x{maxCombo}", 480 - 19 * 11 / 2, 298);
            Text($"Tempo total: {runTimeTotal:0}s", 480 - 21 * 11 / 2, 324);
            Text($"Engrenagens ganhas: +{gearsEarnedRun}", 480 - 27 * 11 / 2, 350, Gold);
            if (newStageRecord) Text("NOVO RECORDE DE ETAPA!", 480 - 25 * 11 / 2, 376, Gold);
            var mouse = Mouse.GetState().Position;
            DrawResultButton(ResultsGarage, "GARAGEM [ENTER / A]", mouse);
            DrawResultButton(ResultsRetry, "TENTAR DE NOVO [R / X]", mouse, primary: true);
            DrawResultButton(ResultsSeed, "REPETIR SEED [S]", mouse);
            DrawResultButton(ResultsReport, "SALVAR RELATORIO [C]", mouse);
            if (resultReportStatus is { } status)
                Text(status, 480 - status.Length * 11 / 2, 483, Color.Turquoise);
        }
    }

    private void DrawResultButton(Rectangle bounds, string label, Point mouse, bool primary = false)
    {
        bool hover = bounds.Contains(mouse);
        Color border = hover ? Gold : primary ? Flame : Metal;
        Color fill = hover ? new Color(63, 59, 54)
            : primary ? new Color(65, 36, 25) : new Color(34, 37, 45);
        Box(bounds.X, bounds.Y, bounds.Width, bounds.Height, border);
        Box(bounds.X + 2, bounds.Y + 2, bounds.Width - 4, bounds.Height - 4, fill);
        Text(label, bounds.Center.X - label.Length * 11 / 2, bounds.Y + 7, hover ? Gold : Color.White);
    }

    private Texture2D LoadSprite(string name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Sprites", name + ".png");
        using var stream = File.OpenRead(path);
        return Texture2D.FromStream(GraphicsDevice, stream);
    }

    protected override void UnloadContent()
    {
        originalAtlas?.Dispose();
        foreach (var sprite in heroSprites) sprite.Dispose();
        foreach (var sprite in rivalSprites.Concat(uniqueBosses))
            sprite.Dispose();

        music.Dispose();
        theme.Dispose();
        pickup.Dispose();
        boost.Dispose();
        impact.Dispose();
        skid.Dispose();
        font.Dispose();
        gameLogo.Dispose();

        boltSprite.Dispose();
        pixel.Dispose();
        batch.Dispose();
        audio.Dispose();
        base.UnloadContent();
    }

    private void DrawSprite(Texture2D sprite, Vector2 center, int size, Vector2 direction, Color tint, Rectangle? frame = null)
    {
        var destination = new Rectangle((int)center.X, (int)center.Y, size, size);
        var origin = new Vector2((frame?.Width ?? sprite.Width) / 2f, (frame?.Height ?? sprite.Height) / 2f);
        float angle = MathF.Atan2(direction.Y, direction.X);
        batch.Draw(sprite, destination, frame, tint, angle, origin, SpriteEffects.None, 0f);
    }

    // Desenha um disco de roda girado em torno de seu centro (espaco da textura).
    private void DrawWheel(Texture2D tex, Vector2 worldCenter, float angle, int size, Color tint)
    {
        if (tex == null) return;
        var origin = new Vector2(tex.Width / 2f, tex.Height / 2f);
        batch.Draw(tex, worldCenter, null, tint, angle, origin, 1f, SpriteEffects.None, 0f);
    }

    // Desenha um segmento de braço (ombro->cotovelo ou cotovelo->mao).
    // origin eh a origem da textura (proxima articulacao).
    private void DrawArmSegment(Texture2D tex, Vector2 originPos, Vector2 originTex, float angle, int size, Color tint)
    {
        if (tex == null) return;
        var originVec = new Vector2(originTex.X, originTex.Y);
        batch.Draw(tex, originPos, null, tint, angle, originVec, 1f, SpriteEffects.None, 0f);
    }

    private static readonly Color[] ChairTints =
    [
        Color.White, new Color(255, 215, 180), new Color(205, 238, 255), new Color(204, 222, 215),
        new Color(255, 195, 145), new Color(212, 194, 255), new Color(255, 234, 169)
    ];

    private void DrawCharacter(Texture2D sheet, Vector2 contact, int size, bool faceRight, Color tint,
        float phase = 0, bool moving = false)
    {
        const int frames = 8;
        int frame = moving ? (int)(phase * frames) % (sheet.Width / sheet.Height) : 0;
        int frameSize = sheet.Height;
        var source = new Rectangle(frame * frameSize, 0, frameSize, frameSize);
        float suspension = 0;
        if (moving) suspension = MathF.Sin(phase * MathHelper.TwoPi) * 1.4f;
        else if (sheet.Height == 128 && sheet.Width == 1024)
            suspension = MathF.Sin(effectClock * 2.2f + contact.X * .01f) * 1.2f;
        var bounds = new Rectangle((int)contact.X - size / 2,
            (int)MathF.Round(contact.Y + suspension) - size * 3 / 4, size, size);
        var flip = faceRight ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        batch.Draw(sheet, bounds, source, tint, 0, Vector2.Zero, flip, 0);
    }

    private void DrawTrack()
    {
        var (surface, edge) = stage switch
        {
            1 => (new Color(27, 34, 44), new Color(117, 170, 196)),
            2 => (new Color(34, 32, 28), new Color(205, 161, 82)),
            3 => (new Color(43, 26, 26), new Color(222, 106, 71)),
            _ => (new Color(32, 28, 45), new Color(164, 126, 214))
        };

        Box(0, 64, 960, 448, surface);
        Box(24, 88, 912, 3, edge * .65f);
        Box(24, 485, 912, 3, edge * .65f);
        for (int x = 28; x < 932; x += 44)
        {
            Box(x, 94, 22, 2, edge * .38f);
            Box(x, 479, 22, 2, edge * .38f);
            Box(x, 183, 19, 2, edge * .27f);
            Box(x, 384, 19, 2, edge * .27f);
        }

        for (int y = 220; y < 340; y += 12)
        {
            int x = 108 + (y / 12 % 2) * 12;
            Box(x, y, 12, 12, edge * .32f);
            Box(x + 744, y, 12, 12, edge * .32f);
        }
    }

    protected override void Draw(GameTime time)
    {
        GraphicsDevice.Clear(new Color(20,22,30));
        var offset = shake > 0 ? new Vector2(MathF.Sin(effectClock * 195), MathF.Cos(effectClock * 167)) * shake * 24 : Vector2.Zero;
        batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Matrix.CreateTranslation(offset.X, offset.Y, 0));
        if(!garage)
        {
            DrawTrack();
            DrawRouteEffects();
            DrawExperienceCrystals();
            if (ramp.Width > 0)
            {
                batch.Draw(pixel, ramp, new Color(46, 114, 103));
                for (int x = ramp.Left + 10; x < ramp.Right; x += 16)
                    Box(x, ramp.Top + 5, 4, ramp.Height - 10, Color.Turquoise * .55f);
            }
            foreach (var p in particles)
                Box((int)p.Position.X, (int)p.Position.Y, 5, 5, p.Color * Math.Clamp(p.Life * 4, 0f, 1f));
            foreach (var hazard in hazards)
            {
                int size = hazard.Velocity == Vector2.Zero ? 42 : 13;
                Box((int)hazard.Position.X - size / 2, (int)hazard.Position.Y - size / 2, size, size, Color.OrangeRed * .65f);
            }
            bool winding = bossActive && attackStep == 1;
            if (bossActive && bossStunned)
            {
                float pulse = .5f + .5f * MathF.Sin(effectClock * 10f);
                Box((int)boss.X - 52, (int)boss.Y - 52, 104, 104, Color.LawnGreen * (.18f + .12f * pulse));
                Box((int)boss.X - 52, (int)boss.Y - 52, 104, 3, Color.LawnGreen * (.5f + .5f * pulse));
                Box((int)boss.X - 52, (int)boss.Y + 49, 104, 3, Color.LawnGreen * (.5f + .5f * pulse));
            }
            else if (winding)
            {
                float pulse = .5f + .5f * MathF.Sin(effectClock * 12f);
                if (stage == 3)
                {
                    Box((int)boss.X - 39, (int)boss.Y - 39, 78, 78, Color.OrangeRed * (.2f + .15f * pulse));
                    for (int i = 0; i < bossPhase + 1; i++)
                        Box((int)boss.X - 39 + i * 30, (int)boss.Y - 52, 12, 8, Color.OrangeRed * (.6f + .4f * pulse));
                }
                else if (stage == 2)
                {
                    for (int i = -bossPhase; i <= bossPhase; i++)
                    {
                        var dir = Vector2.Transform(attackDirection, Matrix.CreateRotationZ(i * .26f));
                        for (int m = 1; m <= 20; m++)
                        {
                            var mark = boss + dir * (m * 16);
                            Box((int)mark.X - 3, (int)mark.Y - 3, 6, 6, Color.OrangeRed * (.45f + .35f * pulse));
                        }
                    }
                }
                else
                    for (int i = 1; i <= 25; i++)
                    {
                        var mark = boss + attackDirection * (i * 14);
                        Box((int)mark.X - 4, (int)mark.Y - 4, 8, 8, Color.OrangeRed * (.5f + .4f * pulse));
                    }
            }

            if (bossActive)
                DrawStageBoss(boss, 94, position.X > boss.X, bossRolling);

            foreach (var part in parts)
                DrawSprite(boltSprite, part, 28, Vector2.UnitX, Color.White);

            for (int i = 0; i < rivals.Count; i++)
            {
                Vector2 rival = rivals[i];
                float roll = rivalMotionTime * RivalSpeed / 34f + i * .23f;
                bool moving = Vector2.DistanceSquared(position, rival) > 24 * 24;
                RivalKind kind = i < rivalKinds.Length ? rivalKinds[i] : RivalKind.Sucata;
                if (kind == RivalKind.Neon && i < rivalTimers.Length && rivalTimers[i] < .7f)
                {
                    float a = .35f + .3f * MathF.Sin(effectClock * 14f);
                    Box((int)rival.X - 26, (int)rival.Y - 26, 52, 52, Color.Cyan * a);
                    for (int m = 1; m <= 6; m++)
                    {
                        Vector2 dir = rivalLocks[i] - rival;
                        if (dir.LengthSquared() < 1) break;
                        var mark = rival + Vector2.Normalize(dir) * (m * 16);
                        Box((int)mark.X - 3, (int)mark.Y - 3, 6, 6, Color.Cyan * (.3f + .1f * m));
                    }
                }
                bool facingRight = position.X > rivals[i].X;
                DrawLayeredCharacter(
                    rivalKinds[i] switch
                    {
                        RivalKind.Sucata => "RivalSucataMovimento",
                        RivalKind.Blindado => "RivalBlindadoMovimento",
                        RivalKind.Neon => "RivalNeonMovimento",
                        _ => "RivalSucataMovimento"
                    },
                    rival, 43, facingRight, Color.White,
                    rivalAnims[i]);
            }

            Color chairTint = dashTime > 0 ? Color.LightGoldenrodYellow : Color.White;
            if (damageFlash > 0) chairTint = Color.Lerp(Color.White, Color.OrangeRed, damageFlash);

            // Suspensão visual: cadeira desce ao acelerar/frear forte, sobe ao desacelerar
            DrawLayeredCharacter(
                $"VladmiroArcadeMovimento{model}",
                position + new Vector2(0, heroSuspension * 4f),
                55, heroFacingRight, chairTint,
                chairAnim);

            foreach (var c in consumables)
                DrawSprite(boltSprite, c, 20, Vector2.UnitX, Color.Gold);
        }
        batch.End();
        batch.Begin(samplerState: SamplerState.PointClamp);
        if (menuPage == MenuPage.Closed) DrawInterface();
        else DrawMenu();
        batch.End();
        base.Draw(time);
    }

    // Camada de um personagem (corpo + rodas + segmentos de braço).
    private sealed class LayerPart
    {
        public Texture2D Texture = null!;
        public Vector2 Origin = Vector2.Zero;
    }

    private sealed class LayerConfig
    {
        public string Kind = "";
        public int FrameSize;
        public Vector2 Shoulder;
        public float UpperLen, ForeLen, BendSign = 1f;
        public Vector2 WheelCenter, WheelOrigin; public float WheelRadius;
        public Vector2 CasterCenter, CasterOrigin; public float CasterRadius;
        public float RimRadius;
        public float RestAngle, EndAngle;
        public Vector2 UpperOrigin, ForeOrigin;
        public Vector2 Elbow;
        public Texture2D? Body, BigWheel, CasterWheel, UpperArm, ForeArm;
    }

    // Carrega camadas de camadas.json (gerado pelo tools-sprites-v1/build_layers.py).
    private void LoadLayerConfig()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Sprites", "layers.json");
        if (!File.Exists(path)) return;
        try
        {
            using var stream = File.OpenRead(path);
            using var doc = System.Text.Json.JsonDocument.Parse(stream);
            foreach (var el in doc.RootElement.EnumerateObject())
            {
                var name = el.Name;
                var r = el.Value;
                var cfg = new LayerConfig
                {
                    Kind = r.GetProperty("kind").GetString() ?? "chair",
                    FrameSize = r.GetProperty("frameSize").GetInt32(),
                    Shoulder = new Vector2(
                        r.GetProperty("shoulder")[0].GetSingle(),
                        r.GetProperty("shoulder")[1].GetSingle()),
                    UpperLen = r.GetProperty("upperLen").GetSingle(),
                    ForeLen = r.GetProperty("foreLen").GetSingle(),
                    BendSign = r.GetProperty("bend").GetSingle(),
                    WheelCenter = new Vector2(
                        r.GetProperty("wheel")[0].GetSingle(),
                        r.GetProperty("wheel")[1].GetSingle()),
                    WheelRadius = r.GetProperty("wheel")[2].GetSingle(),
                    WheelOrigin = new Vector2(
                        r.GetProperty("bigOrigin")[0].GetSingle(),
                        r.GetProperty("bigOrigin")[1].GetSingle()),
                    CasterCenter = new Vector2(
                        r.GetProperty("caster")[0].GetSingle(),
                        r.GetProperty("caster")[1].GetSingle()),
                    CasterRadius = r.GetProperty("caster")[2].GetSingle(),
                    CasterOrigin = new Vector2(
                        r.GetProperty("casterOrigin")[0].GetSingle(),
                        r.GetProperty("casterOrigin")[1].GetSingle()),
                    RimRadius = r.GetProperty("rimRadius").GetSingle(),
                    RestAngle = MathHelper.ToRadians(r.GetProperty("rest")[0].GetSingle()),
                    EndAngle = MathHelper.ToRadians(r.GetProperty("push")[1].GetSingle()),
                    UpperOrigin = new Vector2(
                        r.GetProperty("upperOrigin")[0].GetSingle(),
                        r.GetProperty("upperOrigin")[1].GetSingle()),
                    ForeOrigin = new Vector2(
                        r.GetProperty("foreOrigin")[0].GetSingle(),
                        r.GetProperty("foreOrigin")[1].GetSingle()),
                    Elbow = new Vector2(
                        r.GetProperty("elbow")[0].GetSingle(),
                        r.GetProperty("elbow")[1].GetSingle()),
                };
                // Carrega texturas das camadas (frame0-base, sem animação).
                cfg.Body = LoadTextureSafe(cfg.Kind + "/" + Path.GetFileNameWithoutExtension(name) + "_Corpo.png", name + "_Corpo");
                cfg.BigWheel = LoadTextureSafe(cfg.Kind + "/" + Path.GetFileNameWithoutExtension(name) + "_RodaGrande.png", name + "_RodaGrande");
                cfg.CasterWheel = LoadTextureSafe(cfg.Kind + "/" + Path.GetFileNameWithoutExtension(name) + "_Rodinha.png", name + "_Rodinha");
                cfg.UpperArm = LoadTextureSafe(cfg.Kind + "/" + Path.GetFileNameWithoutExtension(name) + "_BracoSup.png", name + "_BracoSup");
                cfg.ForeArm = LoadTextureSafe(cfg.Kind + "/" + Path.GetFileNameWithoutExtension(name) + "_Antebraco.png", name + "_Antebraco");
                layerConfigs[name] = cfg;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Falha ao carregar camadas: {ex.Message}");
        }
    }

    private LayerConfig cfgForKind(RivalKind kind) => kind switch
    {
        RivalKind.Sucata => layerConfigs.TryGetValue("RivalSucataMovimento", out var c) ? c : null!,
        RivalKind.Blindado => layerConfigs.TryGetValue("RivalBlindadoMovimento", out var c) ? c : null!,
        RivalKind.Neon => layerConfigs.TryGetValue("RivalNeonMovimento", out var c) ? c : null!,
        _ => layerConfigs.TryGetValue("RivalSucataMovimento", out var c2) ? c2 : null!,
    };

    private Texture2D LoadTextureSafe(string fallbackName, string fallbackName2)
    {
        // Tenta nomes alternativos; fallback para o frame0 original se a camada não existir.
        foreach (var p in new[] { fallbackName, fallbackName2 })
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Sprites", p + ".png");
            if (File.Exists(path))
            {
                using var stream = File.OpenRead(path);
                return Texture2D.FromStream(GraphicsDevice, stream);
            }
        }
        // Fallback: tenta o nome original do sprite frame0 (não deve falhar).
        return Texture2D.FromStream(GraphicsDevice,
            File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Sprites", fallbackName2 + ".png")));
    }

    // Desenha um disco de roda girado em torno de seu centro (espaco da textura).
    private void DrawWheel(Texture2D tex, Vector2 center, float angle, Color tint)
    {
        if (tex == null) return;
        var origin = new Vector2(tex.Width / 2f, tex.Height / 2f);
        batch.Draw(tex, center, null, tint, angle, origin, 1f, SpriteEffects.None, 0f);
    }

    // Desenha um segmento de braço (ombro->cotovelo ou cotovelo->mao).
    // originTex eh o ponto de origem na textura (proxima articulacao).
    private void DrawArmSegment(Texture2D tex, Vector2 jointPos, Vector2 originTex, float angle, Color tint)
    {
        if (tex == null) return;
        var originVec = new Vector2(originTex.X, originTex.Y);
        batch.Draw(tex, jointPos, null, tint, angle, originVec, 1f, SpriteEffects.None, 0f);
    }

    // Desenha um personagem com camadas: corpo estático, rodas girando pelo deslocamento,
    // braços por IK com a mão no aro durante a propulsão. Retorna true se desenhou camadas.
    private bool DrawLayeredCharacter(
        string key, Vector2 center, int size, bool faceRight, Color tint,
        ChairAnimation anim)
    {
        if (!layerConfigs.TryGetValue(key, out var cfg) || cfg.Body == null)
            return false;

        // Corpo base (desenhado primeiro, atrás de tudo).
        var bodyRect = new Rectangle((int)center.X - size / 2, (int)center.Y - size / 2, size, size);
        var flip = faceRight ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        batch.Draw(cfg.Body, bodyRect, null, tint, 0, Vector2.Zero, flip, 0f);

        // ----- Rodas girando em torno de seus centros -----
        var bigCenter = new Vector2(center.X + cfg.WheelCenter.X - cfg.WheelOrigin.X,
                                     center.Y + cfg.WheelCenter.Y - cfg.WheelOrigin.Y);
        var casterCenter = new Vector2(center.X + cfg.CasterCenter.X - cfg.CasterOrigin.X,
                                        center.Y + cfg.CasterCenter.Y - cfg.CasterOrigin.Y);

        // Ajusta para o centro do desenho (a roda fica na posição correta relativa ao centro do sprite):
        // o offset cfg.WheelCenter já é medido a partir do centro do quadro (frameSize/2).
        bigCenter.X += size / 2f - cfg.FrameSize / 2f;
        bigCenter.Y += size / 2f - cfg.FrameSize / 2f;
        casterCenter.X += size / 2f - cfg.FrameSize / 2f;
        casterCenter.Y += size / 2f - cfg.FrameSize / 2f;

        DrawWheel(cfg.BigWheel, bigCenter, -anim.WheelAngle, tint);
        DrawWheel(cfg.CasterWheel, casterCenter,
                  -anim.WheelAngle * (cfg.WheelRadius / MathF.Max(cfg.CasterRadius, 1f)), tint);

        // ----- Braço: ombro -> cotovelo -> mão -----
        // O ombro fica em posição relativa ao centro do sprite:
        var shoulder = new Vector2(center.X + cfg.Shoulder.X - cfg.FrameSize / 2f,
                                    center.Y + cfg.Shoulder.Y - cfg.FrameSize / 2f);

        // Calcula a posição da mão (mão no aro durante o empurrão, retorno por dentro).
        var hand = anim.GetHandPosition(
            new Vector2(cfg.WheelCenter.X, cfg.WheelCenter.Y),
            cfg.RimRadius,
            cfg.RestAngle,
            cfg.EndAngle,
            0f); // armPhaseOffset = 0 (apenas um braço animado por sprite)

        // Ajusta a mão para o centro do desenho:
        hand.X += size / 2f - cfg.FrameSize / 2f;
        hand.Y += size / 2f - cfg.FrameSize / 2f;

        // Ajusta o ombro para o centro do desenho (já foi ajustado acima via shoulder).

        // Resolve o braço (IK de dois ossos).
        (var elbow, _) = ChairAnimation.SolveArm(shoulder, hand,
            cfg.UpperLen, cfg.ForeLen, cfg.BendSign);

        // Desenha braço superior (ombro -> cotovelo).
        DrawArmSegment(cfg.UpperArm, shoulder, cfg.UpperOrigin,
                       MathF.Atan2(elbow.Y - shoulder.Y, elbow.X - shoulder.X), tint);

        // Desenha antebraço (cotovelo -> mão).
        DrawArmSegment(cfg.ForeArm, elbow, cfg.ForeOrigin,
                       MathF.Atan2(hand.Y - elbow.Y, hand.X - elbow.X), tint);

        return true;
    }
}
