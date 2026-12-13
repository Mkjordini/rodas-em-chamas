using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Vladmiro.Entities;

namespace Vladmiro.Core;

public enum GameState
{
    MainMenu,
    Garage,
    Playing,
    Reward,
    Paused,
    GameOver,
    Victory,
    Settings,
    Credits
}

public enum ChairType : byte
{
    Common = 0,
    Sport = 1,
    Electric = 2,
    Armored = 3,
    Infernal = 4,
    Gravitational = 5,
    Legendary = 6
}

public enum PartSlot
{
    Wheels,
    Motor,
    Chassis,
    Horn,
    Battery,
    Accessory,
    Propulsor,
    Core
}

public enum BiomeType : byte
{
    AbandonedCity = 0,
    BicycleFactory = 1,
    PedalHell = 2,
    Fortress = 3
}

public enum SynergyType
{
    None,
    RoadRage,
    ShortCircuit,
    AsphaltTrail,
    PortableBlackHole,
    AbsoluteZero,
    CosmicStorm,
    TemporalParadox,
    MechanicalPhoenix
}

public readonly record struct ChairStats(
    float Speed,
    float Acceleration,
    float Integrity,
    float Grip,
    float Impact,
    float DashRecharge
);

public readonly record struct Part(
    string Id,
    string Name,
    PartSlot Slot,
    float SpeedBonus,
    float RepairAmount,
    float GripBonus,
    float ImpactBonus,
    float DashBonus,
    string Description,
    int Rarity,
    SynergyType[] SynergyTags
);

public readonly record struct BiomeConfig(
    BiomeType Type,
    string Name,
    string Description,
    int MinRivals,
    int MaxRivals,
    int PartsCount,
    string BackgroundColor,
    string[] EnemyTypes,
    string BossId
);

public readonly record struct SynergyConfig(
    SynergyType Type,
    string Name,
    string Description,
    ChairType RequiredChair,
    string[] RequiredPartIds,
    Action<Entity, GameContext> OnActivate,
    Action<Entity, GameContext, float> OnUpdate
);

public interface ISystem
{
    int Priority { get; }
    void Update(GameContext context, float dt);
}

public interface IRenderable
{
    int RenderLayer { get; }
    void Draw(GameContext context, SpriteBatch batch);
}

public interface IUpdatable
{
    void Update(GameContext context, float dt);
}