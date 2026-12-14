using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Vladmiro;

public sealed partial class ArcadeGame
{
    private enum LevelUpgrade { Speed, Acceleration, DashDamage, DashRecharge, Magnet, Repair }

    private static readonly (string Name, string Description)[] LevelUpgradeLabels =
    [
        ("MARCHA LONGA", "+8% velocidade"),
        ("ARRANCADA", "+12% aceleracao"),
        ("IMPACTO", "+0,25 dano no chefe"),
        ("NITRO RAPIDO", "-10% recarga"),
        ("IMA DE CRISTAIS", "+20 alcance de XP"),
        ("REMENDO", "+35 integridade")
    ];

    private readonly int[] levelUpgradeRanks = new int[6];
    private readonly List<Vector2> experienceCrystals = [];
    private LevelUpgrade[] levelOffers = [];
    private int runLevel = 1;
    private int runExperience;
    private int ExperienceRequired => 16 + (runLevel - 1) * 8;
    private bool LevelChoicePending => levelOffers.Length > 0;
    private int UpgradeRank(LevelUpgrade upgrade) => levelUpgradeRanks[(int)upgrade];

    private void ResetRunExperience()
    {
        runLevel = 1;
        runExperience = 0;
        Array.Clear(levelUpgradeRanks);
        experienceCrystals.Clear();
        levelOffers = [];
    }

    private void AddExperience(int amount)
    {
        if (runMode != RunMode.Campaign) return;
        runExperience += amount;
        if (LevelChoicePending || runExperience < ExperienceRequired) return;

        runExperience -= ExperienceRequired;
        runLevel++;
        LevelUpgrade[] pool = Enum.GetValues<LevelUpgrade>();
        new Random(unchecked(runSeed * 397 ^ runLevel)).Shuffle(pool);
        levelOffers = pool[..3];
    }

    private void RemoveDefeatedRival(int index)
    {
        if (runMode == RunMode.Campaign)
            experienceCrystals.Add(rivals[index]);
        rivals.RemoveAt(index);
        if (index >= rivalKinds.Length) return;
        rivalKinds = rivalKinds.Where((_, i) => i != index).ToArray();
        rivalTimers = rivalTimers.Where((_, i) => i != index).ToArray();
        rivalLocks = rivalLocks.Where((_, i) => i != index).ToArray();
    }

    private int RemoveDefeatedRivals(Predicate<Vector2> matches)
    {
        int defeated = 0;
        for (int i = rivals.Count - 1; i >= 0; i--)
        {
            if (!matches(rivals[i])) continue;
            RemoveDefeatedRival(i);
            defeated++;
        }
        return defeated;
    }

    private void CollectExperience(float dt)
    {
        float radius = 54 + UpgradeRank(LevelUpgrade.Magnet) * 20;
        for (int i = experienceCrystals.Count - 1; i >= 0; i--)
        {
            Vector2 delta = position - experienceCrystals[i];
            float distance = delta.Length();
            if (distance <= 19)
            {
                experienceCrystals.RemoveAt(i);
                AddExperience(5);
            }
            else if (distance < radius)
            {
                experienceCrystals[i] += delta * (Math.Min(distance, 420 * dt) / distance);
            }
        }
    }

    private void DrawExperienceCrystals()
    {
        foreach (Vector2 crystal in experienceCrystals)
        {
            int x = (int)crystal.X;
            int y = (int)crystal.Y;
            Box(x - 4, y - 3, 8, 6, Color.MediumPurple);
            Box(x - 2, y - 5, 4, 10, Color.MediumPurple);
            Box(x - 1, y - 3, 2, 3, Color.White);
        }
    }

    private void DrawExperience()
    {
        if (runMode != RunMode.Campaign) return;
        Text($"NV {runLevel}", 860, 7, Color.Violet);
        Bar(315, 55, 222, (float)runExperience / ExperienceRequired, Color.MediumPurple);
    }

    private void PickLevelUpgrade(KeyboardState keys, GamePadState pad, bool clicked)
    {
        int choice = Press(keys, Keys.D1) || (pad.IsButtonDown(Buttons.X) && previousPad.IsButtonUp(Buttons.X)) ? 0
            : Press(keys, Keys.D2) || (pad.IsButtonDown(Buttons.A) && previousPad.IsButtonUp(Buttons.A)) ? 1
            : Press(keys, Keys.D3) || (pad.IsButtonDown(Buttons.B) && previousPad.IsButtonUp(Buttons.B)) ? 2 : -1;

        if (clicked)
        {
            var mouse = Mouse.GetState().Position;
            for (int i = 0; i < levelOffers.Length; i++)
                if (RewardCard(i).Contains(mouse)) choice = i;
        }
        if (choice < 0) return;

        LevelUpgrade upgrade = levelOffers[choice];
        if (upgrade == LevelUpgrade.Repair)
            shield = Math.Min(integrity[model], shield + 35);
        else
            levelUpgradeRanks[(int)upgrade]++;

        levelOffers = [];
        AddExperience(0);
    }

    private void DrawLevelOffers()
    {
        Box(0, 64, 960, 448, new Color(14, 11, 24, 245));
        string title = $"NIVEL {runLevel}";
        Text(title, 480 - title.Length * 11 / 2, 104, Color.Violet);
        Text("ESCOLHA UMA MELHORIA", 370, 134);
        var mouse = Mouse.GetState().Position;
        string[] shortcuts = ["1 / X", "2 / A", "3 / B"];
        for (int i = 0; i < levelOffers.Length; i++)
        {
            var card = RewardCard(i);
            var (name, description) = LevelUpgradeLabels[(int)levelOffers[i]];
            Box(card.X, card.Y, card.Width, card.Height, card.Contains(mouse)
                ? new Color(71, 49, 91) : new Color(37, 29, 54));
            Box(card.X, card.Y, card.Width, 3, Color.MediumPurple);
            Text(shortcuts[i], card.X + 16, card.Y + 18, Color.Violet);
            Text(name, card.X + 16, card.Y + 70);
            Text(description, card.X + 16, card.Y + 105, Color.LightGray);
        }
    }
}
