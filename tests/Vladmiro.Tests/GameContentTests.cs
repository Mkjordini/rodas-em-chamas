using Vladmiro.Content;
using Vladmiro.Core;
using Xunit;

namespace Vladmiro.Tests;

public sealed class GameContentTests
{
    [Fact]
    public void ChairStats_HasSevenChairs_WithPositiveStats()
    {
        Assert.Equal(7, GameContent.ChairStats.Length);
        Assert.Equal(7, GameContent.ChairNames.Length);
        Assert.Equal(7, GameContent.ChairDescriptions.Length);
        Assert.Equal(7, GameContent.ChairUnlockCosts.Length);
        Assert.Equal(0, GameContent.ChairUnlockCosts[0]);

        foreach (var s in GameContent.ChairStats)
        {
            Assert.True(s.Speed > 0);
            Assert.True(s.Acceleration > 0);
            Assert.True(s.Integrity > 0);
            Assert.True(s.DashRecharge > 0);
        }
    }

    [Fact]
    public void AllParts_IdsAreUnique_AndCoverAllSlots()
    {
        var ids = GameContent.AllParts.Select(p => p.Id).ToHashSet();
        Assert.Equal(GameContent.AllParts.Length, ids.Count);

        foreach (var slot in Enum.GetValues<PartSlot>())
            Assert.Contains(GameContent.AllParts, p => p.Slot == slot);
    }

    [Fact]
    public void GetRandomPart_RespectsExcludedSlot()
    {
        var rng = new Random(42);
        for (int i = 0; i < 200; i++)
        {
            var part = GameContent.GetRandomPart(rng, stage: 2, excludeSlot: PartSlot.Core);
            Assert.NotEqual(PartSlot.Core, part.Slot);
        }
    }

    [Fact]
    public void GenerateRewardOffers_AlwaysReturnsThree_AndAvoidsEquippedSlotsWhenPossible()
    {
        var rng = new Random(7);
        var equipped = new Dictionary<PartSlot, Part>
        {
            [PartSlot.Core] = GameContent.AllParts.First(p => p.Id == "core_tesla")
        };

        var offers = GameContent.GenerateRewardOffers(rng, stage: 2, equipped);

        Assert.Equal(3, offers.Length);
        Assert.DoesNotContain(offers, p => p.Slot == PartSlot.Core);
        // Offers should have distinct slots (best effort)
        Assert.Equal(3, offers.Select(p => p.Slot).Distinct().Count());
    }

    [Fact]
    public void CheckSynergies_ShortCircuit_RequiresElectricChairAndTesla()
    {
        var tesla = GameContent.AllParts.First(p => p.Id == "core_tesla");

        Assert.Equal(SynergyType.ShortCircuit,
            GameContent.CheckSynergies(ChairType.Electric, new[] { tesla }));
        Assert.Equal(SynergyType.None,
            GameContent.CheckSynergies(ChairType.Common, new[] { tesla }));
        Assert.Equal(SynergyType.None,
            GameContent.CheckSynergies(ChairType.Electric, Array.Empty<Part>()));
    }

    [Fact]
    public void CheckSynergies_AsphaltTrail_RequiresBothParts()
    {
        var wheels = GameContent.AllParts.First(p => p.Id == "wheels_igneous");
        var nitro = GameContent.AllParts.First(p => p.Id == "prop_nitro");

        Assert.Equal(SynergyType.None,
            GameContent.CheckSynergies(ChairType.Infernal, new[] { wheels }));
        Assert.Equal(SynergyType.AsphaltTrail,
            GameContent.CheckSynergies(ChairType.Infernal, new[] { wheels, nitro }));
    }

    [Fact]
    public void Biomes_HasFourStages_EachWithBossAndParts()
    {
        Assert.Equal(4, GameContent.Biomes.Length);
        foreach (var b in GameContent.Biomes)
        {
            Assert.True(b.MaxRivals >= b.MinRivals && b.MinRivals > 0);
            Assert.True(b.PartsCount > 0);
            Assert.False(string.IsNullOrWhiteSpace(b.BossId));
            Assert.NotEmpty(b.EnemyTypes);
        }
    }
}
