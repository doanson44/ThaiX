using ThaiX.Client.Services.Games.MilitaryTowerDefense;

namespace ThaiX.Client.UnitTests.Services.Games.MilitaryTowerDefense;

public sealed class MilitaryTowerCatalogTests
{
    [Fact]
    public void ActorArtCatalog_CoversEveryTowerAndEnemy()
    {
        foreach (var tower in MilitaryTowerCatalog.All)
            MilitaryActorArtCatalog.ForTower(tower.Id).Path
                .Should().StartWith("/images/games/tower-defense/");

        foreach (var enemy in MilitaryEnemyCatalog.Verified)
            MilitaryActorArtCatalog.ForEnemy(enemy.Id).Path
                .Should().StartWith("/images/games/tower-defense/");
    }

    [Fact]
    public void All_ContainsElevenStandardAndThreeSupportTypes()
    {
        MilitaryTowerCatalog.All.Should().HaveCount(14);
        MilitaryTowerCatalog.Standard.Should().HaveCount(11);
        MilitaryTowerCatalog.Support.Should().HaveCount(3);
    }

    [Fact]
    public void Find_MissileLauncher_ReturnsVerifiedStatsAndUnlockCost()
    {
        var tower = MilitaryTowerCatalog.Find("tower1");

        tower.Should().NotBeNull();
        tower!.BuildCost.Should().Be(800);
        tower.Damage.Should().Be(80);
        tower.RateOfFire.Should().Be(1);
        tower.Range.Should().Be(150);
        tower.TargetMode.Should().Be(MilitaryTargetMode.Heat);
        tower.WarMartUnlockCost.Should().Be(8000);
    }

    [Fact]
    public void Find_DefaultUnlockedTower_HasNoWarMartUnlockCost()
    {
        var tower = MilitaryTowerCatalog.Find("tower4");

        tower.Should().NotBeNull();
        tower!.UnlockIndex.Should().Be(4);
        tower.WarMartUnlockCost.Should().BeNull();
    }

    [Fact]
    public void Find_NapalmSupportStrike_UsesSupportShotLimit()
    {
        var tower = MilitaryTowerCatalog.Find("suptower1");

        tower.Should().NotBeNull();
        tower!.IsSupport.Should().BeTrue();
        tower.ShotLimit.Should().Be(6);
        tower.WarMartUnlockCost.Should().Be(6000);
    }
}