namespace ThaiX.Client.Services.Games.MilitaryTowerDefense;

public sealed record MilitaryTowerArchetype(
    string Id,
    string Name,
    int UnlockIndex,
    int BuildCost,
    double Damage,
    double RateOfFire,
    double Range,
    MilitaryTargetMode TargetMode,
    int? WarMartUnlockCost = null,
    bool IsSupport = false,
    int ShotLimit = 0,
    MilitaryDamageProfile? DamageProfile = null,
    MilitaryDamageProfile? MetalDamageProfile = null,
    MilitaryProjectileProfile? ProjectileProfile = null,
    double DamageUpgradeScale = 1,
    double StatusUpgradeScale = 0,
    double MetalDamageUpgradeScale = 1,
    double ExperienceLimit = 500)
{
    public MilitaryTowerDefinition CreateDefinition() =>
        new(
            Id,
            BuildCost,
            Range,
            Damage,
            RateOfFire,
            TargetMode,
            IsSupport,
            Id switch
            {
                "suptower1" => new MilitaryDamageProfile(Burn: 100),
                "suptower2" => new MilitaryDamageProfile(Poison: 80),
                "suptower3" => new MilitaryDamageProfile(Burn: 20),
                _ => null
            },
            ShotLimit,
            DamageProfile,
            MetalDamageProfile,
            ProjectileProfile,
            DamageUpgradeScale,
            StatusUpgradeScale,
            MetalDamageUpgradeScale,
            ExperienceLimit);
}

public static class MilitaryTowerCatalog
{
    public static IReadOnlyList<MilitaryTowerArchetype> All { get; } =
    [
        new("tower1", "Missile Launcher", 1, 800, 80, 1, 150, MilitaryTargetMode.Heat, 8000,
            DamageProfile: new MilitaryDamageProfile(80, Burn: 50),
            ProjectileProfile: new MilitaryProjectileProfile(
                MilitaryProjectileKind.HomingMissile, 4, 6, SplashRadius: 110),
            ExperienceLimit: 2000),
        new("tower2", "Rifle Tower", 2, 50, 10, 3, 60, MilitaryTargetMode.Weak,
            DamageProfile: new MilitaryDamageProfile(10, Burn: 2),
            MetalDamageProfile: new MilitaryDamageProfile(5, Burn: 5),
            ExperienceLimit: 500),
        new("tower3", "Sniper Tower", 3, 400, 80, 2, 120, MilitaryTargetMode.Near,
            DamageProfile: new MilitaryDamageProfile(80, Burn: 2),
            MetalDamageProfile: new MilitaryDamageProfile(40, Burn: 5),
            ExperienceLimit: 1000),
        new("tower4", "Electro Tower", 4, 250, 50, 3, 60, MilitaryTargetMode.Near,
            DamageProfile: new MilitaryDamageProfile(50),
            MetalDamageProfile: new MilitaryDamageProfile(50),
            DamageUpgradeScale: 0.6,
            MetalDamageUpgradeScale: 1,
            ExperienceLimit: 1200),
        new("tower5", "Shotgun Tower", 5, 150, 35, 2, 70, MilitaryTargetMode.Strong, 2000,
            DamageProfile: new MilitaryDamageProfile(35, Burn: 10),
            MetalDamageProfile: new MilitaryDamageProfile(17.5, Burn: 20),
            ExperienceLimit: 800),
        new("tower6", "Particle Beam Cannon", 6, 600, 150, 1, 100, MilitaryTargetMode.Strong, 7000,
            DamageProfile: new MilitaryDamageProfile(150, Burn: 40),
            ExperienceLimit: 1500),
        new("tower7", "Bio Mortar", 7, 950, 40, 1, 170, MilitaryTargetMode.Strong, 10000,
            DamageProfile: new MilitaryDamageProfile(40, Poison: 30),
            ProjectileProfile: new MilitaryProjectileProfile(
                MilitaryProjectileKind.BallisticShell, 1.6, 6, SplashRadius: 80,
                SplashDamageScale: 0.5, StartOffset: 12, VerticalOffset: -8, Lifetime: 500,
                Sprite: MilitarySpriteStrip.Shell, DragsTrail: true),
            DamageUpgradeScale: 0,
            MetalDamageUpgradeScale: 0,
            ExperienceLimit: 2500),
        new("tower8", "Bio Cannon", 8, 300, 12, 3, 85, MilitaryTargetMode.Cold, 6000,
            DamageProfile: new MilitaryDamageProfile(12, Poison: 60),
            ProjectileProfile: new MilitaryProjectileProfile(
                MilitaryProjectileKind.TrackingPoison, 3, 6, StartOffset: 20, VerticalOffset: -8, Lifetime: 500,
                Sprite: MilitarySpriteStrip.BioShot),
            DamageUpgradeScale: 0,
            StatusUpgradeScale: 0,
            MetalDamageUpgradeScale: 0,
            ExperienceLimit: 800),
        new("tower9", "Flame Thrower", 9, 250, 2, 12, 55, MilitaryTargetMode.Near, 5000,
            DamageProfile: new MilitaryDamageProfile(2, Burn: 30),
            ProjectileProfile: new MilitaryProjectileProfile(
                MilitaryProjectileKind.TrackingFlame, 1.5, 6, StartOffset: 20, VerticalOffset: -8, Lifetime: 50,
                Sprite: MilitarySpriteStrip.FlameShot),
            DamageUpgradeScale: 0,
            StatusUpgradeScale: 0,
            MetalDamageUpgradeScale: 0,
            ExperienceLimit: 500),
        new("tower10", "Mounted Machine Gun", 10, 500, 25, 7, 90, MilitaryTargetMode.Near, 4000,
            DamageProfile: new MilitaryDamageProfile(25, Burn: 2),
            MetalDamageProfile: new MilitaryDamageProfile(12.5, Burn: 5),
            ExperienceLimit: 1500),
        new("tower11", "Plasma Cannon", 11, 1000, 40, 1, 160, MilitaryTargetMode.Heat, 9000,
            DamageProfile: new MilitaryDamageProfile(40, Radiation: 20),
            ProjectileProfile: new MilitaryProjectileProfile(
                MilitaryProjectileKind.BallisticShell, 1.6, 6, SplashRadius: 80,
                SplashDamageScale: 0.5, StartOffset: 12, VerticalOffset: -8, Lifetime: 500,
                Sprite: MilitarySpriteStrip.PlasmaShell),
            DamageUpgradeScale: 0,
            MetalDamageUpgradeScale: 0,
            ExperienceLimit: 2500),
        new("suptower1", "Napalm Support Strike", 15, 0, 100, 3, 80, MilitaryTargetMode.Near, 6000, true, 6),
        new("suptower2", "Bio-Chemical Support Strike", 14, 0, 50, 3, 60, MilitaryTargetMode.Near, 12000, true, 3),
        new("suptower3", "Support Strike", 13, 0, 50, 8, 60, MilitaryTargetMode.Near, IsSupport: true, ShotLimit: 8)
    ];

    public static IReadOnlyList<MilitaryTowerArchetype> Standard { get; } =
        All.Where(tower => !tower.IsSupport).ToArray();

    public static IReadOnlyList<MilitaryTowerArchetype> Support { get; } =
        All.Where(tower => tower.IsSupport).ToArray();

    public static MilitaryTowerArchetype? Find(string id) =>
        All.FirstOrDefault(tower => string.Equals(tower.Id, id, StringComparison.Ordinal));
}