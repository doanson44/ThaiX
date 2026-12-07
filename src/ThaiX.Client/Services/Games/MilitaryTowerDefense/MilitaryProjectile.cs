namespace ThaiX.Client.Services.Games.MilitaryTowerDefense;

public enum MilitaryProjectileKind
{
    HomingMissile,
    BallisticShell,
    TrackingPoison,
    TrackingFlame
}

public sealed record MilitaryProjectileProfile(
    MilitaryProjectileKind Kind,
    double Speed,
    double CollisionRadius,
    double SplashRadius = 0,
    double SplashDamageScale = 1,
    double StartOffset = 20,
    double VerticalOffset = 0,
    double Gravity = 0.09,
    double VerticalVelocityScale = 0.018,
    double? Lifetime = null,
    MilitarySpriteStrip? Sprite = null,
    double FrameRate = 0.2,
    bool DragsTrail = false);

public sealed class MilitaryProjectile
{
    internal MilitaryProjectile(
        long id,
        MilitaryTower owner,
        MilitaryEnemy target,
        MilitaryPoint position,
        MilitaryDamageProfile damage,
        MilitaryProjectileProfile profile,
        double initialVelocityX = 0,
        double initialVelocityY = 0)
    {
        Id = id;
        Owner = owner;
        TargetId = target.Id;
        Target = target;
        Position = position;
        Damage = damage;
        Profile = profile;
        _velocityX = initialVelocityX;
        _velocityY = initialVelocityY;

        if (profile.Kind == MilitaryProjectileKind.BallisticShell)
        {
            var predictedPosition = PredictPosition(target, 40);
            var distance = predictedPosition.DistanceTo(position);
            VerticalVelocity = distance * profile.Speed * profile.VerticalVelocityScale;
        }
    }

    public long Id { get; }
    public long TargetId { get; }
    internal MilitaryEnemy Target { get; }
    public MilitaryPoint Position { get; private set; }
    public double Height { get; private set; }
    /// <summary>Zero-based frame of the projectile sprite strip.</summary>
    public int Frame { get; private set; }
    internal bool EmitsTrail => Profile.DragsTrail || Profile.Kind == MilitaryProjectileKind.HomingMissile;
    internal int TrailTick { get; set; }
    internal double VelocityX => _velocityX;
    internal double VelocityY => _velocityY;
    public MilitaryDamageProfile Damage { get; }
    public MilitaryProjectileProfile Profile { get; }
    internal MilitaryTower Owner { get; }
    internal bool IsExpired { get; private set; }

    internal bool Advance(MilitaryEnemy target, double elapsedUnits)
    {
        Position = new MilitaryPoint(
            Position.X + _velocityX * elapsedUnits,
            Position.Y + _velocityY * elapsedUnits);

        if (Profile.Sprite is { } sprite)
        {
            _frameTime += Profile.FrameRate * elapsedUnits;
            Frame = (int)Math.Floor(_frameTime);
            if (Frame >= sprite.FrameCount)
            {
                _frameTime = 0;
                Frame = 0;
            }
        }

        if (Profile.Kind == MilitaryProjectileKind.HomingMissile
            && (target.Health <= 0 || target.Position.X <= 0))
        {
            IsExpired = true;
            return false;
        }

        if (Profile.Kind == MilitaryProjectileKind.BallisticShell)
        {
            Height += VerticalVelocity * elapsedUnits;
            VerticalVelocity -= Profile.Gravity * elapsedUnits;
            if (Height < 0)
                return true;

            _elapsedUnits += elapsedUnits;
            if (Profile.Lifetime is double ballisticLifetime && _elapsedUnits > ballisticLifetime)
            {
                IsExpired = true;
                return false;
            }

            if (target.Health > 0 && VerticalVelocity >= -0.05)
                SetVelocity(PredictPosition(target, 25));

            return false;
        }

        _elapsedUnits += elapsedUnits;
        if (Profile.Lifetime is double trackingLifetime && _elapsedUnits > trackingLifetime)
        {
            IsExpired = true;
            return false;
        }

        if (target.Health > 0)
            SetVelocity(target.Position);

        const double targetCollisionRadius = 8;
        var collisionRadiusSquared = Profile.Kind == MilitaryProjectileKind.HomingMissile
            ? Profile.CollisionRadius * Profile.CollisionRadius
            : Profile.CollisionRadius * Profile.CollisionRadius
                + targetCollisionRadius * targetCollisionRadius;
        var offsetX = target.Position.X - Position.X;
        var offsetY = target.Position.Y - Position.Y;

        return offsetX * offsetX + offsetY * offsetY <= collisionRadiusSquared;
    }

    internal void Expire() => IsExpired = true;

    private static MilitaryPoint PredictPosition(MilitaryEnemy target, double lookAhead) =>
        target.PredictPosition(lookAhead);

    private void SetVelocity(MilitaryPoint targetPosition)
    {
        var deltaX = targetPosition.X - Position.X;
        var deltaY = targetPosition.Y - Position.Y;
        var distance = new MilitaryPoint(deltaX, deltaY).Length;
        if (distance <= 0)
        {
            _velocityX = 0;
            _velocityY = 0;
            return;
        }

        _velocityX = deltaX / distance * Profile.Speed;
        _velocityY = deltaY / distance * Profile.Speed;
    }

    private double VerticalVelocity { get; set; }
    private double _elapsedUnits;
    private double _frameTime;
    private double _velocityX;
    private double _velocityY;
}