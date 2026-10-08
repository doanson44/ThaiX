using ThaiX.Client.Services.Games.MilitaryTowerDefense;

namespace ThaiX.Client.UnitTests.Services.Games.MilitaryTowerDefense;

public sealed class MilitaryEffectsTests
{
    private static readonly MilitaryPath Path = new(
    [
        new MilitaryPoint(80, 48),
        new MilitaryPoint(300, 48)
    ]);

    [Fact]
    public void Advance_WhenEnemyBurns_EmitsFlameParticleEveryFifthTick()
    {
        var simulation = new MilitaryGameSimulation(Path, 0);
        simulation.SpawnEnemy(new MilitaryEnemyDefinition("infantry", 500, 0.0001, 10));
        var enemy = simulation.Enemies.Single();
        simulation.ApplyDamage(enemy.Id, new MilitaryDamageProfile(Burn: 300)).Should().BeTrue();

        for (var tick = 0; tick < 4; tick++)
            simulation.Advance();

        simulation.Particles.Should().NotContain(particle => particle.Strip == MilitarySpriteStrip.Flame);

        simulation.Advance();

        simulation.Particles.Should().ContainSingle(particle =>
            particle.Strip == MilitarySpriteStrip.Flame && particle.Glow);
    }

    [Fact]
    public void ApplyDamage_WhenInfantryDies_EmitsFourBloodParticlesAndBloodDecal()
    {
        var simulation = new MilitaryGameSimulation(Path, 0);
        simulation.SpawnEnemy(new MilitaryEnemyDefinition("enemy1", 50, 0.0001, 10));
        var enemy = simulation.Enemies.Single();

        simulation.ApplyDamage(enemy.Id, new MilitaryDamageProfile(DirectDamage: 100)).Should().BeTrue();

        simulation.Particles.Should().HaveCount(4);
        simulation.Particles.Should().OnlyContain(particle =>
            particle.Strip == MilitarySpriteStrip.Blood);
        simulation.Decals.Should().ContainSingle()
            .Which.Strip.Should().Be(MilitarySpriteStrip.BloodDecal);
    }

    [Fact]
    public void ApplyDamage_WhenVehicleDies_EmitsFlameSmokeParticlesAndCrater()
    {
        var simulation = new MilitaryGameSimulation(Path, 0);
        simulation.SpawnEnemy(new MilitaryEnemyDefinition("Jeep1", 150, 0.0001, 20, IsMetal: true));
        var enemy = simulation.Enemies.Single();

        simulation.ApplyDamage(enemy.Id, new MilitaryDamageProfile(DirectDamage: 500)).Should().BeTrue();

        simulation.Particles.Should().HaveCount(5);
        simulation.Particles.Count(particle => particle.Strip == MilitarySpriteStrip.FlameShot)
            .Should().Be(2);
        simulation.Particles.Count(particle => particle.Strip == MilitarySpriteStrip.Smoke)
            .Should().Be(3);
        simulation.Decals.Should().ContainSingle()
            .Which.Strip.Should().Be(MilitarySpriteStrip.Crater);
    }

    [Fact]
    public void Advance_WhenRifleTowerFires_EmitsMuzzleFlashWeightedTracerAndBloodSplat()
    {
        var simulation = new MilitaryGameSimulation(Path, 50);
        var rifle = MilitaryTowerCatalog.Find("tower2")!;
        simulation.TryBuildTower(
            rifle.CreateDefinition() with { RateOfFire = 100 },
            new MilitaryPoint(50, 50)).Should().BeTrue();
        simulation.SpawnEnemy(new MilitaryEnemyDefinition("infantry", 100, 0.0001, 10));

        simulation.Advance(1);
        simulation.Advance(0);

        simulation.Particles.Should().ContainSingle(particle =>
            particle.Strip == MilitarySpriteStrip.MuzzleFlash && particle.Glow);
        simulation.Particles.Should().ContainSingle(particle =>
            particle.Strip == MilitarySpriteStrip.Blood);
        simulation.CombatTraces.Should().ContainSingle().Which.Weight.Should().Be(2);
        simulation.Sparks.Should().BeEmpty();
    }

