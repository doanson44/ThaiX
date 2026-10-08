namespace ThaiX.Client.Services.Games.MilitaryTowerDefense;

public enum MilitaryGameStatus
{
    Planning,
    Running,
    Victory,
    Defeat
}

public sealed record MilitaryPath(IReadOnlyList<MilitaryPoint> Points)
{
    public const double DefaultGridCellSize = 32;
    public bool UsesGridMovement { get; init; }

    public static MilitaryPath FromGridPath(
        IReadOnlyList<MilitaryGridPoint> gridPath,
        double cellSize = DefaultGridCellSize)
    {
        ArgumentNullException.ThrowIfNull(gridPath);
        if (gridPath.Count < 2)
            throw new ArgumentException("A movement path requires at least two grid cells.", nameof(gridPath));
        if (cellSize <= 0 || double.IsNaN(cellSize) || double.IsInfinity(cellSize))
            throw new ArgumentOutOfRangeException(nameof(cellSize));

        return new MilitaryPath(gridPath
            .Select(point => new MilitaryPoint(
                point.X * cellSize + cellSize * 0.5,
                point.Y * cellSize + cellSize * 0.5))
            .ToArray())
        {
            UsesGridMovement = true
        };
    }

    public double Length => Points.Zip(Points.Skip(1),
        (from, to) => from.DistanceTo(to)).Sum();

    public MilitaryPoint PointAt(double distance)
    {
        if (Points.Count == 0)
            return default;

        var remaining = Math.Max(0, distance);
        for (var index = 1; index < Points.Count; index++)
        {
            var from = Points[index - 1];
            var to = Points[index];
            var segmentLength = from.DistanceTo(to);
            if (remaining <= segmentLength)
            {
                var progress = segmentLength <= 0 ? 0 : remaining / segmentLength;
                return new MilitaryPoint(
                    from.X + (to.X - from.X) * progress,
                    from.Y + (to.Y - from.Y) * progress);
            }

            remaining -= segmentLength;
        }

        return Points[^1];
    }
}

public readonly record struct MilitaryPoint(double X, double Y)
{
    public double Length => Math.Sqrt(X * X + Y * Y);

    public double DistanceTo(MilitaryPoint other)
    {
        var deltaX = X - other.X;
        var deltaY = Y - other.Y;
        return Math.Sqrt(deltaX * deltaX + deltaY * deltaY);
    }
}

public sealed record MilitaryEnemyDefinition(
    string Id,
    double Health,
    double Speed,
    int Reward,
    bool IsMetal = false,
    double HeatResistance = 1,
    double RadiationResistance = 1,
    double PoisonResistance = 1,
    double ColdResistance = 1);

public sealed record MilitaryDamageProfile(
    double DirectDamage = 0,
    double Burn = 0,
    double Radiation = 0,
    double Poison = 0,
    double Freeze = 0);

public enum MilitaryTargetMode
{
    Near,
    Far,
    Strong,
    Weak,
    Heat,
    Cold
}

public sealed record MilitaryTowerDefinition(
    string Id,
    int Cost,
    double Range,
    double Damage,
    double RateOfFire,
    MilitaryTargetMode TargetMode = MilitaryTargetMode.Near,
    bool IsSupport = false,
    MilitaryDamageProfile? SupportDamage = null,
    int ShotLimit = 0,
    MilitaryDamageProfile? DamageProfile = null,
    MilitaryDamageProfile? MetalDamageProfile = null,
    MilitaryProjectileProfile? ProjectileProfile = null,
    double DamageUpgradeScale = 1,
    double StatusUpgradeScale = 0,
    double MetalDamageUpgradeScale = 1,
    double ExperienceLimit = 500);

public enum MilitaryTowerUpgradeType
{
    Damage,
    Range,
    RateOfFire
}

public sealed class MilitaryEnemy
{
    internal MilitaryEnemy(long id, MilitaryEnemyDefinition definition, MilitaryPath path)
    {
        Id = id;
        Definition = definition;
        Path = path;
        Position = path.Points[0];
        Health = definition.Health;
        CoreTemperature = definition.IsMetal ? 200 : 35;
        SetVelocity(path.Points[1]);
        BaseTemperature = definition.IsMetal ? 200 : 35;
        UpperTemperature = definition.IsMetal ? 500 : 200;
        LowerTemperature = definition.IsMetal ? 0 : -200;
    }

    public long Id { get; }
    public MilitaryEnemyDefinition Definition { get; }
    public MilitaryPath Path { get; }
    public double Health { get; internal set; }
    public double Distance { get; private set; }
    public double CoreTemperature { get; private set; }
    public double BaseTemperature { get; }
    public double UpperTemperature { get; }
    public double LowerTemperature { get; }
    public double BurnDuration { get; private set; }
    public double RadiationDuration { get; private set; }
    public double PoisonDuration { get; private set; }
    public double FreezeDuration { get; private set; }
    public bool IsFrozen { get; private set; }
    public int FrozenFrame { get; private set; }
    public MilitaryPoint Position { get; private set; }
    /// <summary>Direction of movement in radians, used to pick the facing sprite frame.</summary>
    public double MovementAngle { get; private set; }
    internal bool HasReachedEnd => Path.UsesGridMovement
        ? _targetIndex >= Path.Points.Count
        : Distance >= Path.Length;

    internal void Move(double elapsedUnits)
    {
        var movement = Definition.Speed * MovementMultiplier * elapsedUnits;
        if (!Path.UsesGridMovement)
        {
            Distance += movement;
            Position = Path.PointAt(Distance);
            return;
        }

        Position = new MilitaryPoint(
            Position.X + _velocityX * movement,
            Position.Y + _velocityY * movement);
        Distance += movement;

        var target = Path.Points[_targetIndex];
        if (!double.IsFinite(Position.X)
            || !double.IsFinite(Position.Y)
            || !double.IsFinite(target.X)
            || !double.IsFinite(target.Y))
            return;

        var gridX = (int)Math.Floor(Position.X / MilitaryPath.DefaultGridCellSize);
        var gridY = (int)Math.Floor(Position.Y / MilitaryPath.DefaultGridCellSize);
        if (gridX == (int)Math.Floor(target.X / MilitaryPath.DefaultGridCellSize)
            && gridY == (int)Math.Floor(target.Y / MilitaryPath.DefaultGridCellSize))
        {
            _targetIndex++;
            if (!HasReachedEnd)
                SetVelocity(Path.Points[_targetIndex]);
        }
    }

    internal MilitaryPoint PredictPosition(double lookAhead) =>
        new(
            Position.X + _velocityX * lookAhead,
            Position.Y + _velocityY * lookAhead);

    private void SetVelocity(MilitaryPoint target)
    {
        var deltaX = target.X - Position.X;
        var deltaY = target.Y - Position.Y;
        var distance = new MilitaryPoint(deltaX, deltaY).Length;
        _velocityX = distance <= 0 ? 0 : deltaX / distance;
        _velocityY = distance <= 0 ? 0 : deltaY / distance;
        MovementAngle = Math.Atan2(_velocityY, _velocityX);
        SetDesiredAngle();
    }

    /// <summary>Smoothed vehicle hull angle in degrees, matching the legacy setAngle easing.</summary>
    public double DesiredAngleDegrees { get; private set; }

