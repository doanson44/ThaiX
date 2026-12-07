using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using ThaiX.Application.Common.Interfaces;
using ThaiX.Application.Common.Models;
using ThaiX.Application.Features.Games;
using ThaiX.Presentation.IntegrationTests.Infrastructure;
using ThaiX.Presentation.Models;
using Xunit;

namespace ThaiX.Presentation.IntegrationTests.Endpoints;

[Collection(IntegrationTestCollection.Name)]
public sealed class GameEndpointsTests : IntegrationTestBase
{
    public GameEndpointsTests(ThaiXWebApplicationFactory factory) : base(factory) { }

    #region POST /api/games/scores
    [Fact]
    public async Task SubmitScore_ShouldReturnLeaderboardRank_WhenGuestScoreValid()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;
        var sessionResponse = await Client.PostAsync("/api/games/guest-session", content: null);
        var sessionEnvelope = await sessionResponse.Content.ReadFromJsonAsync<ApiResponse<GuestIdentityToken>>(JsonOptions);
        var request = new
        {
            GameId = "2048",
            RunId = Guid.NewGuid(),
            Score = 2048,
            DurationSeconds = 120,
            Mode = (string?)null,
            GuestPlayerId = sessionEnvelope!.Data!.PlayerId.ToString("D"),
            GuestToken = sessionEnvelope.Data.Token,
            GuestPlayerName = "Test Guest"
        };

        // Act
        var submit = await Client.PostAsJsonAsync("/api/games/scores", request);
        var submitEnvelope = await submit.Content.ReadFromJsonAsync<ApiResponse<SubmitGameScoreResultDto>>(JsonOptions);
        var leaderboard = await Client.GetAsync("/api/games/leaderboards/2048");

        // Assert
        submit.StatusCode.Should().Be(HttpStatusCode.OK);
        submitEnvelope!.Data!.Rank.Should().BeGreaterThan(0);
        leaderboard.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SubmitScore_ShouldNotCountTheSameRunTwice_WhenRequestIsRetried()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;
        var sessionResponse = await Client.PostAsync("/api/games/guest-session", content: null);
        var session = await sessionResponse.Content.ReadFromJsonAsync<ApiResponse<GuestIdentityToken>>(JsonOptions);
        var runId = Guid.NewGuid();
        var request = new
        {
            GameId = "2048",
            RunId = runId,
            Score = 2048,
            DurationSeconds = 90,
            Mode = (string?)null,
            GuestPlayerId = session!.Data!.PlayerId.ToString("D"),
            GuestToken = session.Data.Token,
            GuestPlayerName = "Idempotent Guest"
        };

        // Act
        var firstResponse = await Client.PostAsJsonAsync("/api/games/scores", request);
        var retryResponse = await Client.PostAsJsonAsync("/api/games/scores", request);
        var leaderboardResponse = await Client.GetAsync("/api/games/leaderboards/2048");
        var leaderboard = await leaderboardResponse.Content.ReadFromJsonAsync<ApiResponse<GameLeaderboardDto>>(JsonOptions);

