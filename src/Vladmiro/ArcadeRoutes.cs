using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Vladmiro;

internal enum RouteKind { Standard, Oil, Workshop, Elite }

internal sealed record Route(RouteKind Kind, string Name, string Detail, string Benefit, int Gears)
{
    public static readonly Route Standard = new(RouteKind.Standard, "Pista Principal", "Rivais em ritmo normal", "3 engrenagens", 3);
    public static readonly Route Oil = new(RouteKind.Oil, "Avenida Engraxada", "Duas zonas de oleo", "6 engrenagens", 6);
    public static readonly Route Workshop = new(RouteKind.Workshop, "Box Clandestino", "Sem chefe nem combate", "+50% integridade / 1 peca comum", 0);
    public static readonly Route Elite = new(RouteKind.Elite, "Racha Subterraneo", "Rivais 50% mais rapidos", "5 engrenagens / 1 peca rara", 5);

    public string Risk(int nextStage) => Kind switch
    {
        RouteKind.Standard => "Risco baixo",
        RouteKind.Oil => "Risco medio: derrape no oleo",
        RouteKind.Workshop => "Sem risco: sem chefe",
        RouteKind.Elite => "Risco alto: rivais +50% vel.",
        _ => ""
    };

    public string Reward(int nextStage) => Kind switch
    {
        RouteKind.Standard => "Recompensa: 3 engrenagens",
        RouteKind.Oil => "Recompensa: 6 engrenagens",
        RouteKind.Workshop => "Repara + peca comum",
        RouteKind.Elite => "+5 engrenagens",
        _ => ""
    };

    public string RewardLine2() => Kind == RouteKind.Elite ? "Peca rara garantida" : "";
}

public sealed partial class ArcadeGame
{
    private Route route = Route.Standard;
    private Route[] routeChoices = [];
    private string workshopReport = "";
    private readonly List<Rectangle> oilPatches = new();
    private readonly Dictionary<Rectangle, float> oilFires = new();
    private float sonicTurn, lastDriftAngle, electricCooldown, springCooldown, rivalStun, pulseLife;
    private Vector2 pulseCenter;
    private float pulseRadius;
    private Color pulseColor;
    private bool trackingDrift;

    private bool HasPart(string name) => equipped.Values.Any(part => part.Name == name);
    private float RivalSpeed => (45 + stage * 20 + progress.Runs * 2) * (route.Kind == RouteKind.Elite ? 1.5f : 1f);
    private int RivalCount => 4 + stage * 2 + Math.Min(progress.Runs / 2, 4);

    private void OfferRoutes()
    {
        Route[] pool = stage == 3 ? [Route.Standard, Route.Oil, Route.Elite]
            : [Route.Standard, Route.Oil, Route.Workshop, Route.Elite];
        rng.Shuffle(pool);
        routeChoices = pool[..2];
    }

    private static Rectangle RouteCard(int i) => new(130 + i * 365, 180, 335, 175);

    private void PickRoute(KeyboardState keyboard, GamePadState pad, bool click)
    {
        var mouse = Mouse.GetState();
        int choice = Press(keyboard, Keys.D1) || (pad.IsButtonDown(Buttons.X) && previousPad.IsButtonUp(Buttons.X)) ? 0
            : Press(keyboard, Keys.D2) || (pad.IsButtonDown(Buttons.A) && previousPad.IsButtonUp(Buttons.A)) ? 1 : -1;
        if (click)
        {
            for (int i = 0; i < routeChoices.Length; i++)
                if (RouteCard(i).Contains(mouse.Position)) choice = i;
        }
        if (choice < 0) return;
        route = routeChoices[choice];
        routeChoices = [];
        stage++;
        Arena();
        if (route.Kind != RouteKind.Workshop) return;

        float before = shield;
        shield = Math.Min(integrity[model], shield + integrity[model] * .5f);
        ArcadePart[] common = Catalog.Parts.Where(part => !part.Rare).ToArray();
        var part = common[rng.Next(common.Length)];
        Equip(part);
        workshopReport = $"Oficina: +{(shield - before):0} reparo | Peca: {part.Name} ({part.Slot})";
        OfferRoutes();
    }