    private void SetDesiredAngle()
    {
        var degrees = MovementAngle * 180 / Math.PI;
        if (degrees != DesiredAngleDegrees)
        {
            var delta = ClosestAngle(DesiredAngleDegrees, degrees) * 0.3;
            if (Math.Abs(delta) < 0.1)
                DesiredAngleDegrees = degrees;
            else
                DesiredAngleDegrees += delta;
        }

        if (DesiredAngleDegrees >= 180)
            DesiredAngleDegrees -= 360;
        else if (DesiredAngleDegrees <= -180)
            DesiredAngleDegrees += 360;
    }

    private static double ClosestAngle(double target, double angle)
    {
        var delta = angle - target;
        delta %= 360;
        delta += 540;
        delta %= 360;
        return delta - 180;
    }

    internal void MarkRemoved() => Position = new MilitaryPoint(-50, -50);

    internal bool ApplyDamage(MilitaryDamageProfile damage)
    {
        var previousHealth = Health;
        Health -= damage.DirectDamage;
        RadiationDuration += damage.Radiation * Definition.RadiationResistance;
        CoreTemperature += damage.Burn * Definition.HeatResistance;
        PoisonDuration += damage.Poison * Definition.PoisonResistance;
        CoreTemperature -= damage.Freeze * Definition.ColdResistance;

        if (CoreTemperature > UpperTemperature)
            BurnDuration = CoreTemperature;

        if (CoreTemperature < LowerTemperature)
        {
            FreezeDuration = Math.Abs(CoreTemperature * 0.2);
            if (!IsFrozen)
                FrozenFrame = (int)(Id % 5);
            IsFrozen = true;
        }

        return damage.DirectDamage > 0 && previousHealth > 0 && Health <= 0;
    }

    internal bool AdvanceEffects()
    {
        if (CoreTemperature > BaseTemperature)
            CoreTemperature -= 0.02;

        if (CoreTemperature < BaseTemperature)
            CoreTemperature += 0.02;

        if (BurnDuration > 0)
        {
            BurnDuration--;
            FreezeDuration = 0;
            Health -= 0.5;
        }

        if (FreezeDuration > 0)
            FreezeDuration--;

        if (RadiationDuration > 0)
        {
            RadiationDuration--;
            Health -= 0.3;
        }

        if (PoisonDuration > 0)
        {
            if (Definition.IsMetal)
                PoisonDuration = 0;
            else
            {
                PoisonDuration--;
                Health -= 0.5;
            }
        }

        if (IsFrozen && FreezeDuration <= 0)
            IsFrozen = false;

        _movementMultiplier = FreezeDuration > 0
            ? 0
            : PoisonDuration > 0
                ? 0.6
                : RadiationDuration > 0
                    ? Definition.IsMetal ? 0.4 : 0.6
                    : BurnDuration > 0 && !Definition.IsMetal
                        ? 1.2
                        : 1;

        FxTick++;
        if (FxTick <= 4)
            return false;

        FxTick = 0;
        return true;
    }

    private int FxTick { get; set; }

    private int _targetIndex = 1;
    private double _velocityX;
    private double _velocityY;
    private double _movementMultiplier = 1;

    internal double MovementMultiplier => _movementMultiplier;
    internal double VelocityX => _velocityX;
    internal double VelocityY => _velocityY;
    public double Progress => Path.Length <= 0 ? 1 : Math.Clamp(Distance / Path.Length, 0, 1);
}

public sealed class MilitaryTower
{
    internal MilitaryTower(
        long id,
        MilitaryTowerDefinition definition,
        MilitaryGridPoint cell,
        MilitaryPoint position)
    {
        Id = id;
        Definition = definition;
        Cell = cell;
        Position = position;
        ExperienceLimit = definition.ExperienceLimit;
    }

    public long Id { get; }
    public MilitaryTowerDefinition Definition { get; }
    public MilitaryGridPoint Cell { get; internal set; }
    public MilitaryPoint Position { get; internal set; }
    public bool IsHeld { get; internal set; }
    public double SaleValue => Definition.Cost * 0.5;
    private double _damageLevel;
    private double _rangeLevel;
    private double _rateOfFireLevel;

    public double Loading { get; internal set; }
    public long? TargetId { get; internal set; }
    public int Kills { get; internal set; }
    public int ShotsFired { get; internal set; }
    public double DamageDealt { get; internal set; }
    public double Experience { get; internal set; }
    public double ExperienceLimit { get; internal set; }
    public double Range => Definition.Range * (1 + _rangeLevel);
    public double Damage => Definition.Damage * (1 + _damageLevel);
    public double RateOfFire => Definition.RateOfFire * (1 + _rateOfFireLevel);
    public double DamageUpgradeLevel => _damageLevel;
    public double RangeUpgradeLevel => _rangeLevel;
    public double RateOfFireUpgradeLevel => _rateOfFireLevel;

    internal void AddExperience(double damage) =>
        Experience += Math.Floor(damage);

    internal void AdvanceExperience()
    {
        if (Experience < ExperienceLimit)
            return;

        Experience -= ExperienceLimit;
        ExperienceLimit *= 1.2;
    }

    public bool UpgradeDamage(ref int funds) => Upgrade(ref _damageLevel, ref funds);
    public bool UpgradeRange(ref int funds) => Upgrade(ref _rangeLevel, ref funds);
    public bool UpgradeRateOfFire(ref int funds) => Upgrade(ref _rateOfFireLevel, ref funds);

    private bool Upgrade(ref double level, ref int funds)
    {
        var cost = (int)Math.Floor(Definition.Cost * 0.25);
        if (level >= 1 || funds <= cost)
            return false;

        funds -= cost;
        level += 0.2;
        return true;
    }
}

public sealed class MilitaryGameSimulation
{
    public sealed class MilitarySupportProjectile(
        MilitaryPoint impact,
        double damage,
        MilitaryDamageProfile statusDamage,
        bool createsFireCloud,
        bool createsPoisonCloud,
        MilitaryTower owner)
    {
        public MilitaryPoint Impact { get; } = impact;
        public MilitaryTower Owner { get; } = owner;
        public double Damage { get; } = damage;
        public MilitaryDamageProfile StatusDamage { get; } = statusDamage;
        public bool CreatesFireCloud { get; } = createsFireCloud;
        public bool CreatesPoisonCloud { get; } = createsPoisonCloud;
        public double Height { get; private set; } = 450;
        public double VerticalVelocity { get; private set; } = -0.5;
        public int Frame { get; private set; }
        private double _frameTime;

        public bool Advance(double elapsedUnits)
        {
            Height += VerticalVelocity * elapsedUnits;
            VerticalVelocity -= 0.09 * elapsedUnits;
            _frameTime += 0.2 * elapsedUnits;
            Frame = (int)Math.Floor(_frameTime);
            if (Frame >= MilitarySpriteStrip.Shell.FrameCount)
            {
                _frameTime = 0;
                Frame = 0;
            }

            return Height < 0;
        }
    }

    public sealed class MilitaryAreaEffect(
        MilitaryPoint position,
        double radius,
        MilitaryDamageProfile damage,
        double life,
        double interval)
    {
        public MilitaryPoint Position { get; } = position;
        public double Radius { get; } = radius;
        public MilitaryDamageProfile Damage { get; } = damage;
        public double LifeRemaining { get; private set; } = life;
        public double Interval { get; } = interval;
        private double _elapsed;

        public bool Advance(double elapsedUnits)
        {
            LifeRemaining -= elapsedUnits;
            _elapsed += elapsedUnits;

            if (_elapsed < Interval)
                return false;

            _elapsed = 0;
            return true;
        }
    }

