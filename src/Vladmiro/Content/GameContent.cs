using Microsoft.Xna.Framework;
using Vladmiro.Core;
using Vladmiro.Entities;

namespace Vladmiro.Content;

public static class GameContent
{
    public static readonly ChairStats[] ChairStats =
    {
        // Common
        new(320f, 900f, 100f, 1f, 1f, 1.5f),
        // Sport
        new(450f, 1200f, 80f, 1.1f, 1.2f, 1.3f),
        // Electric
        new(350f, 950f, 100f, 1f, 1f, 1f),
        // Armored
        new(240f, 650f, 180f, 0.9f, 1.5f, 2f),
        // Infernal
        new(380f, 1000f, 90f, 1.1f, 1.3f, 1.2f),
        // Gravitational
        new(330f, 850f, 110f, 1.2f, 1.1f, 1.4f),
        // Legendary
        new(500f, 1300f, 150f, 1.3f, 1.4f, 1f)
    };

    public static readonly string[] ChairNames =
    {
        "Comum", "Esportiva", "Elétrica", "Blindada", "Infernal", "Gravitacional", "Lendária"
    };

    public static readonly string[] ChairDescriptions =
    {
        "Equilibrada e confiável. Ideal para iniciantes.",
        "Velocidade pura. Frágil, mas devastadora nas retas.",
        "Tecnologia avançada. Sinergias elétricas poderosas.",
        "Tanque de guerra. Lenta, mas quase indestrutível.",
        "Fogo interior. Velocidade e dano de fogo.",
        "Mestre da gravidade. Controle de campo único.",
        "A perfeição sobre rodas. Lendária em todos os aspectos."
    };

    public static readonly int[] ChairUnlockCosts = { 0, 3, 6, 9, 12, 15, 20 };

    public static readonly Part[] AllParts =
    {
        // Motor (Motor)
        new("motor_basic", "Motor Básico", PartSlot.Motor, 15f, 0f, 0f, 0f, 0f, "Aumento modesto de velocidade.", 1, Array.Empty<SynergyType>()),
        new("motor_turbo", "Motor Turbo", PartSlot.Motor, 40f, 0f, 0f, 0f, 0f, "Grande aumento de velocidade máxima.", 2, Array.Empty<SynergyType>()),
        new("motor_quantum", "Motor Quântico", PartSlot.Motor, 70f, 0f, 0f, 10f, 0f, "Velocidade extrema + chance de teleport curto.", 3, new[] { SynergyType.TemporalParadox }),

        // Chassi (Chassis)
        new("chassi_light", "Chassi Leve", PartSlot.Chassis, 10f, 0f, 0f, 0f, 0f, "Leve, melhora aceleração.", 1, Array.Empty<SynergyType>()),
        new("chassi_reinforced", "Chassi Reforçado", PartSlot.Chassis, -10f, 35f, 0f, 0f, 0f, "Muito durável, mas pesado.", 2, Array.Empty<SynergyType>()),
        new("chassi_carbon", "Chassi de Carbono", PartSlot.Chassis, 25f, 15f, 5f, 0f, 0f, "Leve e forte. O melhor dos dois mundos.", 3, new[] { SynergyType.MechanicalPhoenix }),

        // Rodas (Wheels)
        new("wheels_standard", "Rodas Padrão", PartSlot.Wheels, 0f, 0f, 0f, 0f, 0f, "Rodas comuns.", 1, Array.Empty<SynergyType>()),
        new("wheels_grip", "Rodas de Aderência", PartSlot.Wheels, -5f, 0f, 30f, 0f, 0f, "Curvas perfeitas, menos velocidade.", 2, Array.Empty<SynergyType>()),
        new("wheels_igneous", "Rodas Ígneas", PartSlot.Wheels, 30f, 0f, 0f, 15f, 0f, "Deixam rastro de fogo. Sinergia Infernal.", 2, new[] { SynergyType.AsphaltTrail }),

        // Buzina (Horn)
        new("horn_basic", "Buzina Simples", PartSlot.Horn, 0f, 0f, 0f, 0f, 0f, "Apenas barulho.", 1, Array.Empty<SynergyType>()),
        new("horn_sonic", "Buzina Sônica", PartSlot.Horn, 10f, 0f, 0f, 20f, 0f, "Onda de choque afasta inimigos.", 2, new[] { SynergyType.PortableBlackHole }),
        new("horn_reality", "Buzina da Realidade", PartSlot.Horn, 0f, 0f, 0f, 50f, 0f, "Distorce o espaço-tempo ao redor.", 3, new[] { SynergyType.TemporalParadox, SynergyType.CosmicStorm }),

        // Bateria (Battery)
        new("battery_standard", "Bateria Padrão", PartSlot.Battery, 0f, 5f, 0f, 0f, 0.2f, "Recarga de dash ligeiramente melhor.", 1, Array.Empty<SynergyType>()),
        new("battery_solar", "Bateria Solar", PartSlot.Battery, 20f, 10f, 0f, 0f, 0.5f, "Recarrega dash com luz. Cura passiva.", 2, Array.Empty<SynergyType>()),
        new("battery_void", "Bateria do Vazio", PartSlot.Battery, 0f, 0f, 0f, 0f, 1f, "Dash infinito, mas drena vida.", 3, new[] { SynergyType.AbsoluteZero }),

        // Acessório (Accessory)
        new("acc_shield", "Escudo Básico", PartSlot.Accessory, 0f, 10f, 0f, 0f, 0f, "Proteção extra.", 1, Array.Empty<SynergyType>()),
        new("acc_cosmic", "Escudo Cósmico", PartSlot.Accessory, 0f, 50f, 0f, 0f, 0f, "Grande regeneração de integridade.", 2, Array.Empty<SynergyType>()),
        new("acc_phoenix", "Emblema da Fênix", PartSlot.Accessory, 0f, 100f, 0f, 0f, 0f, "Ressuscita uma vez por run.", 3, new[] { SynergyType.MechanicalPhoenix }),

        // Propulsor (Propulsor)
        new("prop_basic", "Propulsor Simples", PartSlot.Propulsor, 10f, 0f, 0f, 0f, 0f, "Empurrão extra.", 1, Array.Empty<SynergyType>()),
        new("prop_nitro", "Nitro Duplo", PartSlot.Propulsor, 65f, 0f, 0f, 10f, 0f, "Explosão de velocidade. Sinergia Infernal.", 2, new[] { SynergyType.AsphaltTrail }),
        new("prop_warp", "Propulsor de Dobra", PartSlot.Propulsor, 40f, 0f, 0f, 0f, -0.5f, "Teleporta para frente. Dash recarrega mais lento.", 3, new[] { SynergyType.TemporalParadox }),

        // Núcleo (Core)
        new("core_basic", "Núcleo Básico", PartSlot.Core, 5f, 0f, 0f, 0f, 0f, "Pequeno bônus geral.", 1, Array.Empty<SynergyType>()),
        new("core_tesla", "Bobina Tesla", PartSlot.Core, 15f, 0f, 0f, 25f, 0f, "Raios em inimigos próximos. Sinergia Elétrica.", 2, new[] { SynergyType.ShortCircuit }),
        new("core_singularity", "Núcleo de Singularidade", PartSlot.Core, 0f, 0f, 0f, 50f, 0f, "Atrai inimigos e projéteis.", 3, new[] { SynergyType.PortableBlackHole, SynergyType.CosmicStorm })
    };

