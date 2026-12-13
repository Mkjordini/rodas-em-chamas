using Vladmiro.Core;
using Xunit;

namespace Vladmiro.Tests;

public sealed class ProgressionTests
{
    [Fact]
    public void NewProgression_CommonChairUnlocked_ByDefault()
    {
        var p = new Progression();
        Assert.True(p.IsChairUnlocked(ChairType.Common));
        Assert.False(p.IsChairUnlocked(ChairType.Legendary));
        Assert.Equal(0, p.GoldenGears);
    }

    [Fact]
    public void UnlockChair_WithEnoughGears_SucceedsAndDeductsCost()
    {
        var p = new Progression { GoldenGears = 10 };
        bool ok = p.UnlockChair(ChairType.Sport, cost: 3);

        Assert.True(ok);
        Assert.True(p.IsChairUnlocked(ChairType.Sport));
        Assert.Equal(7, p.GoldenGears);
    }

    [Fact]
    public void UnlockChair_WithoutEnoughGears_Fails()
    {
        var p = new Progression { GoldenGears = 1 };
        bool ok = p.UnlockChair(ChairType.Legendary, cost: 20);

        Assert.False(ok);
        Assert.False(p.IsChairUnlocked(ChairType.Legendary));
        Assert.Equal(1, p.GoldenGears);
    }

    [Fact]
    public void UnlockChair_DoubleUnlock_IsHarmless()
    {
        var p = new Progression { GoldenGears = 20 };
        Assert.True(p.UnlockChair(ChairType.Sport, cost: 3));
        Assert.False(p.UnlockChair(ChairType.Sport, cost: 3));
    }

    [Fact]
    public void Stats_Accumulate()
    {
        var p = new Progression();
        p.AddStat("parts_collected", 5);
        p.AddStat("parts_collected", 3);
        Assert.Equal(8, p.GetStat("parts_collected"));
        Assert.Equal(0, p.GetStat("missing"));
    }
}