    private void Equip(ArcadePart part)
    {
        if (part.Slot == "Consumivel")
        {
            shield = Math.Min(integrity[model], shield + integrity[model] * .5f);
            return;
        }
        equipped[part.Slot] = part;
        bonus = equipped.Values.Sum(item => item.Speed);
        shield = Math.Min(integrity[model], shield + part.Repair);
    }

    private ArcadePart[] RewardOffers()
    {
        ArcadePart[] pool = Catalog.Parts.ToArray();
        rng.Shuffle(pool);
        if (route.Kind != RouteKind.Elite) return pool[..3];
        ArcadePart rare = pool.First(part => part.Rare);
        return [rare, ..pool.Where(part => part != rare).Take(2)];
    }

    private void DrawRoutes()
    {
        Box(0, 64, 960, 476, new Color(10, 16, 28, 245));
        Text("ESCOLHA A PROXIMA ROTA", 360, 101, Color.Turquoise);
        if (route.Kind == RouteKind.Workshop && workshopReport.Length > 0)
            Text(workshopReport, (960 - workshopReport.Length * 11) / 2, 132, Color.LawnGreen);
        for (int i = 0; i < routeChoices.Length; i++)
        {
            var bounds = RouteCard(i);
            var option = routeChoices[i];
            bool hover = bounds.Contains(Mouse.GetState().Position);
            bool rare = option.Kind == RouteKind.Elite;
            Box(bounds.X, bounds.Y, bounds.Width, bounds.Height, hover ? new Color(37, 77, 82) : new Color(23, 34, 51));
            Box(bounds.X, bounds.Y, bounds.Width, 3, rare ? Gold : Color.Turquoise);
            Text(i == 0 ? "1 / X" : "2 / A", bounds.X + 13, bounds.Y + 18, rare ? Gold : Color.Turquoise);
            Text(option.Name, bounds.X + 13, bounds.Y + 51);
            Text(option.Detail, bounds.X + 13, bounds.Y + 82);
            Text(option.Risk(stage + 1), bounds.X + 13, bounds.Y + 106,
                option.Kind == RouteKind.Workshop ? Color.LawnGreen : Color.OrangeRed);
            Text(option.Reward(stage + 1), bounds.X + 13, bounds.Y + 130, rare ? Gold : Color.Turquoise);
            if (option.RewardLine2().Length > 0)
                Text(option.RewardLine2(), bounds.X + 13, bounds.Y + 152, Gold);
            if (rare) Text("PECA RARA", bounds.X + bounds.Width - 9 * 11 - 13, bounds.Y + 18, Gold);
        }
    }

    private void ResetRouteEffects()
    {
        oilPatches.Clear();
        oilFires.Clear();
        if (route.Kind == RouteKind.Oil)
        {
            oilPatches.Add(new Rectangle(rng.Next(290, 390), 340, 170, 73));
            oilPatches.Add(new Rectangle(rng.Next(560, 670), 140, 165, 72));
        }
        else if (stage is 2 or 4 && route.Kind != RouteKind.Workshop)
            oilPatches.Add(new Rectangle(rng.Next(350, 560), 345, 140, 65));
        sonicTurn = electricCooldown = springCooldown = rivalStun = pulseLife = 0;
        trackingDrift = false;
    }

    private void Pulse(Vector2 center, float radius, Color color, float stun)
    {
        pulseCenter = center;
        pulseRadius = radius;
        pulseColor = color;
        pulseLife = .28f;
        rivalStun = Math.Max(rivalStun, stun);
        shake = .20f;
        Play("impact");
        Burst(center, color, 20);
    }

    private void SpawnConsumable(Vector2 at)
    {
        consumables.Add(at);
        consumableTypes.Add(8f);
    }

    private void RemoveNear(Vector2 center, float radius)
    {
        for (int i = rivals.Count - 1; i >= 0; i--)
        {
            if (Vector2.DistanceSquared(center, rivals[i]) >= radius * radius) continue;
            Burst(rivals[i], pulseColor, 7);
            RemoveDefeatedRival(i);
            AddPoints(80);
        }
    }

