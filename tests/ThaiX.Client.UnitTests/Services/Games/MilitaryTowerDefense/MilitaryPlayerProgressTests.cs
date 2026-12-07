using ThaiX.Client.Services.Games.MilitaryTowerDefense;

namespace ThaiX.Client.UnitTests.Services.Games.MilitaryTowerDefense;

public sealed class MilitaryPlayerProgressTests
{
    [Fact]
    public void CreateNew_UsesLegacyDefaultCreditsFundsAndUnlocks()
    {
        var progress = MilitaryPlayerProgress.CreateNew();

        progress.Credits.Should().Be(1000);
        progress.StartingFunds.Should().Be(500);
        progress.IsTowerUnlocked(2).Should().BeTrue();
        progress.IsTowerUnlocked(3).Should().BeTrue();
        progress.IsTowerUnlocked(4).Should().BeTrue();
        progress.IsTowerUnlocked(13).Should().BeTrue();
        progress.IsLevelUnlocked(0).Should().BeTrue();
        progress.TowerUnlocks.Should().HaveCount(20);
        progress.LevelScores.Should().HaveCount(40);
    }

    [Fact]
    public void TryPurchase_TowerUnlock_DeductsCreditsAndUnlocksSlot()
    {
        var progress = MilitaryPlayerProgress.Load(new MilitaryLegacySaveData(
            true,
            10000,
            500,
            new int[MilitaryPlayerProgress.TowerSlotCount],
            new int[MilitaryPlayerProgress.LevelSlotCount]));
        var item = MilitaryWarMartCatalog.All.Single(value => value.Id == "missile-launcher");

        var purchased = progress.TryPurchase(item);

        purchased.Should().BeTrue();
        progress.Credits.Should().Be(2000);
        progress.IsTowerUnlocked(1).Should().BeTrue();
    }

    [Fact]
    public void TryPurchase_StartingFundsBonus_AddsFundsAndDeductsCredits()
    {
        var progress = MilitaryPlayerProgress.CreateNew();
        var item = MilitaryWarMartCatalog.All.Single(value => value.Id == "starting-funds");

        var purchased = progress.TryPurchase(item);

        purchased.Should().BeTrue();
        progress.Credits.Should().Be(0);
        progress.StartingFunds.Should().Be(700);
    }

    [Fact]
    public void TryPurchase_StartingFundsBonus_CanBePurchasedRepeatedly()
    {
        var progress = MilitaryPlayerProgress.Load(new MilitaryLegacySaveData(
            true,
            2000,
            500,
            new int[MilitaryPlayerProgress.TowerSlotCount],
            new int[MilitaryPlayerProgress.LevelSlotCount]));
        var item = MilitaryWarMartCatalog.All.Single(value => value.Id == "starting-funds");

        var firstPurchase = progress.TryPurchase(item);
        var secondPurchase = progress.TryPurchase(item);

        firstPurchase.Should().BeTrue();
        secondPurchase.Should().BeTrue();
        progress.Credits.Should().Be(0);
        progress.StartingFunds.Should().Be(900);
    }

    [Fact]
    public void SaveLevelScore_OnlyReplacesBestScore()
    {
        var progress = MilitaryPlayerProgress.CreateNew();

        progress.SaveLevelScore(1, 250).Should().BeTrue();
        progress.SaveLevelScore(1, 200).Should().BeFalse();
        progress.LevelScores[1].Should().Be(250);
        progress.IsLevelUnlocked(1).Should().BeTrue();
    }

    [Fact]
    public void TryPurchase_BonusMissionUnlock_UsesPreviousProgressSlot()
    {
        var progress = MilitaryPlayerProgress.Load(new MilitaryLegacySaveData(
            true,
            10000,
            500,
            new int[MilitaryPlayerProgress.TowerSlotCount],
            new int[MilitaryPlayerProgress.LevelSlotCount]));
        var item = MilitaryWarMartCatalog.All.Single(value => value.Id == "sniper-mission-1");

        var purchased = progress.TryPurchase(item);

        purchased.Should().BeTrue();
        progress.IsLevelUnlocked(15).Should().BeTrue();
        progress.IsLevelUnlocked(16).Should().BeFalse();
    }

    [Fact]
    public void ToLegacySaveData_AndLoad_PreserveProgression()
    {
        var original = MilitaryPlayerProgress.Load(new MilitaryLegacySaveData(
            true,
            10000,
            500,
            new int[MilitaryPlayerProgress.TowerSlotCount],
            new int[MilitaryPlayerProgress.LevelSlotCount]));
        original.TryPurchase(MilitaryWarMartCatalog.All.Single(item => item.Id == "missile-launcher")).Should().BeTrue();
        original.SaveLevelScore(1, 350);

        var restored = MilitaryPlayerProgress.Load(original.ToLegacySaveData());

        restored.Credits.Should().Be(original.Credits);
        restored.StartingFunds.Should().Be(original.StartingFunds);
        restored.IsTowerUnlocked(1).Should().BeTrue();
        restored.LevelScores[1].Should().Be(350);
    }
}