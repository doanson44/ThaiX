namespace ThaiX.Client.Services.Games;

public sealed record MilitaryTowerDefenseProgressModel(
    int Credits,
    int StartingFunds,
    int[] TowerUnlocks,
    int[] LevelScores);
