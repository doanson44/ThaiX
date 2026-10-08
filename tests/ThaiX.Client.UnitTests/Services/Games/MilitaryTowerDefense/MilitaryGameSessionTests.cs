using ThaiX.Client.Services.Games.MilitaryTowerDefense;

namespace ThaiX.Client.UnitTests.Services.Games.MilitaryTowerDefense;

public sealed class MilitaryGameSessionTests
{
    private static MilitaryGameSession CreateSession(MilitaryPlayerProgress? progress = null) =>
        new(
            MilitaryLevelMapCatalog.Find("level-01")!,
            MilitaryWaveCatalog.Find("level-01")!,
            progress ?? MilitaryPlayerProgress.CreateNew(),
            new Random(42));

    [Fact]
    public void Constructor_WithMatchingLevelData_StartsPlayingWithLegacyFunds()
    {
        var session = CreateSession();

        session.State.Should().Be(MilitaryGameSessionState.Playing);
        session.Simulation.Funds.Should().Be(500);
        session.Simulation.LevelHealth.Should().Be(1000);
        session.TotalWaves.Should().Be(24);
        session.CurrentWave.Should().Be(0);
    }

    [Fact]
    public void TryStartNextWave_WhenManualCooldownIsReady_StartsFirstWave()
    {
        var session = CreateSession();

        session.CanStartNextWave.Should().BeTrue();
        session.TryStartNextWave().Should().BeTrue();
        session.CurrentWave.Should().Be(1);
        session.CanStartNextWave.Should().BeFalse();
    }

    [Fact]
    public void TryStartNextWave_DoesNotAdvanceSimulationOrSpawnEnemy()
    {
        var session = CreateSession();

        session.TryStartNextWave().Should().BeTrue();

        session.CurrentWave.Should().Be(1);
        session.Simulation.Enemies.Should().BeEmpty();
        session.Simulation.Tick.Should().Be(0);
    }

    [Fact]
    public void Advance_WithZeroElapsedTime_StillProcessesLegacyFrame()
    {
        var session = CreateSession();

        session.Advance(0);

        session.Simulation.Tick.Should().Be(1);
        session.CurrentWave.Should().Be(0);
    }

    [Fact]
    public void Advance_WithZeroElapsedTime_StillAppliesStatusDamage()
    {
        var session = CreateSession();
        session.Simulation.SpawnEnemy(new MilitaryEnemyDefinition("grunt", 100, 1, 10));
        var enemy = session.Simulation.Enemies.Single();
        session.Simulation.ApplyDamage(enemy.Id, new MilitaryDamageProfile(Burn: 200));

        session.Advance(0);

        enemy.Health.Should().BeApproximately(99.5, 0.001);
        enemy.BurnDuration.Should().Be(234);
        enemy.Distance.Should().Be(0);
    }

    [Fact]
    public void Pause_StopsMovementButKeepsSimulationTicking()
    {
        var session = CreateSession();
        session.Simulation.SpawnEnemy(new MilitaryEnemyDefinition("grunt", 100, 1, 10));
        var enemy = session.Simulation.Enemies.Single();
        session.Pause();

        session.Advance(41.6667);

        session.State.Should().Be(MilitaryGameSessionState.Paused);
        session.Simulation.Tick.Should().Be(1);
        enemy.Distance.Should().Be(0);
    }

    [Fact]
    public void TryStartNextWave_WhenPaused_DoesNotStartNextGroup()
    {
        var session = CreateSession();
        session.Pause();

        session.CanStartNextWave.Should().BeFalse();
        session.TryStartNextWave().Should().BeFalse();
        session.CurrentWave.Should().Be(0);
    }

    [Fact]
    public void TryStartNextWave_AfterResumingFromPause_StartsNextGroup()
    {
        var session = CreateSession();
        session.Pause();
        session.TryStartNextWave().Should().BeFalse();

        session.Resume();

        session.CanStartNextWave.Should().BeTrue();
        session.TryStartNextWave().Should().BeTrue();
        session.CurrentWave.Should().Be(1);
    }

    [Fact]
    public void Advance_WhenPausedAndTowerIsLoaded_StillFiresLikeLegacyRuntime()
    {
        var level = new MilitaryLevelMapDefinition(
            "pause-test",
            1,
            false,
            10,
            [new MilitaryGridPoint(1, -1)],
            [new MilitaryGridPoint(1, 0)],
            [new MilitaryGridPoint(1, 0)],
            []);
        var waveSet = new MilitaryWaveSet("pause-test", 1, false, 10, []);
        var session = new MilitaryGameSession(
            level,
            waveSet,
            MilitaryPlayerProgress.CreateNew(),
            new Random(42));
        var tower = new MilitaryTowerDefinition("pause-test", 0, 1000, 10, 100);
        session.Simulation.TryBuildTower(tower, new MilitaryPoint(80, 80)).Should().BeTrue();
        var path = new MilitaryPath(
        [
            new MilitaryPoint(100, 80),
            new MilitaryPoint(300, 80)
        ]);
        session.Simulation.SpawnEnemy(new MilitaryEnemyDefinition("grunt", 100, 0.0001, 10), path);
        var enemy = session.Simulation.Enemies.Single();

        session.Advance(500);
        session.Pause();
        session.Advance(41.6667);

        enemy.Health.Should().Be(90);
    }

