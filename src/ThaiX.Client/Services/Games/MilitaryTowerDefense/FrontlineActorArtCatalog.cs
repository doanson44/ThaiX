namespace ThaiX.Client.Services.Games.FrontlineTowerDefense;

public readonly record struct FrontlineActorArt(string Path, double Width, double Height);

public static class FrontlineActorArtCatalog
{
    private const string AssetRoot = "/images/games/tower-defense/";

    private static readonly IReadOnlyDictionary<string, FrontlineActorArt> TowerArt =
        new Dictionary<string, FrontlineActorArt>(StringComparer.Ordinal)
        {
            ["tower1"] = Art("tower-rocket.png", 48),
            ["tower2"] = Art("tower-gunner.png", 48),
            ["tower3"] = Art("tower-sniper.png", 48),
            ["tower4"] = Art("tower-tesla.png", 42),
            ["tower5"] = Art("tower-gunner.png", 48),
            ["tower6"] = Art("tower-particlebeam.png", 50),
            ["tower7"] = Art("tower-rocket.png", 48),
            ["tower8"] = Art("tower-poweramplifier.png", 46),
            ["tower9"] = Art("tower-flamethrower.png", 42),
            ["tower10"] = Art("tower-gunner.png", 48),
            ["tower11"] = Art("tower-plasmacannon.png", 50),
            ["suptower1"] = Art("tower-poweramplifier.png", 44),
            ["suptower2"] = Art("tower-slowfield.png", 46),
            ["suptower3"] = Art("tower-radar.png", 44)
        };

    private static readonly IReadOnlyDictionary<string, FrontlineActorArt> EnemyArt =
        new Dictionary<string, FrontlineActorArt>(StringComparer.Ordinal)
        {
            ["enemy1"] = Art("enemy-soldier.png", 30),
            ["enemy2"] = Art("enemy-soldier.png", 32),
            ["enemy3"] = Art("enemy-armored.png", 34),
            ["enemy4"] = Art("enemy-soldier.png", 32),
            ["enemy5"] = Art("enemy-armored.png", 36),
            ["bot_1"] = Art("enemy-boss.png", 48),
            ["Jeep1"] = Art("enemy-jeep.png", 40),
            ["Jeep2"] = Art("enemy-helicopter.png", 44),
            ["Jeep3"] = Art("enemy-jeep.png", 42),
            ["Jeep4"] = Art("enemy-jeep.png", 44),
            ["Tank1"] = Art("enemy-tank.png", 48),
            ["Tank2"] = Art("enemy-tank.png", 46),
            ["Tank3"] = Art("enemy-tank.png", 50)
        };

    public static FrontlineActorArt ForTower(string towerId) =>
        TowerArt.TryGetValue(towerId, out var art)
            ? art
            : throw new ArgumentException($"No Frontline art is registered for tower '{towerId}'.", nameof(towerId));

    public static FrontlineActorArt ForEnemy(string enemyId) =>
        EnemyArt.TryGetValue(enemyId, out var art)
            ? art
            : throw new ArgumentException($"No Frontline art is registered for enemy '{enemyId}'.", nameof(enemyId));

    private static FrontlineActorArt Art(string fileName, double size) =>
        new(AssetRoot + fileName, size, size);
}
