namespace ThaiX.Client.Services.Games.MilitaryTowerDefense;

public sealed class MilitarySniperMissionSession
{
    private const double EnemyHitRadiusSquared = 8 * 8 * 2;
    private const int AimSampleCount = 10;
    private const double AimSampleSpacing = 5;
    private readonly MilitaryGameSession _gameSession;
    private double _loading;
    private bool _canFire;

    public MilitarySniperMissionSession(
        MilitaryLevelMapDefinition level,
        MilitaryWaveSet waveSet,
        MilitaryPlayerProgress progress,
        Random random)
    {
        ArgumentNullException.ThrowIfNull(level);
        if (!level.IsBonus || level.LevelNumber is < 1 or > 4)
            throw new ArgumentException("Sniper Elite requires one of the four bonus missions.", nameof(level));

        _gameSession = new MilitaryGameSession(level, waveSet, progress, random);
    }

    public MilitaryGameSession GameSession => _gameSession;

    public MilitaryLevelMapDefinition Level => _gameSession.Level;
    public MilitaryGameSimulation Simulation => _gameSession.Simulation;
    public MilitaryPlayerProgress Progress => _gameSession.Progress;
    public MilitaryGameSessionState State => _gameSession.State;
    public int CurrentWave => _gameSession.CurrentWave;
    public int TotalWaves => _gameSession.TotalWaves;
    public int TotalScore => _gameSession.TotalScore;
    public int CreditsEarned => _gameSession.CreditsEarned;
    public bool CanStartNextWave => _gameSession.CanStartNextWave;
    public int ShotsFired { get; private set; }
    public int Hits { get; private set; }
    public bool CanFire => _canFire;
    public MilitaryPoint ShooterPosition => GetShooterPosition(Level);
    public MilitaryPoint? LastAim { get; private set; }

    /// <summary>Last pointer position reported by the board, used for the turret frame.</summary>
    public MilitaryPoint? PointerAim { get; private set; }

    public void AimAt(MilitaryPoint aim)
    {
        if (double.IsFinite(aim.X) && double.IsFinite(aim.Y))
            PointerAim = aim;
    }

    public static MilitaryPoint GetShooterPosition(MilitaryLevelMapDefinition level)
    {
        ArgumentNullException.ThrowIfNull(level);
        return level.LevelNumber == 3
            ? new MilitaryPoint(302, 102)
            : new MilitaryPoint(560, 240);
    }

    public void Pause() => _gameSession.Pause();

    public void Resume() => _gameSession.Resume();

    public bool TryStartNextWave() => _gameSession.TryStartNextWave();

    public bool SetSpeedMultiplier(double multiplier) =>
        _gameSession.SetSpeedMultiplier(multiplier);

    public void Advance(double elapsedMilliseconds)
    {
        if (!double.IsFinite(elapsedMilliseconds) || elapsedMilliseconds < 0)
            throw new ArgumentOutOfRangeException(nameof(elapsedMilliseconds));

        if (State == MilitaryGameSessionState.Playing)
        {
            var elapsedUnits = Math.Min(
                elapsedMilliseconds * 0.08 * _gameSession.SpeedMultiplier,
                8);
            _loading = Math.Floor(_loading + 8 * elapsedUnits);
            if (_loading >= 100 && Simulation.Funds >= 0)
                _canFire = true;
        }

        _gameSession.Advance(elapsedMilliseconds);
    }

    public bool FireAt(MilitaryPoint aim)
    {
        if (State != MilitaryGameSessionState.Playing
            || !_canFire
            || !double.IsFinite(aim.X)
            || !double.IsFinite(aim.Y)
            || !Simulation.TrySpendSniperShot())
            return false;

        ShotsFired++;
        _canFire = false;
        _loading = 0;
        LastAim = aim;
        Simulation.AddSound(MilitarySound.Sniper);

        var deltaX = aim.X - ShooterPosition.X;
        var deltaY = aim.Y - ShooterPosition.Y;
        var distance = new MilitaryPoint(deltaX, deltaY).Length;
        MilitaryEnemy? target = null;

        if (distance > 0)
        {
            var directionX = deltaX / distance;
            var directionY = deltaY / distance;
            var stepX = directionX * AimSampleSpacing;
            var stepY = directionY * AimSampleSpacing;
            var sampleX = aim.X;
            var sampleY = aim.Y;
            var traceEnd = aim;

            for (var sample = 0; sample < AimSampleCount; sample++)
            {
                target = Simulation.Enemies.FirstOrDefault(enemy =>
                {
                    var offsetX = enemy.Position.X - sampleX;
                    var offsetY = enemy.Position.Y - sampleY;
                    return offsetX * offsetX + offsetY * offsetY <= EnemyHitRadiusSquared;
                });

                if (target is not null)
                {
                    traceEnd = new MilitaryPoint(sampleX, sampleY);
                    break;
                }

                sampleX -= stepX;
                sampleY -= stepY;
            }

            var muzzleVelocityX = directionX * 20;
            var muzzleVelocityY = directionY * 20;
            var traceStart = new MilitaryPoint(
                ShooterPosition.X + muzzleVelocityX - muzzleVelocityY * 0.1,
                ShooterPosition.Y + muzzleVelocityY - 25 + muzzleVelocityX * 0.1);
            Simulation.AddParticle(
                MilitarySpriteStrip.MuzzleFlash,
                traceStart,
                0,
                0,
                1,
                8,
                glow: true);
            Simulation.AddCombatTrace(
                traceStart,
                traceEnd,
                MilitaryCombatTraceKind.Sniper,
                6,
                2);
        }

        if (target is null)
        {
            var missPoint = new MilitaryPoint(aim.X, aim.Y);
            Simulation.AddSpark(missPoint, 20);
            Simulation.AddSpark(missPoint, 20);
            Simulation.AddSpark(missPoint, 20);
            return true;
        }

        var impactPoint = new MilitaryPoint(target.Position.X, target.Position.Y - 6);
        if (target.Definition.IsMetal)
        {
            Simulation.AddSpark(impactPoint, 20);
        }
        else
        {
            Simulation.AddParticle(
                MilitarySpriteStrip.Blood,
                target.Position,
                0.5,
                0.5,
                0.5,
                8);
        }

        var damage = target.Definition.IsMetal
            ? new MilitaryDamageProfile(DirectDamage: 150, Burn: 5)
            : new MilitaryDamageProfile(DirectDamage: 300, Burn: 2);

        if (Simulation.ApplyDamage(target.Id, damage))
            Hits++;

        return true;
    }

    public bool FireAtEnemy(long enemyId)
    {
        var target = Simulation.Enemies.FirstOrDefault(enemy => enemy.Id == enemyId);
        return target is not null && FireAt(target.Position);
    }
}