    [Fact]
    public void Advance_UsesLegacyElapsedTimeScaleAndEightUnitCap()
    {
        var session = CreateSession();
        session.SetSpeedMultiplier(2);
        session.Simulation.SpawnEnemy(new MilitaryEnemyDefinition("grunt", 100, 1, 10));
        var enemy = session.Simulation.Enemies.Single();

        session.Advance(1000);

        enemy.Distance.Should().Be(8);
    }

    [Fact]
    public void SetSpeedMultiplier_OutsideSupportedRange_IsRejected()
    {
        var session = CreateSession();

        session.SetSpeedMultiplier(9).Should().BeFalse();
        session.SetSpeedMultiplier(4).Should().BeFalse();
        session.SetSpeedMultiplier(0).Should().BeFalse();
        session.SetSpeedMultiplier(2).Should().BeTrue();
        session.SpeedMultiplier.Should().Be(2);
    }

    [Fact]
    public void FireAtEnemy_WhenInfantryIsHit_SpendsOneFundAndAppliesSniperDamage()
    {
        var level = MilitaryLevelMapCatalog.Find("bonus-01")!;
        var progress = MilitaryPlayerProgress.CreateNew();
        progress.UnlockLevel(level.UnlockIndex);
        var session = new MilitarySniperMissionSession(
            level,
            MilitaryWaveCatalog.Find(level.Id)!,
            progress,
            new Random(42));
        session.Simulation.SpawnEnemy(new MilitaryEnemyDefinition("infantry", 500, 0.1, 10));
        var enemy = session.Simulation.Enemies.Single();
        session.Advance(500);
        session.Advance(500);

        var fired = session.FireAtEnemy(enemy.Id);

        fired.Should().BeTrue();
        session.ShotsFired.Should().Be(1);
        session.Hits.Should().Be(1);
        session.Simulation.Funds.Should().Be(499);
        enemy.Health.Should().Be(200);
        enemy.CoreTemperature.Should().Be(37);
        session.CanFire.Should().BeFalse();

        session.Advance(500);

        session.CanFire.Should().BeFalse();

        session.Advance(500);

        session.CanFire.Should().BeTrue();
    }

    [Fact]
    public void FireAtEnemy_WhenMetalTargetIsHit_AppliesReducedSniperDamage()
    {
        var level = MilitaryLevelMapCatalog.Find("bonus-01")!;
        var progress = MilitaryPlayerProgress.CreateNew();
        progress.UnlockLevel(level.UnlockIndex);
        var session = new MilitarySniperMissionSession(
            level,
            MilitaryWaveCatalog.Find(level.Id)!,
            progress,
            new Random(42));
        session.Simulation.SpawnEnemy(
            new MilitaryEnemyDefinition("vehicle", 500, 0.1, 20, IsMetal: true));
        var enemy = session.Simulation.Enemies.Single();
        session.Advance(500);
        session.Advance(500);

        session.FireAtEnemy(enemy.Id);

        enemy.Health.Should().Be(350);
        enemy.CoreTemperature.Should().Be(205);
    }

    [Fact]
    public void FireAt_WhenNoEnemyIsAtAimPoint_SpendsOneFundAndRecordsMiss()
    {
        var level = MilitaryLevelMapCatalog.Find("bonus-01")!;
        var progress = MilitaryPlayerProgress.CreateNew();
        progress.UnlockLevel(level.UnlockIndex);
        var session = new MilitarySniperMissionSession(
            level,
            MilitaryWaveCatalog.Find(level.Id)!,
            progress,
            new Random(42));
        session.Advance(500);
        session.Advance(500);

        var fired = session.FireAt(new MilitaryPoint(500, 400));

        fired.Should().BeTrue();
        session.ShotsFired.Should().Be(1);
        session.Hits.Should().Be(0);
        session.Simulation.Funds.Should().Be(499);
        session.Simulation.CombatTraces.Should().ContainSingle()
            .Which.Kind.Should().Be(MilitaryCombatTraceKind.Sniper);
        session.Simulation.CombatTraces.Single().End.Should().Be(new MilitaryPoint(500, 400));
    }

