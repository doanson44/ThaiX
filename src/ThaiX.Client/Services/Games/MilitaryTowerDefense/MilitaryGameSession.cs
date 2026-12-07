namespace ThaiX.Client.Services.Games.MilitaryTowerDefense;

public sealed class MilitaryLevelLockedException(string levelId)
    : InvalidOperationException($"Level '{levelId}' is locked.");

public sealed class MilitaryRouteUnavailableException(string levelId)
    : InvalidOperationException($"No valid route is available for level '{levelId}'.");

public enum MilitaryGameSessionState
{
    Playing,
    Paused,
    Victory,
    Defeat,
    RouteUnavailable
}

public sealed class MilitaryGameSession
{
    private readonly MilitaryLevelRouteFactory _routeFactory;
    private readonly Random _random;
    private readonly MilitaryWaveScheduler _waveScheduler;
    private readonly MilitaryPlayerProgress _progress;

    public MilitaryGameSession(
        MilitaryLevelMapDefinition level,
        MilitaryWaveSet waveSet,
        MilitaryPlayerProgress progress,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(waveSet);
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentNullException.ThrowIfNull(random);

        if (!string.Equals(level.Id, waveSet.Id, StringComparison.Ordinal))
            throw new ArgumentException("The map and wave schedule must describe the same level.");

        if (!progress.IsLevelUnlocked(level.UnlockIndex))
            throw new MilitaryLevelLockedException(level.Id);

        Level = level;
        WaveSet = waveSet;
        _progress = progress;
        _random = random;
        _routeFactory = new MilitaryLevelRouteFactory(new MilitaryGridPathfinder());

        Simulation = new MilitaryGameSimulation(
            _routeFactory.CreateDefaultPath(level),
            progress.StartingFunds,
            levelMap: level,
            random: random);
        _waveScheduler = new MilitaryWaveScheduler(waveSet.ToSchedule());
        State = MilitaryGameSessionState.Playing;
    }

    public MilitaryLevelMapDefinition Level { get; }
    public MilitaryWaveSet WaveSet { get; }
    public MilitaryGameSimulation Simulation { get; }
    public MilitaryPlayerProgress Progress => _progress;
    public bool CanStartNextWave =>
        State == MilitaryGameSessionState.Playing
        && _waveScheduler.CanManuallyStart;
    public MilitaryGameSessionState State { get; private set; }
    public double SpeedMultiplier { get; private set; } = 1;
    public int CurrentWave => _waveScheduler.CurrentGroup;
    public int TotalWaves => _waveScheduler.TotalGroups;

    /// <summary>Remaining units before the next authored wave spawns (legacy <c>nextSpawn</c>).</summary>
    public double NextWaveCountdown => _waveScheduler.NextGroupCountdownUnits;
    public bool AllWavesDispatched => _waveScheduler.AllGroupsDispatched;
    public int TotalScore { get; private set; }
    public int CreditsEarned { get; private set; }

    public void Pause()
    {
        if (State == MilitaryGameSessionState.Playing)
            State = MilitaryGameSessionState.Paused;
    }

    public void Resume()
    {
        if (State == MilitaryGameSessionState.Paused)
            State = MilitaryGameSessionState.Playing;
    }

    public bool TryStartNextWave()
    {
        return State == MilitaryGameSessionState.Playing
            && _waveScheduler.TryStartNextGroup();
    }

    public bool SetSpeedMultiplier(double multiplier)
    {
        if (multiplier is not 1 and not 2)
            return false;

        SpeedMultiplier = multiplier;
        return true;
    }

    public void Advance(double elapsedMilliseconds)
    {
        if (State is MilitaryGameSessionState.Victory
            or MilitaryGameSessionState.Defeat
            or MilitaryGameSessionState.RouteUnavailable)
            return;

        if (!double.IsFinite(elapsedMilliseconds) || elapsedMilliseconds < 0)
            throw new ArgumentOutOfRangeException(nameof(elapsedMilliseconds));

        var elapsedUnits = State == MilitaryGameSessionState.Paused
            ? 0
            : Math.Min(elapsedMilliseconds * 0.08 * SpeedMultiplier, 8);
        Simulation.AdvanceBeforeWaveScheduler(elapsedUnits);
        var spawnRequests = _waveScheduler.Advance(
            elapsedUnits,
            Simulation.Enemies.Count > 0,
            elapsedMilliseconds);
        foreach (var request in spawnRequests)
        {
            var archetype = MilitaryEnemyCatalog.Find(request.EnemyType)
                ?? throw new InvalidOperationException($"Unknown Military enemy type '{request.EnemyType}'.");

            if (!_routeFactory.TryCreateRandomRoute(Level, _random, out var route)
                || route is null)
            {
                State = MilitaryGameSessionState.RouteUnavailable;
                return;
            }

            Simulation.SpawnEnemy(archetype.CreateDefinition(request.WaveNumber), route.Path);
        }

        Simulation.AdvanceAfterWaveScheduler(elapsedUnits);

        if (Simulation.Status == MilitaryGameStatus.Defeat)
        {
            State = MilitaryGameSessionState.Defeat;
            return;
        }

        if (_waveScheduler.IsComplete && Simulation.Enemies.Count == 0)
        {
            var calculatedScore = Math.Floor(
                Simulation.Score
                + Math.Floor(Simulation.LevelHealth * 5d)
                + Math.Floor(Simulation.Funds * 5d));
            TotalScore = (int)Math.Clamp(calculatedScore, 0, int.MaxValue);
            CreditsEarned = (int)Math.Floor(TotalScore * 0.25);
            _progress.SaveLevelScore(Level.ProgressIndex, TotalScore);
            _progress.AwardCredits(CreditsEarned);
            State = MilitaryGameSessionState.Victory;
        }
    }
}