    public static readonly BiomeConfig[] Biomes =
    {
        new(BiomeType.AbandonedCity, "Cidade Abandonada",
            "Ruínas de uma metrópole ciclista. Entregadores dominam as ruas.",
            4, 6, 5, "#3a3a4a", new[] { "courier", "scavenger" }, "boss_courier_king"),

        new(BiomeType.BicycleFactory, "Fábrica de Bicicletas",
            "Linhas de montagem infinitas. Engrenagens ganham vida.",
            5, 8, 6, "#4a3a3a", new[] { "gearbot", "tandem" }, "boss_living_gear"),

        new(BiomeType.PedalHell, "Inferno das Pedaladas",
            "Onde ciclistas caem. Pelotões fantasmas patrulham.",
            6, 10, 7, "#4a1a1a", new[] { "phantom", "specter" }, "boss_phantom_peloton"),

        new(BiomeType.Fortress, "Fortaleza",
            "Última bastilha do Rei do Pedal. Tecnologia proibida.",
            8, 12, 8, "#1a1a3a", new[] { "elite", "war_machine" }, "boss_pedal_king")
    };

    public static readonly SynergyConfig[] Synergies =
    {
        new(SynergyType.RoadRage, "Fúria da Estrada",
            "Rodas de serra + Para-choque: Impacto corpo a corpo massivo.",
            ChairType.Common, new[] { "wheels_igneous", "chassi_reinforced" },
            (entity, ctx) => { },
            (entity, ctx, dt) =>
            {
                if (entity is PlayerEntity player && player.IsDrifting)
                {
                    foreach (var rival in ctx.Entities.OfType<RivalEntity>())
                    {
                        if (Vector2.Distance(player.Position, rival.Position) < 50)
                        {
                            rival.OnDamage(30f, ctx);
                        }
                    }
                }
            }),

        new(SynergyType.ShortCircuit, "Curto-Circuito",
            "Elétrica + Bobina Tesla: Raios fictícios encadeiam entre inimigos.",
            ChairType.Electric, new[] { "core_tesla" },
            (entity, ctx) => { },
            (entity, ctx, dt) =>
            {
                if (entity is PlayerEntity player && player.IsDrifting)
                {
                    player.GraceTime = Math.Max(player.GraceTime, 0.1f);
                }
            }),

        new(SynergyType.AsphaltTrail, "Rastro de Asfalto",
            "Infernal + Nitro Duplo: Fogo azul mágico deixa trilha danosa.",
            ChairType.Infernal, new[] { "wheels_igneous", "prop_nitro" },
            (entity, ctx) =>
            {
                // Create fire trail particles
            },
            (entity, ctx, dt) =>
            {
                if (entity is PlayerEntity player && player.IsDrifting)
                {
                    player.Velocity *= 1.005f;
                    // Spawn fire particles
                    ctx.AddParticle(new Particle
                    {
                        Position = player.Position,
                        Velocity = -player.Velocity * 0.1f + new Vector2(ctx.Rng.NextSingle() - 0.5f, ctx.Rng.NextSingle() - 0.5f) * 50f,
                        Color = Color.Lerp(Color.Orange, Color.Cyan, ctx.Rng.NextSingle()),
                        EndColor = Color.Transparent,
                        LifeTime = 0.5f,
                        MaxLifeTime = 0.5f,
                        Size = 8f,
                        EndSize = 0f
                    });
                }
            }),

        new(SynergyType.PortableBlackHole, "Buraco Negro Portátil",
            "Gravitacional + Buzina Sônica: Campo gravitacional atrai tudo.",
            ChairType.Gravitational, new[] { "horn_sonic" },
            (entity, ctx) => { },
            (entity, ctx, dt) =>
            {
                if (entity is PlayerEntity player && ctx.IsKeyPressed(Microsoft.Xna.Framework.Input.Keys.Q))
                {
                    player.GraceTime = 2f;
                    // Pull enemies
                    foreach (var rival in ctx.Entities.OfType<RivalEntity>())
                    {
                        var dir = player.Position - rival.Position;
                        if (dir.Length() < 300)
                        {
                            rival.Velocity += Vector2.Normalize(dir) * 500f * dt;
                        }
                    }
                    ctx.TriggerScreenShake(15f, 0.3f);
                }
            }),

        new(SynergyType.AbsoluteZero, "Zero Absoluto",
            "Congela o tempo ao redor. Inimigos ficam lentos.",
            ChairType.Electric, new[] { "battery_void", "core_tesla" },
            (entity, ctx) => { },
            (entity, ctx, dt) =>
            {
                if (entity is PlayerEntity player && player.DashTime > 0)
                {
                    foreach (var rival in ctx.Entities.OfType<RivalEntity>())
                    {
                        rival.Velocity *= 0.5f;
                    }
                }
            }),

        new(SynergyType.CosmicStorm, "Tempestade Cósmica",
            "Estrelas cadentes caem aleatoriamente causando dano em área.",
            ChairType.Legendary, new[] { "horn_reality", "core_singularity" },
            (entity, ctx) => { },
            (entity, ctx, dt) =>
            {
                if (entity is PlayerEntity player && ctx.Rng.NextSingle() < 0.02f)
                {
                    var pos = player.Position + new Vector2(ctx.Rng.NextSingle() - 0.5f, ctx.Rng.NextSingle() - 0.5f) * 400f;
                    ctx.AddEntity(new MeteorEntity(pos));
                }
            }),

        new(SynergyType.TemporalParadox, "Paradoxo Temporal",
            "Dash cria clones temporários que atacam junto.",
            ChairType.Legendary, new[] { "motor_quantum", "prop_warp" },
            (entity, ctx) => { },
            (entity, ctx, dt) =>
            {
                if (entity is PlayerEntity player && player.DashTime > 0)
                {
                    // Create ghost trail
                    ctx.AddParticle(new Particle
                    {
                        Position = player.Position,
                        Velocity = Vector2.Zero,
                        Color = Color.Lerp(Color.Cyan, Color.Magenta, ctx.Rng.NextSingle()),
                        EndColor = Color.Transparent,
                        LifeTime = 0.3f,
                        MaxLifeTime = 0.3f,
                        Size = player.Bounds.Width,
                        EndSize = 0f
                    });
                }
            }),

        new(SynergyType.MechanicalPhoenix, "Fênix Mecânica",
            "Ressuscita com poder total uma vez. Chassi de Carbono + Emblema.",
            ChairType.Legendary, new[] { "chassi_carbon", "acc_phoenix" },
            (entity, ctx) =>
            {
                if (entity is PlayerEntity player)
                {
                    player.Tags["phoenix_used"] = false;
                }
            },
            (entity, ctx, dt) =>
            {
                if (entity is PlayerEntity player && player.Health <= 0 && !(bool)player.Tags.GetValueOrDefault("phoenix_used", false))
                {
                    player.Tags["phoenix_used"] = true;
                    player.Health = player.MaxHealth;
                    ctx.Shield = ctx.MaxShield;
                    ctx.TriggerScreenShake(30f, 1f);
                    // Explosion effect
                    for (int i = 0; i < 30; i++)
                    {
                        ctx.AddParticle(new Particle
                        {
                            Position = player.Position,
                            Velocity = new Vector2(ctx.Rng.NextSingle() - 0.5f, ctx.Rng.NextSingle() - 0.5f) * 300f,
                            Color = Color.Gold,
                            EndColor = Color.Transparent,
                            LifeTime = 1f,
                            MaxLifeTime = 1f,
                            Size = 10f,
                            EndSize = 0f
                        });
                    }
                }
            })
    };