    [Fact]
    public void FireAt_WhenEnemyIsWithinSourceAimSamplingWindow_HitsEnemy()
    {
        var level = MilitaryLevelMapCatalog.Find("bonus-01")!;
        var progress = MilitaryPlayerProgress.CreateNew();
        progress.UnlockLevel(level.UnlockIndex);
        var session = new MilitarySniperMissionSession(
            level,
            MilitaryWaveCatalog.Find(level.Id)!,
            progress,
            new Random(42));
        var path = new MilitaryPath(
        [
            new MilitaryPoint(521, 240),
            new MilitaryPoint(721, 240)
        ]);
        session.Simulation.SpawnEnemy(
            new MilitaryEnemyDefinition("infantry", 500, 0.1, 10),
            path);
        var enemy = session.Simulation.Enemies.Single();
        session.Advance(500);
        session.Advance(500);

        var fired = session.FireAt(new MilitaryPoint(510, 240));

        fired.Should().BeTrue();
        session.Hits.Should().Be(1);
        enemy.Health.Should().Be(200);
    }

    [Fact]
    public void GetShooterPosition_BonusMissionThree_ReturnsAuthoredManualTowerPosition()
    {
        var level = MilitaryLevelMapCatalog.Find("bonus-03")!;

        MilitarySniperMissionSession.GetShooterPosition(level)
            .Should().Be(new MilitaryPoint(302, 102));
    }

    [Fact]
    public void FireAt_WhenFundsReachZero_AllowsOneFinalShot()
    {
        var level = MilitaryLevelMapCatalog.Find("bonus-01")!;
        var progress = MilitaryPlayerProgress.Load(
            MilitaryPlayerProgress.CreateNew().ToLegacySaveData() with { StartingFunds = 0 });
        progress.UnlockLevel(level.UnlockIndex);
        var session = new MilitarySniperMissionSession(
            level,
            MilitaryWaveCatalog.Find(level.Id)!,
            progress,
            new Random(42));
        session.Advance(500);
        session.Advance(500);

        var fired = session.FireAt(new MilitaryPoint(100, 100));

        fired.Should().BeTrue();
        session.ShotsFired.Should().Be(1);
        session.Simulation.Funds.Should().Be(-1);

        session.Advance(500);
        session.CanFire.Should().BeFalse();
        session.FireAt(new MilitaryPoint(100, 100)).Should().BeFalse();
        session.ShotsFired.Should().Be(1);
    }

    [Fact]
    public void Advance_WhenAllWavesAreCleared_AwardsLegacyMissionScoreAndCredits()
    {
        var level = MilitaryLevelMapCatalog.Find("level-01")!;
        var waveSet = new MilitaryWaveSet(
            level.Id,
            level.LevelNumber,
            level.IsBonus,
            level.GameFrame,
            [new MilitaryWaveGroup("enemy1", 1, 1, 0)]);
        var progress = MilitaryPlayerProgress.CreateNew();
        var session = new MilitaryGameSession(level, waveSet, progress, new Random(42));

        session.TryStartNextWave().Should().BeTrue();
        session.Advance(100);
        var enemy = session.Simulation.Enemies.Single();
        session.Simulation.ApplyDamage(enemy.Id, new MilitaryDamageProfile(DirectDamage: enemy.Health))
            .Should().BeTrue();

        session.Advance(100);

        session.State.Should().Be(MilitaryGameSessionState.Victory);
        session.TotalScore.Should().Be(7570);
        session.CreditsEarned.Should().Be(1892);
        progress.Credits.Should().Be(2892);
        progress.LevelScores[level.ProgressIndex].Should().Be(7570);
    }

    [Fact]
    public void Forfeit_ZeroesLevelHealthAndEndsTheMissionAsDefeat()
    {
        var session = CreateSession();
        session.Pause();

        session.Simulation.Forfeit();

        session.Simulation.LevelHealth.Should().Be(0);
        session.Simulation.Status.Should().Be(MilitaryGameStatus.Defeat);

        session.Advance(0);

        session.State.Should().Be(MilitaryGameSessionState.Defeat);
    }

    [Fact]
    public void Constructor_WhenCampaignLevelIsLocked_Throws()
    {
        var level = MilitaryLevelMapCatalog.Find("level-02")!;
        var waveSet = MilitaryWaveCatalog.Find("level-02")!;

        var act = () => new MilitaryGameSession(
            level,
            waveSet,
            MilitaryPlayerProgress.CreateNew(),
            new Random(42));

        act.Should().Throw<MilitaryLevelLockedException>();
    }

    [Fact]
    public void Constructor_WhenMapAndWaveSetDoNotMatch_Throws()
    {
        var level = MilitaryLevelMapCatalog.Find("level-01")!;
        var waveSet = MilitaryWaveCatalog.Find("level-02")!;

        var act = () => new MilitaryGameSession(
            level,
            waveSet,
            MilitaryPlayerProgress.CreateNew(),
            new Random(42));

        act.Should().Throw<ArgumentException>();
    }
}