        // Assert
        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        retryResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        leaderboard!.Data!.Entries.Should().Contain(entry =>
            entry.PlayerName == "Idempotent Guest" && entry.GamesPlayed == 1);
    }

    [Fact]
    public async Task SubmitScore_ShouldReturnUnauthorized_WhenGuestTokenIsInvalid()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;
        var sessionResponse = await Client.PostAsync("/api/games/guest-session", content: null);
        var session = await sessionResponse.Content.ReadFromJsonAsync<ApiResponse<GuestIdentityToken>>(JsonOptions);
        var request = new
        {
            GameId = "2048",
            RunId = Guid.NewGuid(),
            Score = 100,
            DurationSeconds = 20,
            Mode = (string?)null,
            GuestPlayerId = session!.Data!.PlayerId.ToString("D"),
            GuestToken = $"{session.Data.Token}invalid",
            GuestPlayerName = "Test Guest"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/games/scores", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SubmitScore_ShouldPreserveBothEntries_WhenGuestSubmissionsAreConcurrent()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;
        var firstSessionResponse = await Client.PostAsync("/api/games/guest-session", content: null);
        var secondSessionResponse = await Client.PostAsync("/api/games/guest-session", content: null);
        var firstSession = await firstSessionResponse.Content.ReadFromJsonAsync<ApiResponse<GuestIdentityToken>>(JsonOptions);
        var secondSession = await secondSessionResponse.Content.ReadFromJsonAsync<ApiResponse<GuestIdentityToken>>(JsonOptions);
        var firstRequest = new
        {
            GameId = "2048",
            RunId = Guid.NewGuid(),
            Score = 2048,
            DurationSeconds = 60,
            Mode = (string?)null,
            GuestPlayerId = firstSession!.Data!.PlayerId.ToString("D"),
            GuestToken = firstSession.Data.Token,
            GuestPlayerName = "Concurrent One"
        };
        var secondRequest = new
        {
            GameId = "2048",
            RunId = Guid.NewGuid(),
            Score = 4096,
            DurationSeconds = 55,
            Mode = (string?)null,
            GuestPlayerId = secondSession!.Data!.PlayerId.ToString("D"),
            GuestToken = secondSession.Data.Token,
            GuestPlayerName = "Concurrent Two"
        };

        // Act
        var responses = await Task.WhenAll(
            Client.PostAsJsonAsync("/api/games/scores", firstRequest),
            Client.PostAsJsonAsync("/api/games/scores", secondRequest));
        var leaderboardResponse = await Client.GetAsync("/api/games/leaderboards/2048");
        var leaderboard = await leaderboardResponse.Content.ReadFromJsonAsync<ApiResponse<GameLeaderboardDto>>(JsonOptions);

        // Assert
        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.OK);
        leaderboard!.Data!.Entries.Should().Contain(entry => entry.PlayerName == "Concurrent One");
        leaderboard.Data.Entries.Should().Contain(entry => entry.PlayerName == "Concurrent Two");
    }

    [Fact]
    public async Task SubmitScore_ShouldUseAuthenticatedAccountName_WhenSignedIn()
    {
        // Arrange
        var email = $"games-user-{Guid.NewGuid():N}@thaix.test";
        var userId = await CreateTestUserAsync(email);
        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
            var profile = await dbContext.UserProfiles
                .FirstOrDefaultAsync(item => item.UserId == userId);
            if (profile is null)
            {
                dbContext.UserProfiles.Add(new UserProfile
                {
                    UserId = userId,
                    ContactId = Guid.NewGuid(),
                    FullName = "Games O'Player",
                    UpdatedAt = DateTime.UtcNow
                });
            }
            else
            {
                profile.FullName = "Games O'Player";
            }

            await dbContext.SaveChangesAsync();
        }
        await AuthenticateAsync(email, "Test@Pass123");
        var request = new
        {
            GameId = "snake",
            RunId = Guid.NewGuid(),
            Score = 10,
            DurationSeconds = 30,
            Mode = (string?)null,
            GuestPlayerId = (string?)null,
            GuestToken = (string?)null,
            GuestPlayerName = (string?)null
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/games/scores", request);
        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<SubmitGameScoreResultDto>>(JsonOptions);
        var leaderboardResponse = await Client.GetAsync("/api/games/leaderboards/snake");
        var leaderboard = await leaderboardResponse.Content.ReadFromJsonAsync<ApiResponse<GameLeaderboardDto>>(JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        envelope!.Data!.Rank.Should().BeGreaterThan(0);
        leaderboard!.Data!.Entries.Should().Contain(entry => entry.PlayerName == "Games O'Player");
    }

    [Fact]
    public async Task SubmitScore_ShouldUseAccountName_WhenProfileIsMissing()
    {
        // Arrange
        var email = $"leaderboard-player-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(email);
        await AuthenticateAsync(email);
        var request = new
        {
            GameId = "2048",
            RunId = Guid.NewGuid(),
            Score = 128,
            DurationSeconds = 30,
            Mode = (string?)null,
            GuestPlayerId = (string?)null,
            GuestToken = (string?)null,
            GuestPlayerName = (string?)null
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/games/scores", request);
        var leaderboardResponse = await Client.GetAsync("/api/games/leaderboards/2048");
        var leaderboard = await leaderboardResponse.Content.ReadFromJsonAsync<ApiResponse<GameLeaderboardDto>>(JsonOptions);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        leaderboard!.Data!.Entries.Should().Contain(entry =>
            entry.PlayerName == email.Split('@')[0]);
    }

    [Fact]
    public async Task SubmitScore_ShouldReturnBadRequest_WhenScoreIsInvalidForGame()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;
        var sessionResponse = await Client.PostAsync("/api/games/guest-session", content: null);
        var session = await sessionResponse.Content.ReadFromJsonAsync<ApiResponse<GuestIdentityToken>>(JsonOptions);
        var request = new
        {
            GameId = "snake",
            RunId = Guid.NewGuid(),
            Score = 11,
            DurationSeconds = 10,
            Mode = (string?)null,
            GuestPlayerId = session!.Data!.PlayerId.ToString("D"),
            GuestToken = session.Data.Token,
            GuestPlayerName = "Invalid Score Guest"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/games/scores", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SubmitScore_ShouldReturnBadRequest_WhenGameIdUnsupported()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;
        var sessionResponse = await Client.PostAsync("/api/games/guest-session", content: null);
        var sessionEnvelope = await sessionResponse.Content.ReadFromJsonAsync<ApiResponse<GuestIdentityToken>>(JsonOptions);
        var request = new
        {
            GameId = "unknown-game",
            RunId = Guid.NewGuid(),
            Score = 10,
            DurationSeconds = 10,
            Mode = (string?)null,
            GuestPlayerId = sessionEnvelope!.Data!.PlayerId.ToString("D"),
            GuestToken = sessionEnvelope.Data.Token,
            GuestPlayerName = "Test Guest"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/games/scores", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetTowerDefenseProgress_ShouldReturnUnauthorized_WhenUserIsAnonymous()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;

        // Act
        var getResponse = await Client.GetAsync("/api/games/tower-defense/progress");
        var saveResponse = await Client.PutAsJsonAsync(
            "/api/games/tower-defense/progress",
            new
            {
                Credits = 500,
                BonusStartingGold = 200,
                ClearedMissions = new[] { "jungle" },
                UnlockedTowers = new[] { "Radar" },
                BonusMissions = Array.Empty<string>()
            });

        // Assert
        getResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        saveResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SaveTowerDefenseProgress_ShouldPersistAllAccountState_WhenUserIsAuthenticated()
    {
        // Arrange
        var email = $"tower-defense-progress-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(email);
        await AuthenticateAsync(email);
        var progress = new
        {
            Credits = 1_250,
            BonusStartingGold = 400,
            ClearedMissions = new[] { "jungle", "switchback" },
            UnlockedTowers = new[] { "Radar", "PowerAmplifier" },
            BonusMissions = new[] { "bonus-sniper" }
        };

        // Act
        var saveResponse = await Client.PutAsJsonAsync("/api/games/tower-defense/progress", progress);
        var getResponse = await Client.GetAsync("/api/games/tower-defense/progress");
        var envelope = await ReadResponseAsync<TowerDefenseProgressDto>(getResponse);

        // Assert
        saveResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        envelope.Data.Should().NotBeNull();
        envelope.Data!.Credits.Should().Be(progress.Credits);
        envelope.Data.BonusStartingGold.Should().Be(progress.BonusStartingGold);
        envelope.Data.ClearedMissions.Should().BeEquivalentTo(progress.ClearedMissions);
        envelope.Data.UnlockedTowers.Should().BeEquivalentTo(progress.UnlockedTowers);
        envelope.Data.BonusMissions.Should().BeEquivalentTo(progress.BonusMissions);
    }

    [Fact]
    public async Task SaveTowerDefenseProgress_ShouldReturnBadRequest_WhenCreditsAreNegative()
    {
        // Arrange
        var email = $"tower-defense-progress-invalid-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(email);
        await AuthenticateAsync(email);

        // Act
        var response = await Client.PutAsJsonAsync(
            "/api/games/tower-defense/progress",
            new
            {
                Credits = -1,
                BonusStartingGold = 0,
                ClearedMissions = Array.Empty<string>(),
                UnlockedTowers = Array.Empty<string>(),
                BonusMissions = Array.Empty<string>()
            });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetTowerDefenseProgress_ShouldNotExposeAnotherUsersProgress_WhenUserChanges()
    {
        // Arrange
        var firstEmail = $"tower-defense-progress-first-{Guid.NewGuid():N}@thaix.test";
        var secondEmail = $"tower-defense-progress-second-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(firstEmail);
        await CreateTestUserAsync(secondEmail);
        await AuthenticateAsync(firstEmail);
        var saveResponse = await Client.PutAsJsonAsync(
            "/api/games/tower-defense/progress",
            new
            {
                Credits = 900,
                BonusStartingGold = 200,
                ClearedMissions = new[] { "jungle" },
                UnlockedTowers = new[] { "Radar" },
                BonusMissions = Array.Empty<string>()
            });
        saveResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act
        await AuthenticateAsync(secondEmail);
        var getResponse = await Client.GetAsync("/api/games/tower-defense/progress");
        var envelope = await ReadResponseAsync<TowerDefenseProgressDto?>(getResponse);

        // Assert
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        envelope.Data.Should().BeNull();
    }

    [Fact]
    public async Task GetTowerDefenseGold_ShouldReturnUnauthorized_WhenUserIsAnonymous()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;

        // Act
        var response = await Client.GetAsync("/api/games/tower-defense/gold");
        var saveResponse = await Client.PutAsJsonAsync(
            "/api/games/tower-defense/gold",
            new { Gold = 500 });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        saveResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SaveTowerDefenseGold_ShouldPersistBalance_WhenUserIsAuthenticated()
    {
        // Arrange
        var email = $"tower-defense-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(email);
        await AuthenticateAsync(email);
        const int gold = 1_250;

        // Act
        var saveResponse = await Client.PutAsJsonAsync(
            "/api/games/tower-defense/gold",
            new { Gold = gold });
        var getResponse = await Client.GetAsync("/api/games/tower-defense/gold");
        var envelope = await ReadResponseAsync<int?>(getResponse);

        // Assert
        saveResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        envelope.Data.Should().Be(gold);
    }

    [Fact]
    public async Task GetTowerDefenseGold_ShouldNotExposeAnotherUsersBalance_WhenUserChanges()
    {
        // Arrange
        var firstEmail = $"tower-defense-first-{Guid.NewGuid():N}@thaix.test";
        var secondEmail = $"tower-defense-second-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(firstEmail);
        await CreateTestUserAsync(secondEmail);
        await AuthenticateAsync(firstEmail);
        var saveResponse = await Client.PutAsJsonAsync(
            "/api/games/tower-defense/gold",
            new { Gold = 900 });
        saveResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act
        await AuthenticateAsync(secondEmail);
        var getResponse = await Client.GetAsync("/api/games/tower-defense/gold");
        var envelope = await ReadResponseAsync<int?>(getResponse);

        // Assert
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        envelope.Data.Should().BeNull();
    }

    [Fact]
    public async Task SaveTowerDefenseGold_ShouldReturnBadRequest_WhenGoldIsNegative()
    {
        // Arrange
        var email = $"tower-defense-invalid-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(email);
        await AuthenticateAsync(email);

        // Act
        var response = await Client.PutAsJsonAsync(
            "/api/games/tower-defense/gold",
            new { Gold = -1 });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
    [Fact]
    public async Task GetMilitaryTowerDefenseProgress_ShouldReturnUnauthorized_WhenUserIsAnonymous()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;

        // Act
        var getResponse = await Client.GetAsync("/api/games/military-tower-defense/progress");
        var saveResponse = await Client.PutAsJsonAsync(
            "/api/games/military-tower-defense/progress",
            new
            {
                Credits = 900,
                StartingFunds = 700,
                TowerUnlocks = new int[20],
                LevelScores = new int[40]
            });

        // Assert
        getResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        saveResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SaveMilitaryTowerDefenseProgress_ShouldPersistAccountState_WhenUserIsAuthenticated()
    {
        // Arrange
        var email = $"military-progress-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(email);
        await AuthenticateAsync(email);
        var towerUnlocks = new int[20];
        towerUnlocks[8] = 1;
        var levelScores = new int[40];
        levelScores[0] = 1;
        levelScores[4] = 725;
        var progress = new
        {
            Credits = 2_500,
            StartingFunds = 900,
            TowerUnlocks = towerUnlocks,
            LevelScores = levelScores
        };

        // Act
        var saveResponse = await Client.PutAsJsonAsync(
            "/api/games/military-tower-defense/progress", progress);
        var getResponse = await Client.GetAsync("/api/games/military-tower-defense/progress");
        var envelope = await ReadResponseAsync<MilitaryTowerDefenseProgressDto?>(getResponse);

        // Assert
        saveResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        envelope.Data.Should().NotBeNull();
        envelope.Data!.Credits.Should().Be(progress.Credits);
        envelope.Data.StartingFunds.Should().Be(progress.StartingFunds);
        envelope.Data.TowerUnlocks.Should().BeEquivalentTo(progress.TowerUnlocks);
        envelope.Data.LevelScores.Should().BeEquivalentTo(progress.LevelScores);
    }

    [Fact]
    public async Task GetMilitaryTowerDefenseProgress_ShouldNotExposeAnotherUsersProgress_WhenUserChanges()
    {
        // Arrange
        var firstEmail = $"military-progress-first-{Guid.NewGuid():N}@thaix.test";
        var secondEmail = $"military-progress-second-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(firstEmail);
        await CreateTestUserAsync(secondEmail);
        await AuthenticateAsync(firstEmail);
        var saveResponse = await Client.PutAsJsonAsync(
            "/api/games/military-tower-defense/progress",
            new
            {
                Credits = 1_200,
                StartingFunds = 650,
                TowerUnlocks = new int[20],
                LevelScores = new int[40]
            });
        saveResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act
        await AuthenticateAsync(secondEmail);
        var getResponse = await Client.GetAsync("/api/games/military-tower-defense/progress");
        var envelope = await ReadResponseAsync<MilitaryTowerDefenseProgressDto?>(getResponse);

        // Assert
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        envelope.Data.Should().BeNull();
    }

    [Fact]
    public async Task SaveMilitaryTowerDefenseProgress_ShouldReturnBadRequest_WhenProgressIsInvalid()
    {
        // Arrange
        var email = $"military-progress-invalid-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(email);
        await AuthenticateAsync(email);

        // Act
        var response = await Client.PutAsJsonAsync(
            "/api/games/military-tower-defense/progress",
            new
            {
                Credits = -1,
                StartingFunds = 0,
                TowerUnlocks = new int[20],
                LevelScores = new int[40]
            });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion
}