    private readonly List<MilitaryEnemy> _enemies = [];
    private readonly List<MilitaryTower> _towers = [];
    private readonly List<MilitarySupportProjectile> _supportProjectiles = [];
    private readonly List<MilitaryProjectile> _projectiles = [];
    private readonly List<MilitaryCombatTrace> _combatTraces = [];
    private readonly List<MilitaryAreaEffect> _areaEffects = [];
    private readonly List<MilitaryParticle> _particles = [];
    private readonly List<MilitaryDecal> _decals = [];
    private readonly List<MilitarySpark> _sparks = [];
    private readonly List<MilitarySound> _sounds = [];
    private readonly Dictionary<string, double> _supportCharges = new(StringComparer.Ordinal);
    private readonly List<object> _projectileActors = [];
    private readonly List<object> _renderElements = [];
    private readonly Random _random;
    private long _nextEnemyId = 1;
    private long _nextTowerId = 1;
    private long _nextProjectileId = 1;

    public MilitaryGameSimulation(
        MilitaryPath path,
        int startingFunds,
        double levelHealth = 1000,
        MilitaryLevelMapDefinition? levelMap = null,
        Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.Points.Count < 2)
            throw new ArgumentException("A game path requires at least two points.", nameof(path));
        if (startingFunds < 0)
            throw new ArgumentOutOfRangeException(nameof(startingFunds));
        if (levelHealth <= 0)
            throw new ArgumentOutOfRangeException(nameof(levelHealth));

