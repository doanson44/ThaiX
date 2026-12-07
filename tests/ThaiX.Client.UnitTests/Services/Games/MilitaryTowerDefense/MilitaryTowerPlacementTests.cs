using ThaiX.Client.Services.Games.MilitaryTowerDefense;

namespace ThaiX.Client.UnitTests.Services.Games.MilitaryTowerDefense;

public sealed class MilitaryTowerPlacementTests
{
    private static readonly MilitaryPath Path = new(
    [
        new MilitaryPoint(48, -16),
        new MilitaryPoint(48, 16),
        new MilitaryPoint(528, 16)
    ]);

    [Fact]
    public void TryBuildTower_OnPathOrBlockedCell_IsRejected()
    {
        var level = MilitaryLevelMapCatalog.Find("level-01")!;
        var simulation = new MilitaryGameSimulation(Path, 500, levelMap: level);
        var definition = new MilitaryTowerDefinition("rifle", 50, 60, 10, 5);

        var onPath = simulation.TryBuildTower(definition, new MilitaryPoint(48, 16));
        var onBlockedCell = simulation.TryBuildTower(definition, new MilitaryPoint(16, 16));

        onPath.Should().BeFalse();
        onBlockedCell.Should().BeFalse();
        simulation.Funds.Should().Be(500);
        simulation.Towers.Should().BeEmpty();
    }

    [Fact]
    public void TryBuildTower_OnEmptyCell_SnapsToCellCenterAndDeductsBuildCost()
    {
        var level = MilitaryLevelMapCatalog.Find("level-01")!;
        var simulation = new MilitaryGameSimulation(Path, 500, levelMap: level);
        var definition = new MilitaryTowerDefinition("rifle", 50, 60, 10, 5);

        var built = simulation.TryBuildTower(definition, new MilitaryPoint(81, 82));

        built.Should().BeTrue();
        simulation.Funds.Should().Be(450);
        simulation.Towers.Single().Cell.Should().Be(new MilitaryGridPoint(2, 2));
        simulation.Towers.Single().Position.Should().Be(new MilitaryPoint(80, 80));
    }

    [Fact]
    public void TryMoveTower_ToEmptyCell_ChargesRelocationFeeAndSnapsPosition()
    {
        var level = MilitaryLevelMapCatalog.Find("level-01")!;
        var simulation = new MilitaryGameSimulation(Path, 500, levelMap: level);
        simulation.TryBuildTower(
            new MilitaryTowerDefinition("rifle", 50, 60, 10, 5),
            new MilitaryPoint(80, 80));
        var tower = simulation.Towers.Single();

        var moved = simulation.TryMoveTower(tower.Id, new MilitaryPoint(112, 112));

        moved.Should().BeTrue();
        simulation.Funds.Should().Be(440);
        tower.Cell.Should().Be(new MilitaryGridPoint(3, 3));
        tower.Position.Should().Be(new MilitaryPoint(112, 112));
    }

    [Fact]
    public void TryUpgradeTower_AfterFiveUpgrades_RejectsFurtherUpgrade()
    {
        var simulation = new MilitaryGameSimulation(Path, 500);
        simulation.TryBuildTower(
            new MilitaryTowerDefinition("rifle", 50, 60, 10, 5),
            new MilitaryPoint(80, 80));
        var tower = simulation.Towers.Single();

        for (var index = 0; index < 5; index++)
            simulation.TryUpgradeTower(tower.Id, MilitaryTowerUpgradeType.Damage).Should().BeTrue();

        simulation.TryUpgradeTower(tower.Id, MilitaryTowerUpgradeType.Damage).Should().BeFalse();
        tower.DamageUpgradeLevel.Should().Be(1);
    }

    [Fact]
    public void TrySellTower_ReturnsHalfBuildCostAndRemovesTower()
    {
        var simulation = new MilitaryGameSimulation(Path, 500);
        simulation.TryBuildTower(
            new MilitaryTowerDefinition("rifle", 50, 60, 10, 5),
            new MilitaryPoint(80, 80));
        var tower = simulation.Towers.Single();

        var sold = simulation.TrySellTower(tower.Id);

        sold.Should().BeTrue();
        simulation.Funds.Should().Be(475);
        simulation.Towers.Should().BeEmpty();
    }

    [Fact]
    public void TryUpgradeTower_DeductsQuarterBuildCostAndIncreasesDamageByTwentyPercent()
    {
        var simulation = new MilitaryGameSimulation(Path, 500);
        simulation.TryBuildTower(
            new MilitaryTowerDefinition("rifle", 50, 60, 10, 5),
            new MilitaryPoint(80, 80));
        var tower = simulation.Towers.Single();

        var upgraded = simulation.TryUpgradeTower(tower.Id, MilitaryTowerUpgradeType.Damage);

        upgraded.Should().BeTrue();
        simulation.Funds.Should().Be(438);
        tower.Damage.Should().Be(12);
    }

    [Fact]
    public void TryBuildTower_WhenSupportStrikeIsDroppedOnAPathCell_IsAllowed()
    {
        var level = MilitaryLevelMapCatalog.Find("level-01")!;
        var simulation = new MilitaryGameSimulation(Path, 0, levelMap: level);
        var support = MilitaryTowerCatalog.Find("suptower1")!.CreateDefinition();
        var pathCell = level.WalkableCells[0];
        var position = new MilitaryPoint(
            pathCell.X * MilitaryPath.DefaultGridCellSize + MilitaryPath.DefaultGridCellSize * 0.5,
            pathCell.Y * MilitaryPath.DefaultGridCellSize + MilitaryPath.DefaultGridCellSize * 0.5);

        simulation.TryBuildTower(support, position).Should().BeTrue();

        simulation.Towers.Should().ContainSingle()
            .Which.Position.Should().Be(position);
    }

    [Fact]
    public void TryBuildTower_WhenTwoSupportStrikesShareACell_BothArePlaced()
    {
        var simulation = new MilitaryGameSimulation(Path, 0);
        var support = MilitaryTowerCatalog.Find("suptower1")!.CreateDefinition();
        var position = new MilitaryPoint(80, 80);

        simulation.TryBuildTower(support, position).Should().BeTrue();
        simulation.TryBuildTower(support, position).Should().BeTrue();

        simulation.Towers.Should().HaveCount(2);
    }

    [Fact]
    public void TryBuildTower_WhenStandardTowerSharesACellWithSupportStrike_IsAllowed()
    {
        var simulation = new MilitaryGameSimulation(Path, 500);
        var support = MilitaryTowerCatalog.Find("suptower1")!.CreateDefinition();
        var position = new MilitaryPoint(80, 80);
        simulation.TryBuildTower(support, position).Should().BeTrue();

        simulation.TryBuildTower(
            new MilitaryTowerDefinition("rifle", 50, 60, 10, 5),
            position).Should().BeTrue();

        simulation.Towers.Should().HaveCount(2);
    }
}