    public static Part GetRandomPart(Random rng, int stage, PartSlot? excludeSlot = null)
    {
        var available = AllParts.Where(p => excludeSlot == null || p.Slot != excludeSlot).ToArray();
        return WeightedPick(rng, stage, available);
    }

    public static Part GetRandomPartForSlot(Random rng, int stage, PartSlot slot)
    {
        var available = AllParts.Where(p => p.Slot == slot).ToArray();
        return WeightedPick(rng, stage, available);
    }

    private static Part WeightedPick(Random rng, int stage, Part[] available)
    {
        // Weight by rarity and stage
        var weights = available.Select(p => (float)Math.Pow(2, p.Rarity - 1) * (1 + stage * 0.2f)).ToArray();
        var total = weights.Sum();
        var roll = rng.NextSingle() * total;
        var accum = 0f;
        for (int i = 0; i < available.Length; i++)
        {
            accum += weights[i];
            if (roll <= accum) return available[i];
        }
        return available[^1];
    }

    public static Part[] GenerateRewardOffers(Random rng, int stage, Dictionary<PartSlot, Part> equipped)
    {
        var offers = new List<Part>();
        var usedSlots = equipped.Keys.ToHashSet();

        for (int i = 0; i < 3; i++)
        {
            PartSlot slot;
            var availableSlots = Enum.GetValues<PartSlot>().Where(s => !usedSlots.Contains(s)).ToArray();
            if (availableSlots.Length == 0)
            {
                slot = (PartSlot)rng.Next(Enum.GetValues<PartSlot>().Length);
            }
            else
            {
                slot = availableSlots[rng.Next(availableSlots.Length)];
            }
            usedSlots.Add(slot);
            // Must draw a part OF the chosen slot (previously drew excluding it — bug).
            offers.Add(GetRandomPartForSlot(rng, stage, slot));
        }
        return offers.ToArray();
    }