        Path = path;
        LevelMap = levelMap;
        Funds = startingFunds;
        LevelHealth = levelHealth;
        _random = random ?? new Random(0);
    }

    public MilitaryPath Path { get; }
    public MilitaryLevelMapDefinition? LevelMap { get; }
    public MilitaryGameStatus Status { get; private set; } = MilitaryGameStatus.Planning;
    public int Funds { get; private set; }
    public double LevelHealth { get; private set; }
    public int Tick { get; private set; }
    public int Score { get; private set; }
    public IReadOnlyList<MilitaryEnemy> Enemies => _enemies;
    public IReadOnlyList<MilitaryTower> Towers => _towers;
    public IReadOnlyList<MilitaryProjectile> Projectiles => _projectiles;
    public IReadOnlyList<MilitarySupportProjectile> SupportProjectiles => _supportProjectiles;
    public IReadOnlyList<MilitaryCombatTrace> CombatTraces => _combatTraces;
    public IReadOnlyList<MilitaryAreaEffect> AreaEffects => _areaEffects;
    public IReadOnlyList<MilitaryParticle> Particles => _particles;
    public IReadOnlyList<MilitaryDecal> Decals => _decals;
    public IReadOnlyList<MilitarySpark> Sparks => _sparks;
    /// <summary>Queued sound cues for the host audio service.</summary>
    public IReadOnlyList<MilitarySound> Sounds => _sounds;
    public int ActiveProjectileCount => _projectiles.Count + _areaEffects.Count;
    public int ActiveSupportProjectileCount => _supportProjectiles.Count;
    public double GetSupportCharge(string towerId) =>
        _supportCharges.GetValueOrDefault(towerId);
    public bool IsSupportReady(string towerId) =>
        GetSupportCharge(towerId) >= 100;
    public int ActiveAreaEffectCount => _areaEffects.Count;

    internal void AddCombatTrace(
        MilitaryPoint start,
        MilitaryPoint end,
        MilitaryCombatTraceKind kind,
        double life,
        double weight = 1)
    {
        if (!double.IsFinite(start.X)
            || !double.IsFinite(start.Y)
            || !double.IsFinite(end.X)
            || !double.IsFinite(end.Y)
            || !double.IsFinite(life)
            || life <= 0)
            return;

        AddCombatTrace(new MilitaryCombatTrace(start, end, kind, life, weight));
    }

    /// <summary>
    /// Adds a legacy effect particle. The effect stream deliberately does not consume the
    /// simulation random source, so cosmetic jitter can never change gameplay outcomes.
    /// </summary>
    internal void AddParticle(
        MilitarySpriteStrip strip,
        MilitaryPoint position,
        double velocityX,
        double velocityY,
        double frameRate,
        double lifeSpan,
        bool glow = false)
    {
        if (!double.IsFinite(position.X) || !double.IsFinite(position.Y))
            return;

        _particles.Add(new MilitaryParticle(
            strip,
            position,
            velocityX,
            velocityY,
            frameRate,
            lifeSpan,
            glow));
    }

    internal void AddSpark(MilitaryPoint position, int life)
    {
        if (!double.IsFinite(position.X) || !double.IsFinite(position.Y))
            return;

        _sparks.Add(new MilitarySpark(
            position,
            life,
            -4 + Random.Shared.NextDouble() * 8,
            -4 + Random.Shared.NextDouble() * 4,
            fade: true));
    }

    internal void AddDecal(MilitarySpriteStrip strip, MilitaryPoint position)
    {
        if (!double.IsFinite(position.X) || !double.IsFinite(position.Y))
            return;

        var jittered = new MilitaryPoint(
            position.X + (-4 + Random.Shared.NextDouble() * 8),
            position.Y + (-4 + Random.Shared.NextDouble() * 8));
        _decals.Add(new MilitaryDecal(jittered, strip, Random.Shared.Next(strip.FrameCount)));
    }

    internal void AddSound(MilitarySound sound)
    {
        if (_sounds.Count < 64)
            _sounds.Add(sound);
    }

    /// <summary>Returns the queued sound cues and clears the queue.</summary>
    public IReadOnlyList<MilitarySound> DrainSounds()
    {
        if (_sounds.Count == 0)
            return [];

        var drained = _sounds.ToArray();
        _sounds.Clear();
        return drained;
    }

    public bool TryBuildTower(MilitaryTowerDefinition definition, MilitaryPoint position)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (Status is MilitaryGameStatus.Victory or MilitaryGameStatus.Defeat
            || !IsValidTowerDefinition(definition)
            || !IsValidPosition(position)
            || Funds < definition.Cost)
            return false;

        var cell = ToGridCell(position);

        // Support strikes are placed anywhere: the legacy X.dropTower skips the grid
        // occupancy check and never writes a tower value into the level grid.
        if (!definition.IsSupport)
        {
            if (LevelMap is not null && !LevelMap.IsBuildable(cell))
                return false;

            if (_towers.Any(tower => !tower.Definition.IsSupport && tower.Cell == cell))
                return false;
        }

        Funds -= definition.Cost;
        _towers.Add(new MilitaryTower(_nextTowerId++, definition, cell, ToCellCenter(cell)));
        return true;
    }

    public bool TryBeginBuildTower(MilitaryTowerDefinition definition, out long towerId)
    {
        ArgumentNullException.ThrowIfNull(definition);
        towerId = 0;
        if (Status is MilitaryGameStatus.Victory or MilitaryGameStatus.Defeat
            || !IsValidTowerDefinition(definition)
            || Funds < definition.Cost
            || (definition.IsSupport && !IsSupportReady(definition.Id)))
            return false;

        Funds -= definition.Cost;
        if (definition.IsSupport)
            _supportCharges[definition.Id] = 0;

        var tower = new MilitaryTower(
            _nextTowerId++,
            definition,
            new MilitaryGridPoint(-1, -1),
            default)
        {
            IsHeld = true
        };
        _towers.Add(tower);
        towerId = tower.Id;
        return true;
    }

    public bool TryMoveTower(long towerId, MilitaryPoint position)
    {
        if (Status is MilitaryGameStatus.Victory or MilitaryGameStatus.Defeat
            || !IsValidPosition(position)
            || Funds < 10)
            return false;

        var tower = _towers.FirstOrDefault(candidate => candidate.Id == towerId);
        if (tower is null || tower.Definition.IsSupport)
            return false;

        var cell = ToGridCell(position);
        if (_towers.Any(candidate => candidate.Id != towerId
                && !candidate.Definition.IsSupport
                && candidate.Cell == cell)
            || (LevelMap is not null && !LevelMap.IsBuildable(cell)))
            return false;

        Funds -= 10;
        tower.Cell = cell;
        tower.Position = ToCellCenter(cell);
        tower.TargetId = null;
        return true;
    }

    public bool TryBeginMoveTower(long towerId)
    {
        if (Status is MilitaryGameStatus.Victory or MilitaryGameStatus.Defeat
            || Funds < 10)
            return false;

        var tower = _towers.FirstOrDefault(candidate => candidate.Id == towerId);
        if (tower is null || tower.Definition.IsSupport || tower.IsHeld)
            return false;

        Funds -= 10;
        tower.Cell = new MilitaryGridPoint(-1, -1);
        tower.IsHeld = true;
        tower.TargetId = null;
        return true;
    }

    public bool TryCompleteMoveTower(long towerId, MilitaryPoint position)
    {
        if (Status is MilitaryGameStatus.Victory or MilitaryGameStatus.Defeat
            || !IsValidPosition(position))
            return false;

        var tower = _towers.FirstOrDefault(candidate => candidate.Id == towerId);
        if (tower is null || !tower.IsHeld)
            return false;

        var cell = ToGridCell(position);
        if (!tower.Definition.IsSupport
            && (_towers.Any(candidate => candidate.Id != towerId
                    && !candidate.Definition.IsSupport
                    && candidate.Cell == cell)
                || (LevelMap is not null && !LevelMap.IsBuildable(cell))))
            return false;

        tower.Cell = cell;
        tower.Position = ToCellCenter(cell);
        tower.IsHeld = false;
        tower.TargetId = null;
        return true;
    }

    public bool TrySellTower(long towerId)
    {
        if (Status is MilitaryGameStatus.Victory or MilitaryGameStatus.Defeat)
            return false;

        var tower = _towers.FirstOrDefault(candidate => candidate.Id == towerId);
        if (tower is null || tower.Definition.IsSupport)
            return false;

        Funds += (int)Math.Floor(tower.SaleValue);
        _towers.Remove(tower);
        return true;
    }

    public bool TryUpgradeTower(long towerId, MilitaryTowerUpgradeType upgradeType)
    {
        if (Status is MilitaryGameStatus.Victory or MilitaryGameStatus.Defeat)
            return false;

        var tower = _towers.FirstOrDefault(candidate => candidate.Id == towerId);
        if (tower is null || tower.Definition.IsSupport)
            return false;

        var funds = Funds;
        var upgraded = upgradeType switch
        {
            MilitaryTowerUpgradeType.Damage => tower.UpgradeDamage(ref funds),
            MilitaryTowerUpgradeType.Range => tower.UpgradeRange(ref funds),
            MilitaryTowerUpgradeType.RateOfFire => tower.UpgradeRateOfFire(ref funds),
            _ => false
        };

        if (upgraded)
            Funds = funds;

        return upgraded;
    }

    private static bool IsValidPosition(MilitaryPoint position) =>
        double.IsFinite(position.X) && double.IsFinite(position.Y)
        && position.X >= 0 && position.Y >= 0;

    private static bool IsValidTowerDefinition(MilitaryTowerDefinition definition) =>
        !string.IsNullOrWhiteSpace(definition.Id)
        && definition.Cost >= 0
        && double.IsFinite(definition.Range) && definition.Range > 0
        && double.IsFinite(definition.Damage) && definition.Damage > 0
        && double.IsFinite(definition.RateOfFire) && definition.RateOfFire > 0
        && double.IsFinite(definition.DamageUpgradeScale) && definition.DamageUpgradeScale >= 0
        && double.IsFinite(definition.StatusUpgradeScale) && definition.StatusUpgradeScale >= 0
        && double.IsFinite(definition.MetalDamageUpgradeScale) && definition.MetalDamageUpgradeScale >= 0
        && (!definition.IsSupport || definition.ShotLimit > 0)
        && (definition.ProjectileProfile is not { } projectileProfile
            || (double.IsFinite(projectileProfile.Speed) && projectileProfile.Speed > 0
                && double.IsFinite(projectileProfile.CollisionRadius) && projectileProfile.CollisionRadius > 0
                && double.IsFinite(projectileProfile.SplashRadius) && projectileProfile.SplashRadius >= 0
                && double.IsFinite(projectileProfile.SplashDamageScale) && projectileProfile.SplashDamageScale >= 0
                && double.IsFinite(projectileProfile.StartOffset) && projectileProfile.StartOffset >= 0
                && double.IsFinite(projectileProfile.VerticalOffset)
                && double.IsFinite(projectileProfile.Gravity) && projectileProfile.Gravity > 0
                && double.IsFinite(projectileProfile.VerticalVelocityScale) && projectileProfile.VerticalVelocityScale >= 0
                && (projectileProfile.Lifetime is not double lifetime
                    || double.IsFinite(lifetime) && lifetime > 0)));

    private void AdvanceSupportCharges(double elapsedUnits)
    {
        foreach (var tower in MilitaryTowerCatalog.Support)
            _supportCharges[tower.Id] = Math.Min(
                100,
                GetSupportCharge(tower.Id) + elapsedUnits * 0.02625);
    }

    private static MilitaryGridPoint ToGridCell(MilitaryPoint position) =>
        new((int)Math.Floor(Math.Min(position.X, 640) / MilitaryPath.DefaultGridCellSize),
            (int)Math.Floor(position.Y / MilitaryPath.DefaultGridCellSize));

    private static MilitaryPoint ToCellCenter(MilitaryGridPoint cell) =>
        new(cell.X * MilitaryPath.DefaultGridCellSize + MilitaryPath.DefaultGridCellSize * 0.5,
            cell.Y * MilitaryPath.DefaultGridCellSize + MilitaryPath.DefaultGridCellSize * 0.5);

    public static MilitaryPoint SnapToCellCenter(MilitaryPoint position) =>
        ToCellCenter(ToGridCell(position));

    public bool SpawnEnemy(MilitaryEnemyDefinition definition) =>
        SpawnEnemy(definition, Path);

    public bool SpawnEnemy(MilitaryEnemyDefinition definition, MilitaryPath path)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(path);
        if (Status is MilitaryGameStatus.Victory or MilitaryGameStatus.Defeat
            || path.Points.Count < 2
            || !double.IsFinite(definition.Health) || definition.Health <= 0
            || !double.IsFinite(definition.Speed) || definition.Speed <= 0
            || definition.Reward < 0
            || !double.IsFinite(definition.HeatResistance) || definition.HeatResistance < 0
            || !double.IsFinite(definition.RadiationResistance) || definition.RadiationResistance < 0
            || !double.IsFinite(definition.PoisonResistance) || definition.PoisonResistance < 0
            || !double.IsFinite(definition.ColdResistance) || definition.ColdResistance < 0)
            return false;

        _enemies.Add(new MilitaryEnemy(_nextEnemyId++, definition, path));
        Status = MilitaryGameStatus.Running;
        return true;
    }

    public void Advance(double elapsedUnits = 1)
    {
        AdvanceBeforeWaveScheduler(elapsedUnits);
        AdvanceAfterWaveScheduler(elapsedUnits);
    }

    internal void AdvanceBeforeWaveScheduler(double elapsedUnits)
    {
        if (elapsedUnits < 0 || double.IsNaN(elapsedUnits) || double.IsInfinity(elapsedUnits))
            throw new ArgumentOutOfRangeException(nameof(elapsedUnits));

        if (Status is MilitaryGameStatus.Victory or MilitaryGameStatus.Defeat)
            return;

        Tick++;
        AdvanceSupportCharges(elapsedUnits);
        if (Status == MilitaryGameStatus.Running)
            MoveEnemies(elapsedUnits);

        ResolveDeaths();
        AdvanceProjectileActors(elapsedUnits);

        var initialTowerCount = _towers.Count;
        for (var index = 0; index < initialTowerCount && index < _towers.Count; index++)
        {
            var tower = _towers[index];
            if (tower.IsHeld)
                continue;

            // The legacy tower stores its firing meter through a uint32 coercion every tick,
            // which truncates the fractional part before the 100 threshold check.
            tower.Loading = Math.Floor(tower.Loading + tower.RateOfFire * elapsedUnits);

            if (tower.Definition.IsSupport)
                FireSupportStrike(tower);
            else if (Status == MilitaryGameStatus.Running)
                Fire(tower);

            tower.AdvanceExperience();
        }

        ResolveDeaths();
    }

    /// <summary>Ends the mission as a defeat, matching the legacy quit button that zeroed level health.</summary>
    public void Forfeit()
    {
        if (Status is MilitaryGameStatus.Victory or MilitaryGameStatus.Defeat)
            return;

        LevelHealth = 0;
        Status = MilitaryGameStatus.Defeat;
    }

    internal void AdvanceAfterWaveScheduler(double elapsedUnits)
    {
        if (Status is MilitaryGameStatus.Victory or MilitaryGameStatus.Defeat)
            return;

        AdvanceRenderElements(elapsedUnits);

        if (LevelHealth <= 0)
        {
            Status = MilitaryGameStatus.Defeat;
            return;
        }

        if (_enemies.Count == 0
            && _projectiles.Count == 0
            && _supportProjectiles.Count == 0
            && _areaEffects.Count == 0
            && Status == MilitaryGameStatus.Running)
            Status = MilitaryGameStatus.Planning;
    }

    private void MoveEnemies(double elapsedUnits)
    {
        var initialEnemyCount = _enemies.Count;
        for (var index = 0; index < initialEnemyCount && index < _enemies.Count; index++)
        {
            var enemy = _enemies[index];
            if (enemy.HasReachedEnd)
            {
                LevelHealth = Math.Max(0, LevelHealth - enemy.Health);
                enemy.MarkRemoved();
                _enemies.RemoveAt(index);
                continue;
            }

            enemy.Move(elapsedUnits);
            if (enemy.HasReachedEnd)
            {
                LevelHealth = Math.Max(0, LevelHealth - enemy.Health);
                enemy.MarkRemoved();
                _enemies.RemoveAt(index);
                continue;
            }

            var emitsStatusEffect = enemy.AdvanceEffects();
            if (emitsStatusEffect)
                AddStatusEffects(enemy);

            if (enemy.Health <= 0)
            {
                AddDeathEffects(enemy);
                Funds += enemy.Definition.Reward;
                enemy.MarkRemoved();
                _enemies.RemoveAt(index);
            }
        }
    }

    /// <summary>
    /// Emits the legacy <c>Enemy.makeFX</c> status particles: one 16px sprite per active
    /// damage-over-time channel, every fifth simulation tick.
    /// </summary>
    private void AddStatusEffects(MilitaryEnemy enemy)
    {
        var origin = new MilitaryPoint(enemy.Position.X, enemy.Position.Y - 8);
        if (enemy.BurnDuration > 0)
        {
            AddParticle(
                MilitarySpriteStrip.Flame,
                origin,
                -0.2 + Random.Shared.NextDouble() * 0.4,
                -Random.Shared.NextDouble() * 0.2,
                0.1,
                8,
                glow: true);
        }

        if (enemy.PoisonDuration > 0)
        {
            AddParticle(
                MilitarySpriteStrip.Poison,
                origin,
                -0.2 + Random.Shared.NextDouble() * 0.4,
                -Random.Shared.NextDouble() * 0.5,
                0.2,
                8);
        }

        if (enemy.RadiationDuration > 0)
        {
            AddParticle(
                MilitarySpriteStrip.Radiation,
                origin,
                -0.2 + Random.Shared.NextDouble() * 0.4,
                -Random.Shared.NextDouble() * 0.5,
                0.2,
                8,
                glow: true);
        }

        if (enemy.FreezeDuration > 0)
        {
            AddParticle(
                MilitarySpriteStrip.Freeze,
                origin,
                -0.2 + Random.Shared.NextDouble() * 0.4,
                -Random.Shared.NextDouble() * 0.5,
                0.1,
                8,
                glow: true);
        }
    }

    /// <summary>Emits the legacy per-archetype <c>deathFX</c> particles and decals.</summary>
    private void AddDeathEffects(MilitaryEnemy enemy)
    {
        if (!double.IsFinite(enemy.Position.X) || !double.IsFinite(enemy.Position.Y))
            return;

        var position = enemy.Position;
        switch (enemy.Definition.Id)
        {
            case "bot_1":
                AddBloodSplats(position, 2);
                AddDecal(MilitarySpriteStrip.Crater, position);
                AddSound(MilitarySound.Explode);
                return;
            case "enemy1":
            case "enemy2":
            case "enemy3":
            case "enemy4":
            case "enemy5":
                AddBloodSplats(position, 4);
                AddDecal(MilitarySpriteStrip.BloodDecal, position);
                AddSound(MilitarySound.Splat);
                return;
            default:
                AddVehicleDeath(position);
                AddSound(MilitarySound.Explode);
                return;
        }
    }

    private void AddBloodSplats(MilitaryPoint position, int count)
    {
        for (var index = 0; index < count; index++)
        {
            AddParticle(
                MilitarySpriteStrip.Blood,
                position,
                -1 + Random.Shared.NextDouble() * 2,
                -Random.Shared.NextDouble() * 2,
                0.5,
                8);
        }
    }

    private void AddVehicleDeath(MilitaryPoint position)
    {
        AddParticle(MilitarySpriteStrip.FlameShot, position,
            -0.5 + Random.Shared.NextDouble(), -Random.Shared.NextDouble() * 2, 0.1, 10, glow: true);
        AddParticle(MilitarySpriteStrip.FlameShot, position,
            -0.5 + Random.Shared.NextDouble(), -Random.Shared.NextDouble(), 0.2, 10, glow: true);
        AddParticle(MilitarySpriteStrip.Smoke, position,
            -0.5 + Random.Shared.NextDouble(), -Random.Shared.NextDouble(), 0.1, 10);
        AddParticle(MilitarySpriteStrip.Smoke, position,
            -0.5 + Random.Shared.NextDouble(), -Random.Shared.NextDouble() * 1.2, 0.1, 10);
        AddParticle(MilitarySpriteStrip.Smoke, position,
            -0.5 + Random.Shared.NextDouble(), -Random.Shared.NextDouble(), 0.2, 10);
        AddDecal(MilitarySpriteStrip.Crater, position);
    }

    public bool TrySpendSniperShot()
    {
        if (Funds < 0)
            return false;

        Funds--;
        return true;
    }

    public bool ApplyDamage(long enemyId, MilitaryDamageProfile damage)
    {
        ArgumentNullException.ThrowIfNull(damage);
        if (Status is MilitaryGameStatus.Victory or MilitaryGameStatus.Defeat
            || damage.DirectDamage < 0
            || damage.Burn < 0
            || damage.Radiation < 0
            || damage.Poison < 0
            || damage.Freeze < 0)
            return false;

        var enemy = _enemies.FirstOrDefault(candidate => candidate.Id == enemyId);
        if (enemy is null)
            return false;

        ApplyDamageToEnemy(enemy, damage);
        return true;
    }

    private void Fire(MilitaryTower tower)
    {
        var target = tower.TargetId is long targetId
            ? _enemies.FirstOrDefault(enemy => enemy.Id == targetId)
            : null;

        if (target is null || target.Health <= 0)
        {
            target = FindTarget(tower);
            tower.TargetId = target?.Id;
            return;
        }

        if (tower.Loading < 100)
            return;

        if (target.Position.DistanceTo(tower.Position) > tower.Range)
        {
            target = FindTarget(tower);
            tower.TargetId = target?.Id;
            tower.Loading = 90;
            return;
        }

        if (tower.Definition.Id == "tower1" && target.CoreTemperature <= 60)
        {
            tower.Loading = 0;
            target = FindTarget(tower);
            tower.TargetId = target?.Id;
            return;
        }

        var baseProfile = target.Definition.IsMetal
            ? tower.Definition.MetalDamageProfile ?? tower.Definition.DamageProfile
            : tower.Definition.DamageProfile;
        var profile = baseProfile ?? new MilitaryDamageProfile(DirectDamage: tower.Damage);
        var damageUpgradeScale = target.Definition.IsMetal
            ? tower.Definition.MetalDamageUpgradeScale
            : tower.Definition.DamageUpgradeScale;
        var upgradeScale = 1 + tower.DamageUpgradeLevel * damageUpgradeScale;
        var statusUpgradeScale = 1 + tower.DamageUpgradeLevel * tower.Definition.StatusUpgradeScale;
        var damageProfile = profile with
        {
            DirectDamage = profile.DirectDamage * upgradeScale,
            Burn = profile.Burn * statusUpgradeScale,
            Radiation = profile.Radiation * statusUpgradeScale,
            Poison = profile.Poison * statusUpgradeScale,
            Freeze = profile.Freeze * statusUpgradeScale
        };

        if (tower.Definition.ProjectileProfile is { } projectileProfile)
        {
            var projectileAimPosition = tower.Definition.Id == "tower1"
                ? target.PredictPosition(4)
                : target.Position;
            var deltaX = projectileAimPosition.X - tower.Position.X;
            var deltaY = projectileAimPosition.Y - tower.Position.Y;
            var distance = new MilitaryPoint(deltaX, deltaY).Length;
            var directionX = distance <= 0 ? 0 : deltaX / distance;
            var directionY = distance <= 0 ? 0 : deltaY / distance;
            var position = new MilitaryPoint(
                tower.Position.X + directionX * projectileProfile.StartOffset,
                tower.Position.Y + directionY * projectileProfile.StartOffset + projectileProfile.VerticalOffset);

            var initialVelocityX = projectileProfile.Kind is MilitaryProjectileKind.TrackingPoison
                or MilitaryProjectileKind.TrackingFlame
                ? -0.2 + _random.NextDouble() * 0.4
                : 0;
            var initialVelocityY = projectileProfile.Kind is MilitaryProjectileKind.TrackingPoison
                or MilitaryProjectileKind.TrackingFlame
                ? -0.5 - _random.NextDouble() * 0.5
                : 0;

            var projectile = new MilitaryProjectile(
                _nextProjectileId++,
                tower,
                target,
                position,
                damageProfile,
                projectileProfile,
                initialVelocityX,
                initialVelocityY);
            _projectiles.Add(projectile);
            if (projectileProfile.Kind == MilitaryProjectileKind.HomingMissile)
                _projectileActors.Add(projectile);
            else
                _renderElements.Add(projectile);

            AddSound(projectileProfile.Kind switch
            {
                MilitaryProjectileKind.HomingMissile => MilitarySound.Missile,
                MilitaryProjectileKind.TrackingPoison => MilitarySound.Bio,
                MilitaryProjectileKind.TrackingFlame => MilitarySound.Flame,
                _ => MilitarySound.Launcher
            });
        }
        else
        {
            FireHitscan(tower, target, damageProfile);
        }

        tower.Loading = 0;
        if (tower.Definition.Id == "tower6")
            tower.TargetId = null;

        ResolveDeaths();
    }

    /// <summary>
    /// Reproduces the legacy hitscan firing path, including the muzzle flash, tapered
    /// tracer, laser blast chain and impact spark/blood particles of each tower.
    /// </summary>
    private void FireHitscan(
        MilitaryTower tower,
        MilitaryEnemy target,
        MilitaryDamageProfile damage)
    {
        var towerId = tower.Definition.Id;
        var targetPosition = target.Position;
        var velocityX = target.VelocityX;
        var velocityY = target.VelocityY;
        var impactPosition = new MilitaryPoint(targetPosition.X, targetPosition.Y - 6);
        AddSound(towerId switch
        {
            "tower2" => MilitarySound.Rifle,
            "tower3" => MilitarySound.Sniper,
            "tower4" => MilitarySound.Electro,
            "tower5" => MilitarySound.Shotgun,
            "tower6" => MilitarySound.Laser,
            "tower10" => MilitarySound.MachineGun,
            _ => MilitarySound.Rifle
        });

        if (towerId == "tower4")
        {
            var towerMuzzle = new MilitaryPoint(tower.Position.X, tower.Position.Y - 24);
            AddCombatTrace(new MilitaryCombatTrace(
                towerMuzzle,
                new MilitaryPoint(targetPosition.X, targetPosition.Y - 8),
                MilitaryCombatTraceKind.Lightning,
                tower.Damage));
            AddParticle(
                MilitarySpriteStrip.BlueFlash,
                new MilitaryPoint(targetPosition.X, targetPosition.Y - 8),
                velocityX,
                velocityY,
                0.5,
                8,
                glow: true);
            AddParticle(MilitarySpriteStrip.BlueFlash, towerMuzzle, 0, 0, 0.5, 8, glow: true);
            AddSpark(new MilitaryPoint(targetPosition.X, targetPosition.Y - 8), 20);
            ApplyDamageToEnemy(target, damage, tower);
            return;
        }

        var aimX = targetPosition.X + velocityX * 4 - tower.Position.X;
        var aimY = targetPosition.Y + velocityY * 4 - tower.Position.Y;
        var aimLength = new MilitaryPoint(aimX, aimY).Length;
        var offsetX = aimLength <= 0 ? 0 : aimX / aimLength * 20;
        var offsetY = aimLength <= 0 ? 0 : aimY / aimLength * 20;

        var muzzle = towerId switch
        {
            "tower2" => new MilitaryPoint(
                tower.Position.X + offsetX - offsetY * 0.1,
                tower.Position.Y + offsetY - 10 + offsetX * 0.1),
            "tower3" => new MilitaryPoint(
                tower.Position.X + offsetX - offsetY * 0.1,
                tower.Position.Y + offsetY - 25 + offsetX * 0.1),
            "tower5" => new MilitaryPoint(
                tower.Position.X + offsetX - offsetY * 0.1,
                tower.Position.Y + offsetY - 12 + offsetX * 0.1),
            "tower6" => new MilitaryPoint(
                tower.Position.X + offsetX - offsetY * 0.1,
                tower.Position.Y + offsetY - 10 + offsetX * 0.1),
            _ => new MilitaryPoint(
                tower.Position.X + offsetX,
                tower.Position.Y + offsetY - 8)
        };

        AddParticle(MilitarySpriteStrip.MuzzleFlash, muzzle, 0, 0, 1, 8, glow: true);

        if (towerId == "tower6")
        {
            var stepX = aimLength <= 0 ? 0 : aimX / aimLength * 5;
            var stepY = aimLength <= 0 ? 0 : aimY / aimLength * 5;
            var blastX = tower.Position.X + offsetX;
            var blastY = tower.Position.Y + offsetY - 10;
            var blastCount = (int)Math.Round(aimLength / 5) - 4;
            var blastRate = 2.0;
            for (var index = 0; index < blastCount; index++)
            {
                if (blastRate > 0.3)
                    blastRate -= 0.1;

                AddParticle(
                    MilitarySpriteStrip.LaserBlast,
                    new MilitaryPoint(blastX, blastY),
                    0,
                    0,
                    blastRate,
                    8,
                    glow: true);
                blastX += stepX;
                blastY += stepY;
            }

            AddCombatTrace(new MilitaryCombatTrace(
                muzzle,
                impactPosition,
                MilitaryCombatTraceKind.EnergyBeam,
                6,
                2));
            AddSpark(impactPosition, 20);
            AddSpark(impactPosition, 20);
            AddSpark(impactPosition, 20);
            ApplyDamageToEnemy(target, damage, tower);
            return;
        }

        if (towerId == "tower5")
        {
            for (var pellet = 0; pellet < 3; pellet++)
            {
                var spreadX = Random.Shared.NextDouble() * 16 - 8;
                var spreadY = Random.Shared.NextDouble() * 16 - 8;
                AddCombatTrace(new MilitaryCombatTrace(
                    muzzle,
                    new MilitaryPoint(impactPosition.X + spreadX, impactPosition.Y + spreadY),
                    MilitaryCombatTraceKind.Shotgun,
                    5,
                    3));
            }
        }
        else
        {
            AddCombatTrace(new MilitaryCombatTrace(
                muzzle,
                impactPosition,
                MilitaryCombatTraceKind.Bullet,
                6,
                2));
        }

        if (target.Definition.IsMetal)
        {
            AddSpark(impactPosition, 20);
        }
        else
        {
            AddParticle(
                MilitarySpriteStrip.Blood,
                targetPosition,
                offsetX * 0.05,
                offsetY * 0.05,
                0.5,
                8);
        }

        ApplyDamageToEnemy(target, damage, tower);
    }

    private void AddCombatTrace(MilitaryCombatTrace trace)
    {
        _combatTraces.Add(trace);
        _renderElements.Add(trace);
    }

    private void AdvanceProjectileActors(double elapsedUnits)
    {
        var initialActorCount = _projectileActors.Count;
        for (var index = 0; index < initialActorCount && index < _projectileActors.Count; index++)
        {
            var actor = _projectileActors[index];
            if (actor is MilitaryProjectile projectile)
            {
                var target = _enemies.FirstOrDefault(enemy => enemy.Id == projectile.TargetId)
                    ?? projectile.Target;

                if (projectile.Profile.Kind == MilitaryProjectileKind.HomingMissile)
                {
                    projectile.TrailTick++;
                    if (projectile.TrailTick >= 4)
                    {
                        projectile.TrailTick = 0;
                        AddParticle(
                            MilitarySpriteStrip.Trail,
                            new MilitaryPoint(
                                projectile.Position.X - projectile.VelocityX * 3,
                                projectile.Position.Y - projectile.VelocityY * 3 - 6),
                            0,
                            0,
                            0.5,
                            10);
                    }
                }

                if (!projectile.Advance(target, elapsedUnits))
                {
                    if (projectile.IsExpired)
                    {
                        AddMissileExplosion(projectile.Position);
                        _projectiles.Remove(projectile);
                        _projectileActors.RemoveAt(index);
                    }

                    continue;
                }

                if (projectile.Profile.SplashRadius > 0)
                {
                    var splashDamage = projectile.Damage with
                    {
                        DirectDamage = projectile.Damage.DirectDamage * projectile.Profile.SplashDamageScale
                    };
                    ApplyAreaDamage(
                        projectile.Position,
                        projectile.Profile.SplashRadius,
                        splashDamage,
                        projectile.Owner);
                    AddMissileExplosion(projectile.Position);
                }
                else
                {
                    ApplyDamageToEnemy(target, projectile.Damage, projectile.Owner);
                }

                projectile.Expire();
                _projectiles.Remove(projectile);
                _projectileActors.RemoveAt(index);
                continue;
            }

            if (actor is MilitaryAreaEffect effect)
            {
                var pulse = effect.Advance(elapsedUnits);
                if (effect.LifeRemaining <= 0)
                {
                    _areaEffects.Remove(effect);
                    _projectileActors.RemoveAt(index);
                }

                if (pulse)
                    ApplyAreaDamage(effect.Position, effect.Radius, effect.Damage);

                AddCloudParticle(effect);
            }
        }
    }

    private void FireSupportStrike(MilitaryTower tower)
    {
        if (tower.Loading < 100)
            return;

        var spread = tower.Definition.Id == "suptower1" ? 60 : 40;
        var impact = new MilitaryPoint(
            tower.Position.X + _random.NextDouble() * spread * 2 - spread,
            tower.Position.Y + _random.NextDouble() * spread * 2 - spread);
        var statusDamage = tower.Definition.SupportDamage ?? new MilitaryDamageProfile();

        var projectile = new MilitarySupportProjectile(
            impact,
            tower.Damage * 0.5,
            statusDamage,
            tower.Definition.Id == "suptower1",
            tower.Definition.Id == "suptower2",
            tower);
        _supportProjectiles.Add(projectile);
        _renderElements.Add(projectile);
        AddSound(MilitarySound.Bio);

        tower.Loading = 0;
        tower.ShotsFired++;
        if (tower.ShotsFired >= tower.Definition.ShotLimit)
            _towers.Remove(tower);
    }

    private void AdvanceRenderElements(double elapsedUnits)
    {
        var initialElementCount = _renderElements.Count;
        for (var index = 0; index < initialElementCount && index < _renderElements.Count; index++)
        {
            var element = _renderElements[index];
            if (element is MilitaryCombatTrace trace)
            {
                if (!trace.Advance())
                {
                    _combatTraces.Remove(trace);
                    _renderElements.RemoveAt(index);
                }

                continue;
            }

            if (element is MilitaryProjectile projectile)
            {
                var target = _enemies.FirstOrDefault(enemy => enemy.Id == projectile.TargetId)
                    ?? projectile.Target;

                if (projectile.EmitsTrail
                    && projectile.Profile.Kind == MilitaryProjectileKind.BallisticShell
                    && Random.Shared.NextDouble() > 0.5)
                {
                    AddParticle(
                        MilitarySpriteStrip.Trail,
                        new MilitaryPoint(
                            projectile.Position.X,
                            projectile.Position.Y - projectile.Height),
                        0,
                        -0.1,
                        0.2,
                        10);
                }

                if (!projectile.Advance(target, elapsedUnits))
                {
                    if (projectile.IsExpired)
                    {
                        _projectiles.Remove(projectile);
                        _renderElements.RemoveAt(index);
                    }

                    continue;
                }

                if (projectile.Profile.SplashRadius > 0)
                {
                    var splashDamage = projectile.Damage with
                    {
                        DirectDamage = projectile.Damage.DirectDamage * projectile.Profile.SplashDamageScale
                    };
                    ApplyAreaDamage(
                        projectile.Position,
                        projectile.Profile.SplashRadius,
                        splashDamage,
                        projectile.Owner);
                    AddParticle(
                        MilitarySpriteStrip.Explosion,
                        projectile.Position,
                        0,
                        -0.1,
                        0.5,
                        16,
                        glow: true);
                    AddSound(MilitarySound.Explode);
                }
                else
                {
                    ApplyDamageToEnemy(target, projectile.Damage, projectile.Owner);
                }

                projectile.Expire();
                _projectiles.Remove(projectile);
                _renderElements.RemoveAt(index);
                continue;
            }

            if (element is MilitarySupportProjectile supportProjectile)
            {
                if (Random.Shared.NextDouble() > 0.5)
                {
                    AddParticle(
                        MilitarySpriteStrip.Trail,
                        new MilitaryPoint(
                            supportProjectile.Impact.X,
                            supportProjectile.Impact.Y - supportProjectile.Height),
                        0,
                        -0.1,
                        0.2,
                        10);
                }

                if (!supportProjectile.Advance(elapsedUnits))
                    continue;

                var explosionDamage = new MilitaryDamageProfile(
                    supportProjectile.Damage,
                    supportProjectile.StatusDamage.Burn,
                    supportProjectile.StatusDamage.Radiation,
                    supportProjectile.StatusDamage.Poison,
                    supportProjectile.StatusDamage.Freeze);
                ApplyAreaDamage(supportProjectile.Impact, 80, explosionDamage, supportProjectile.Owner);
                AddParticle(
                    MilitarySpriteStrip.Explosion,
                    supportProjectile.Impact,
                    0,
                    -0.1,
                    0.5,
                    16,
                    glow: true);
                AddSound(MilitarySound.Explode);

                if (supportProjectile.CreatesFireCloud)
                {
                    var effect = new MilitaryAreaEffect(
                        supportProjectile.Impact,
                        40,
                        new MilitaryDamageProfile(Burn: 100),
                        500,
                        10);
                    _areaEffects.Add(effect);
                    _projectileActors.Add(effect);
                    AddDecal(MilitarySpriteStrip.Crater, supportProjectile.Impact);
                }
                else if (supportProjectile.CreatesPoisonCloud)
                {
                    var effect = new MilitaryAreaEffect(
                        supportProjectile.Impact,
                        40,
                        new MilitaryDamageProfile(Poison: 20),
                        1000,
                        20);
                    _areaEffects.Add(effect);
                    _projectileActors.Add(effect);
                    AddDecal(MilitarySpriteStrip.Crater, supportProjectile.Impact);
                }

                _supportProjectiles.Remove(supportProjectile);
                _renderElements.RemoveAt(index);
            }
        }

        AdvanceParticles(elapsedUnits);
        ResolveDeaths();
    }

    private void AdvanceParticles(double elapsedUnits)
    {
        for (var index = _particles.Count - 1; index >= 0; index--)
        {
            if (!_particles[index].Advance(elapsedUnits))
                _particles.RemoveAt(index);
        }

        for (var index = _sparks.Count - 1; index >= 0; index--)
        {
            if (!_sparks[index].Advance())
                _sparks.RemoveAt(index);
        }
    }

    private void AddMissileExplosion(MilitaryPoint position)
    {
        AddParticle(MilitarySpriteStrip.FireExplosion, position, 0, 0, 0.5, 16, glow: true);
        AddParticle(MilitarySpriteStrip.Explosion, position, 0, -1, 0.5, 16, glow: true);
        AddParticle(
            MilitarySpriteStrip.Smoke,
            position,
            -0.5 + Random.Shared.NextDouble(),
            -Random.Shared.NextDouble(),
            0.2,
            10);
        AddDecal(MilitarySpriteStrip.Crater, position);
        AddSound(MilitarySound.Explode);
    }

    private void AddCloudParticle(MilitaryAreaEffect effect)
    {
        if (Random.Shared.NextDouble() <= 0.7)
            return;

        var isFire = effect.Damage.Burn > 0;
        AddParticle(
            isFire ? MilitarySpriteStrip.FlameShot : MilitarySpriteStrip.BioCloud,
            effect.Position,
            -0.2 + Random.Shared.NextDouble() * 0.4,
            -(Random.Shared.NextDouble() * (isFire ? 0.5 : 0.3)),
            0.1,
            10,
            glow: isFire);
    }

    private MilitaryEnemy? FindTarget(MilitaryTower tower)
    {
        MilitaryEnemy? selected = null;
        foreach (var enemy in _enemies)
        {
            if (enemy.Health <= 0
                || enemy.Position.DistanceTo(tower.Position) > tower.Range)
                continue;

            if (selected is null)
            {
                selected = enemy;
                continue;
            }

            switch (tower.Definition.TargetMode)
            {
                // The legacy enemy exposes a `traveled` counter that the runtime never
                // advances, so near and far both resolve to the first in-range enemy.
                case MilitaryTargetMode.Near:
                case MilitaryTargetMode.Far:
                    break;
                case MilitaryTargetMode.Strong:
                    if (enemy.Health > selected.Health)
                        selected = enemy;
                    break;
                case MilitaryTargetMode.Weak:
                    if (enemy.Health < selected.Health)
                        selected = enemy;
                    break;
                case MilitaryTargetMode.Heat:
                    if (enemy.CoreTemperature > selected.CoreTemperature
                        && enemy.CoreTemperature > 120)
                        selected = enemy;
                    break;
                case MilitaryTargetMode.Cold:
                    if (enemy.CoreTemperature < selected.CoreTemperature
                        && !enemy.Definition.IsMetal)
                        selected = enemy;
                    break;
            }
        }

        return selected;
    }

    private bool ApplyDamageToEnemy(
        MilitaryEnemy enemy,
        MilitaryDamageProfile damage,
        MilitaryTower? owner = null)
    {
        if (!_enemies.Contains(enemy))
            return false;

        var killed = enemy.ApplyDamage(damage);
        if (owner is not null)
        {
            owner.DamageDealt += damage.DirectDamage;
            owner.AddExperience(damage.DirectDamage);
        }

        if (!killed)
            return false;

        AddDeathEffects(enemy);
        Score += enemy.Definition.Reward * 2;
        Funds += enemy.Definition.Reward;
        if (owner is not null)
            owner.Kills++;

        enemy.MarkRemoved();
        _enemies.Remove(enemy);
        return true;
    }

    private void ApplyAreaDamage(
        MilitaryPoint position,
        double radius,
        MilitaryDamageProfile damage,
        MilitaryTower? owner = null)
    {
        var initialEnemyCount = _enemies.Count;
        for (var index = 0; index < initialEnemyCount && index < _enemies.Count; index++)
        {
            var enemy = _enemies[index];
            if (enemy.Position.DistanceTo(position) <= radius)
                ApplyDamageToEnemy(enemy, damage, owner);
        }
    }

    private void ResolveDeaths()
    {
        for (var index = _enemies.Count - 1; index >= 0; index--)
        {
            var enemy = _enemies[index];
            if (enemy.Health > 0)
                continue;

            Funds += enemy.Definition.Reward;
            enemy.MarkRemoved();
            _enemies.RemoveAt(index);
        }
    }
}