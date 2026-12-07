using ThaiX.Client.Services.Games.MilitaryTowerDefense;

namespace ThaiX.Client.UnitTests.Services.Games.MilitaryTowerDefense;

public sealed class MilitarySoundCueTests
{
    private static readonly MilitaryPath Path = new(
    [
        new MilitaryPoint(80, 48),
        new MilitaryPoint(300, 48)
    ]);

    [Fact]
    public void Advance_WhenRifleTowerFires_QueuesRifleCue()
    {
        var simulation = new MilitaryGameSimulation(Path, 50);
        var rifle = MilitaryTowerCatalog.Find("tower2")!;
        simulation.TryBuildTower(
            rifle.CreateDefinition() with { RateOfFire = 100 },
            new MilitaryPoint(50, 50)).Should().BeTrue();
        simulation.SpawnEnemy(new MilitaryEnemyDefinition("infantry", 100, 0.0001, 10));

        simulation.Advance(1);
        simulation.Advance(0);

        simulation.Sounds.Should().ContainSingle().Which.Should().Be(MilitarySound.Rifle);
    }

    [Fact]
    public void Advance_WhenFlameThrowerFires_QueuesFlameCue()
    {
        var simulation = new MilitaryGameSimulation(Path, 250, random: new Random(1));
        var flame = MilitaryTowerCatalog.Find("tower9")!;
        simulation.TryBuildTower(
            flame.CreateDefinition() with { RateOfFire = 100 },
            new MilitaryPoint(50, 50)).Should().BeTrue();
        simulation.SpawnEnemy(new MilitaryEnemyDefinition("infantry", 100, 0.0001, 10));

        simulation.Advance(1);
        simulation.Advance(8);

        simulation.Sounds.Should().Contain(MilitarySound.Flame);
    }

    [Fact]
    public void ApplyDamage_WhenInfantryDies_QueuesSplatCue()
    {
        var simulation = new MilitaryGameSimulation(Path, 0);
        simulation.SpawnEnemy(new MilitaryEnemyDefinition("enemy1", 50, 0.0001, 10));
        var enemy = simulation.Enemies.Single();

        simulation.ApplyDamage(enemy.Id, new MilitaryDamageProfile(DirectDamage: 100)).Should().BeTrue();

        simulation.Sounds.Should().ContainSingle().Which.Should().Be(MilitarySound.Splat);
    }

    [Fact]
    public void ApplyDamage_WhenVehicleDies_QueuesExplodeCue()
    {
        var simulation = new MilitaryGameSimulation(Path, 0);
        simulation.SpawnEnemy(new MilitaryEnemyDefinition("Tank1", 500, 0.0001, 20, IsMetal: true));
        var enemy = simulation.Enemies.Single();

        simulation.ApplyDamage(enemy.Id, new MilitaryDamageProfile(DirectDamage: 1000)).Should().BeTrue();

        simulation.Sounds.Should().ContainSingle().Which.Should().Be(MilitarySound.Explode);
    }

    [Fact]
    public void DrainSounds_ReturnsQueuedCuesAndClearsTheQueue()
    {
        var simulation = new MilitaryGameSimulation(Path, 0);
        simulation.SpawnEnemy(new MilitaryEnemyDefinition("enemy1", 50, 0.0001, 10));
        var enemy = simulation.Enemies.Single();
        simulation.ApplyDamage(enemy.Id, new MilitaryDamageProfile(DirectDamage: 100)).Should().BeTrue();

        var drained = simulation.DrainSounds();

        drained.Should().ContainSingle();
        simulation.DrainSounds().Should().BeEmpty();
    }
}