    public static SynergyType CheckSynergies(ChairType chair, IEnumerable<Part> parts)
    {
        var partNames = parts.Select(p => p.Id).ToHashSet();
        foreach (var synergy in Synergies)
        {
            if (synergy.RequiredChair == chair &&
                synergy.RequiredPartIds.All(id => partNames.Contains(id)))
            {
                return synergy.Type;
            }
        }
        return SynergyType.None;
    }
}

public sealed class MeteorEntity : Entity
{
    private float _lifeTime = 2f;
    private Vector2 _target;
    private bool _landed;

    public MeteorEntity(Vector2 target)
    {
        Type = EntityType.Effect;
        _target = target;
        Position = target + new Vector2(0, -600);
        Velocity = new Vector2(0, 800f);
        RenderLayer = 12;
        BoundWidth = 20; BoundHeight = 20;
        Tint = Color.OrangeRed;
    }

    public override void Update(GameContext context, float dt)
    {
        base.Update(context, dt);
        _lifeTime -= dt;

        if (!_landed && Position.Y >= _target.Y)
        {
            _landed = true;
            Velocity = Vector2.Zero;
            Position = _target;
            context.TriggerScreenShake(8f, 0.2f);

            // Damage in radius
            foreach (var rival in context.Entities.OfType<RivalEntity>())
            {
                if (Vector2.Distance(rival.Position, Position) < 80)
                {
                    rival.OnDamage(50f, context);
                }
            }

            // Explosion particles
            for (int i = 0; i < 15; i++)
            {
                context.AddParticle(new Particle
                {
                    Position = Position,
                    Velocity = new Vector2(context.Rng.NextSingle() - 0.5f, context.Rng.NextSingle() - 0.5f) * 200f,
                    Color = Color.Lerp(Color.Red, Color.Yellow, context.Rng.NextSingle()),
                    EndColor = Color.Transparent,
                    LifeTime = 0.5f,
                    MaxLifeTime = 0.5f,
                    Size = 6f,
                    EndSize = 0f
                });
            }
        }

        if (_lifeTime <= 0) IsActive = false;
    }
}