using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using ThaiX.Client.Services.Api;
using ThaiX.Client.Services.Games;
using ThaiX.Client.Services.Http.Demo;

namespace ThaiX.Client.Services.Games.MilitaryTowerDefense;

public sealed class MilitaryPlayerProgressStore(
    IJSRuntime jsRuntime,
    ILogger<MilitaryPlayerProgressStore> logger,
    IGameProgressClient gameProgressClient,
    AuthenticationStateProvider authenticationStateProvider,
    ApiConnectivityState connectivityState)
{
    public const string LegacyStorageKey = "fd2:so:FD-2-32-317";

    public async ValueTask<MilitaryPlayerProgress> LoadAsync(
        CancellationToken cancellationToken = default)
    {
        var localProgress = await LoadLocalAsync(cancellationToken);

        if (!await IsAccountSyncEnabledAsync())
            return localProgress;

        try
        {
            var accountProgress = await gameProgressClient.GetMilitaryTowerDefenseProgressAsync(cancellationToken);
            if (accountProgress is null)
            {
                await gameProgressClient.SaveMilitaryTowerDefenseProgressAsync(
                    ToAccountModel(localProgress), cancellationToken);
                return localProgress;
            }

            var restoredProgress = MilitaryPlayerProgress.Load(new MilitaryLegacySaveData(
                true,
                accountProgress.Credits,
                accountProgress.StartingFunds,
                accountProgress.TowerUnlocks,
                accountProgress.LevelScores));

            await SaveLocalAsync(restoredProgress, cancellationToken);
            return restoredProgress;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Unable to synchronize Military progress from the user account.");
            return localProgress;
        }
    }

    public async ValueTask<bool> SaveAsync(
        MilitaryPlayerProgress progress,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(progress);

        if (!await SaveLocalAsync(progress, cancellationToken))
            return false;

        if (!await IsAccountSyncEnabledAsync())
            return true;

        try
        {
            await gameProgressClient.SaveMilitaryTowerDefenseProgressAsync(
                ToAccountModel(progress), cancellationToken);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Unable to synchronize Military progress to the user account.");
            return false;
        }
    }

    private async ValueTask<bool> IsAccountSyncEnabledAsync()
    {
        if (connectivityState.IsDemoMode)
            return false;

        var authenticationState = await authenticationStateProvider.GetAuthenticationStateAsync();
        return authenticationState.User.Identity?.IsAuthenticated == true;
    }

    private async ValueTask<MilitaryPlayerProgress> LoadLocalAsync(CancellationToken cancellationToken)
    {
        string? json;
        try
        {
            json = await jsRuntime.InvokeAsync<string?>(
                "localStorage.getItem",
                cancellationToken,
                LegacyStorageKey);
        }
        catch (JSException exception)
        {
            logger.LogWarning(exception, "Unable to read Military progress from browser storage.");
            return MilitaryPlayerProgress.CreateNew();
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            var newProgress = MilitaryPlayerProgress.CreateNew();
            await SaveLocalAsync(newProgress, cancellationToken);
            return newProgress;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || GetInt(root, "bPlayed") != 1)
            {
                var newProgress = MilitaryPlayerProgress.CreateNew();
                await SaveLocalAsync(newProgress, cancellationToken);
                return newProgress;
            }

            var towerUnlocks = Enumerable.Range(0, MilitaryPlayerProgress.TowerSlotCount)
                .Select(index => GetInt(root, $"Tower{index}"))
                .ToArray();
            var levelScores = Enumerable.Range(0, MilitaryPlayerProgress.LevelSlotCount)
                .Select(index => GetInt(root, $"Level{index}"))
                .ToArray();

            try
            {
                return MilitaryPlayerProgress.Load(new MilitaryLegacySaveData(
                    true,
                    GetInt(root, "credits"),
                    GetInt(root, "stFunds"),
                    towerUnlocks,
                    levelScores));
            }
            catch (ArgumentException exception)
            {
                logger.LogWarning(exception, "Military progress data is invalid; starting a new profile.");
                var newProgress = MilitaryPlayerProgress.CreateNew();
                await SaveLocalAsync(newProgress, cancellationToken);
                return newProgress;
            }
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Military progress JSON is invalid; starting a new profile.");
            var newProgress = MilitaryPlayerProgress.CreateNew();
            await SaveLocalAsync(newProgress, cancellationToken);
            return newProgress;
        }
    }

    private async ValueTask<bool> SaveLocalAsync(
        MilitaryPlayerProgress progress,
        CancellationToken cancellationToken)
    {
        try
        {
            var existingJson = await jsRuntime.InvokeAsync<string?>(
                "localStorage.getItem",
                cancellationToken,
                LegacyStorageKey);
            var root = ParseObject(existingJson);
            var save = progress.ToLegacySaveData();

            root["bPlayed"] = 1;
            root["credits"] = save.Credits;
            root["stFunds"] = save.StartingFunds;

            for (var index = 0; index < MilitaryPlayerProgress.TowerSlotCount; index++)
                root[$"Tower{index}"] = save.TowerUnlocks[index];

            for (var index = 0; index < MilitaryPlayerProgress.LevelSlotCount; index++)
                root[$"Level{index}"] = save.LevelScores[index];

            await jsRuntime.InvokeVoidAsync(
                "localStorage.setItem",
                cancellationToken,
                LegacyStorageKey,
                root.ToJsonString());

            return true;
        }
        catch (JSException exception)
        {
            logger.LogWarning(exception, "Unable to save Military progress to browser storage.");
            return false;
        }
    }

    private static MilitaryTowerDefenseProgressModel ToAccountModel(MilitaryPlayerProgress progress) =>
        new(
            progress.Credits,
            progress.StartingFunds,
            progress.TowerUnlocks.ToArray(),
            progress.LevelScores.ToArray());

    private static JsonObject ParseObject(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new JsonObject();

        try
        {
            return JsonNode.Parse(json) as JsonObject ?? new JsonObject();
        }
        catch (JsonException)
        {
            return new JsonObject();
        }
    }

    private static int GetInt(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out var value))
            return 0;

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
            return number;

        if (value.ValueKind == JsonValueKind.String
            && int.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
            return number;

        return 0;
    }
}