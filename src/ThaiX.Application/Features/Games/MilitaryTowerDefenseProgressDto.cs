namespace ThaiX.Application.Features.Games;

public sealed record MilitaryTowerDefenseProgressDto(
    int Credits,
    int StartingFunds,
    int[] TowerUnlocks,
    int[] LevelScores)
{
    public const int TowerSlotCount = 20;
    public const int LevelSlotCount = 40;
}