    [Fact]
    public void Advance_WhenRifleTowerHitsMetalTarget_EmitsSparkInsteadOfBlood()
    {
        var simulation = new MilitaryGameSimulation(Path, 50);
        var rifle = MilitaryTowerCatalog.Find("tower2")!;
        simulation.TryBuildTower(
            rifle.CreateDefinition() with { RateOfFire = 100 },
            new MilitaryPoint(50, 50)).Should().BeTrue();
        simulation.SpawnEnemy(
            new MilitaryEnemyDefinition("vehicle", 500, 0.0001, 20, IsMetal: true));

        simulation.Advance(1);
        simulation.Advance(0);

        simulation.Sparks.Should().ContainSingle().Which.Life.Should().BeInRange(19, 20);
        simulation.Particles.Should().NotContain(particle =>
            particle.Strip == MilitarySpriteStrip.Blood);
    }

    [Fact]
    public void Advance_WhenShotgunTowerFires_EmitsThreeWeightedPellets()
    {
        var simulation = new MilitaryGameSimulation(Path, 150);
        var shotgun = MilitaryTowerCatalog.Find("tower5")!;
        simulation.TryBuildTower(
            shotgun.CreateDefinition() with { RateOfFire = 100 },
            new MilitaryPoint(50, 50)).Should().BeTrue();
        simulation.SpawnEnemy(new MilitaryEnemyDefinition("infantry", 500, 0.0001, 10));

        simulation.Advance(1);
        simulation.Advance(0);

        simulation.CombatTraces.Should().HaveCount(3);
        simulation.CombatTraces.Should().OnlyContain(trace =>
            trace.Kind == MilitaryCombatTraceKind.Shotgun && trace.Weight == 3);
    }

    [Fact]
    public void Advance_WhenMissileExplodes_EmitsFireExplosionSmokeAndCrater()
    {
        var simulation = new MilitaryGameSimulation(Path, 800);
        var missile = MilitaryTowerCatalog.Find("tower1")!;
        simulation.TryBuildTower(
            missile.CreateDefinition() with { RateOfFire = 100 },
            new MilitaryPoint(50, 50)).Should().BeTrue();
        simulation.SpawnEnemy(new MilitaryEnemyDefinition("infantry", 500, 0.0001, 10));
        var enemy = simulation.Enemies.Single();

        simulation.Advance(1);
        simulation.ApplyDamage(enemy.Id, new MilitaryDamageProfile(Burn: 50)).Should().BeTrue();
        simulation.Advance(1);
        simulation.Projectiles.Should().ContainSingle();

        for (var tick = 0; tick < 60 && simulation.Projectiles.Count > 0; tick++)
            simulation.Advance();

        simulation.Projectiles.Should().BeEmpty();
        simulation.Particles.Should().Contain(particle =>
            particle.Strip == MilitarySpriteStrip.FireExplosion);
        simulation.Particles.Should().Contain(particle =>
            particle.Strip == MilitarySpriteStrip.Explosion);
        simulation.Particles.Should().Contain(particle =>
            particle.Strip == MilitarySpriteStrip.Smoke);
        simulation.Decals.Should().Contain(decal =>
            decal.Strip == MilitarySpriteStrip.Crater);
    }

    [Fact]
    public void Advance_WhenSupportStrikeLands_EmitsExplosionAndFireCloudParticles()
    {
        var simulation = new MilitaryGameSimulation(Path, 0);
        var support = MilitaryTowerCatalog.Find("suptower1")!;
        simulation.TryBuildTower(
            support.CreateDefinition() with { RateOfFire = 100, ShotLimit = 1 },
            new MilitaryPoint(50, 50)).Should().BeTrue();

        simulation.Advance(1);
        simulation.SupportProjectiles.Should().ContainSingle();

        for (var tick = 0; tick < 200 && simulation.SupportProjectiles.Count > 0; tick++)
            simulation.Advance();

        simulation.SupportProjectiles.Should().BeEmpty();
        simulation.Particles.Should().Contain(particle =>
            particle.Strip == MilitarySpriteStrip.Explosion);
        simulation.Decals.Should().Contain(decal =>
            decal.Strip == MilitarySpriteStrip.Crater);
        simulation.AreaEffects.Should().ContainSingle();
    }

    [Fact]
    public void Advance_WhenEffectParticlesExpire_RemovesThemFromTheRenderList()
    {
        var simulation = new MilitaryGameSimulation(Path, 0);
        simulation.SpawnEnemy(new MilitaryEnemyDefinition("enemy1", 50, 0.0001, 10));
        var enemy = simulation.Enemies.Single();
        simulation.ApplyDamage(enemy.Id, new MilitaryDamageProfile(DirectDamage: 100)).Should().BeTrue();
        simulation.Particles.Should().NotBeEmpty();

        for (var tick = 0; tick < 25; tick++)
            simulation.Advance();

        simulation.Particles.Should().BeEmpty();
        simulation.Decals.Should().NotBeEmpty();
    }
}