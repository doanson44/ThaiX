namespace ThaiX.Client.Services.Games.MilitaryTowerDefense;

public enum MilitaryCombatTraceKind
{
    Bullet,
    Sniper,
    Shotgun,
    Lightning,
    EnergyBeam
}

public sealed class MilitaryCombatTrace(
    MilitaryPoint start,
    MilitaryPoint end,
    MilitaryCombatTraceKind kind,
    double life,
    double weight = 1)
{
    public MilitaryPoint Start { get; } = start;
    public MilitaryPoint End { get; } = end;
    public MilitaryCombatTraceKind Kind { get; } = kind;
    /// <summary>Legacy tracer line thickness multiplier.</summary>
    public double Weight { get; } = weight;
    public double LifeRemaining { get; private set; } = life;

    internal bool Advance()
    {
        LifeRemaining -= Kind == MilitaryCombatTraceKind.Lightning ? 3 : 1;
        return LifeRemaining > 0;
    }
}