    private void WallImpact()
    {
        if (velocity.LengthSquared() < 32400 || springCooldown > 0) return;
        springCooldown = .55f;
        bool spring = HasPart("Parachoque de Molas");
        if (dashTime > 0 && spring && HasPart("Nitro Duplo"))
        {
            Pulse(position, 160, Color.LightSkyBlue, .8f);
            if (bossActive && Vector2.DistanceSquared(position, boss) < 160 * 160) HurtBoss();
        }
        if (grace <= 0)
        {
            shield -= spring ? 2 : 7;
            grace = .45f;
            if (spring) tookDamageThisStage = tookDamageThisRun = true;
            if (!spring)
            {
                lastDamageSource = DamageSource.Wall;
                lastDamageDetail = "impacto na parede";
                damageWall++;
            }
        }
        // Feedback visual e sonoro ao bater na parede
        OnWallImpact();
    }

    // Chama feedback de colisão com parede no contexto do ArcadeGame (shake, rumble, partículas)
    partial void OnWallImpact();

    private void UpdatePartEffects(float dt, bool drift)
    {
        electricCooldown -= dt;
        springCooldown -= dt;
        rivalStun -= dt;
        pulseLife -= dt;
        bool magnet = HasPart("Ima de Sucata");
        bool electric = magnet && model == 2 && drift;
        if (electric)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                var delta = position - parts[i];
                if (delta.LengthSquared() is > 1 and < 14400)
                    parts[i] += Vector2.Normalize(delta) * 145 * dt;
            }
            if (electricCooldown <= 0 && rivals.Any(rival => Vector2.DistanceSquared(rival, position) < 4096))
            {
                electricCooldown = .65f;
                Pulse(position, 64, Color.LightSkyBlue, .15f);
                RemoveNear(position, 64);
            }
        }

        foreach (var patch in oilPatches)
        {
            if (oilFires.TryGetValue(patch, out float remaining))
            {
                if (remaining <= dt) oilFires[patch] = 0;
                else
                {
                    oilFires[patch] = remaining - dt;
                    RemoveDefeatedRivals(rival => patch.Contains(rival.ToPoint()));
                }
            }
            else if (HasPart("Oleo Reaproveitado") && HasPart("Rodas Igneas") && patch.Contains(position.ToPoint()))
            {
                oilFires[patch] = 4;
                Burst(position, Color.OrangeRed, 16);
            }
            if (oilFires.TryGetValue(patch, out remaining) && remaining == 0 && !patch.Contains(position.ToPoint()))
                oilFires.Remove(patch);
        }

        bool canTurn = drift && velocity.LengthSquared() > 3600 && HasPart("Volante Aliviado") && HasPart("Buzina Sonica");
        if (!canTurn)
        {
            trackingDrift = false;
            sonicTurn = 0;
            return;
        }
        float angle = MathF.Atan2(velocity.Y, velocity.X);
        if (trackingDrift) sonicTurn += MathHelper.WrapAngle(angle - lastDriftAngle);
        trackingDrift = true;
        lastDriftAngle = angle;
        if (MathF.Abs(sonicTurn) < MathHelper.TwoPi) return;
        sonicTurn = 0;
        Pulse(position, 130, Color.Turquoise, .55f);
        RemoveNear(position, 130);
        if (bossActive && Vector2.DistanceSquared(position, boss) < 130 * 130) HurtBoss();
    }

    private void DrawRouteEffects()
    {
        foreach (var patch in oilPatches)
        {
            bool burning = oilFires.TryGetValue(patch, out float time) && time > 0;
            batch.Draw(pixel, patch, burning ? Color.OrangeRed * .68f : new Color(62, 37, 87));
            if (burning)
                for (int x = patch.Left + 8; x < patch.Right; x += 17)
                    Box(x, patch.Center.Y + (int)(MathF.Sin(effectClock * 15 + x) * 15), 5, 9, Color.Goldenrod);
        }
        if (pulseLife <= 0) return;
        float radius = pulseRadius * (1 - pulseLife / .32f);
        for (int i = 0; i < 48; i++)
        {
            float a = i * MathHelper.TwoPi / 48;
            Box((int)(pulseCenter.X + MathF.Cos(a) * radius), (int)(pulseCenter.Y + MathF.Sin(a) * radius),
                4, 4, pulseColor * Math.Clamp(pulseLife * 5, 0, 1));
        }
    }
}
