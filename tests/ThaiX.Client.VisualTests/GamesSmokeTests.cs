using Microsoft.Playwright;
using Xunit;

namespace ThaiX.Client.VisualTests;

[Collection("ThaiX Playwright")]
public sealed class GamesSmokeTests
{
    private static readonly string[] GameIds =
    [
        "2048", "minesweeper", "sudoku", "memory-cards", "15-puzzle", "lights-out",
        "snake", "tetris", "flappy", "breakout", "pong", "wordle", "hangman",
        "typing-speed", "tic-tac-toe", "connect-four", "tower-defense",
        "frontline-tower-defense"
    ];

    private readonly AuthFixture _auth;

    public GamesSmokeTests(AuthFixture auth)
    {
        _auth = auth;
    }

    [Fact]
    public async Task GamesHub_ShowsEveryPublicGame_AsGuest()
    {
        var (context, page) = await _auth.CreatePageAsync(authenticated: false, 1280, 800);
        await using (context)
        {
            await _auth.GotoAsync(page, "/games", 1280, 800);
            await page.GetByRole(AriaRole.Heading, new() { Name = "Games" }).First.WaitForAsync(Visible());

            var cards = page.Locator(".game-card");
            await cards.First.WaitForAsync(Visible());
            Assert.Equal(GameIds.Length - 1, await cards.CountAsync());
            await page.GetByText("Frontline Tower Defense").WaitForAsync(new()
            {
                State = WaitForSelectorState.Hidden
            });
        }
    }

    [Fact]
    public async Task FrontlineTowerDefense_RequiresAuthentication()
    {
        var (context, page) = await _auth.CreatePageAsync(authenticated: false, 1280, 800);
        await using (context)
        {
            await _auth.GotoAsync(page, "/games/frontline-tower-defense", 1280, 800);

            await page.GetByText("Access denied", new() { Exact = true }).WaitForAsync(Visible());
            Assert.Equal(0, await page.Locator(".frontline-defense-viewport").CountAsync());
        }
    }

    [Fact]
    public async Task FrontlineTowerDefense_CanPlaceTowerOnBoard()
    {
        var (context, page) = await _auth.CreatePageAsync(authenticated: true, 1280, 800);
        await using (context)
        {
            var pageErrors = new List<string>();
            page.PageError += (_, error) => pageErrors.Add(error);
            await _auth.GotoAsync(page, "/games/frontline-tower-defense", 1280, 800);
            await page.Locator(".frontline-hotspot[aria-label='PLAY']")
                .ClickAsync();
            await page.Locator(".frontline-hotspot[aria-label='Mission 1']")
                .ClickAsync();
            await page.Locator(".frontline-board")
                .WaitForAsync(Visible());

            await page.GetByRole(
                    AriaRole.Button,
                    new() { Name = "Rifle Tower", Exact = true })
                .ClickAsync();
            await page.Locator(".frontline-board__cell--buildable")
                .First
                .ClickAsync();

            await page.Locator(".frontline-board__tower:not(.frontline-board__tower--moving)")
                .WaitForAsync(Visible());
            Assert.Equal(
                1,
                await page.Locator(".frontline-board__tower:not(.frontline-board__tower--moving)")
                    .CountAsync());

            await page.GetByRole(
                    AriaRole.Button,
                    new() { Name = "OK", Exact = true })
                .ClickAsync();
            await page.Locator("button[aria-label='Start next wave']")
                .ClickAsync();
            await page.WaitForTimeoutAsync(1500);

            Assert.Empty(pageErrors);
            Assert.True(
                await page.Locator(".frontline-board__enemy").CountAsync() > 0,
                string.Join(
                    "\n",
                    await page.Locator(".frontline-game-view").InnerTextAsync(),
                    $"state={await page.Locator(".frontline-game-view").GetAttributeAsync("data-session-state")}",
                    $"wave={await page.Locator(".frontline-game-view").GetAttributeAsync("data-wave")}",
                    $"countdown={await page.Locator(".frontline-game-view").GetAttributeAsync("data-wave-countdown")}",
                    $"enemies={await page.Locator(".frontline-board").GetAttributeAsync("data-enemy-count")}",
                    $"tick={await page.Locator(".frontline-board").GetAttributeAsync("data-simulation-tick")}"));
        }
    }

    private static readonly (int Width, int Height)[] Viewports =
    [
        (375, 812),
        (768, 1024),
        (1280, 800)
    ];

    [Theory]
    [MemberData(nameof(GameRouteData))]
    public async Task GamePlayer_LoadsCanvasAndFitsEveryViewport_AsGuest(string gameId)
    {
        // One navigation per game: every full page load re-boots the WASM app in Docker,
        // so the viewport checks resize the already loaded page instead of reloading it.
        var (context, page) = await _auth.CreatePageAsync(
            authenticated: gameId == "frontline-tower-defense", 1280, 800);
        await using (context)
        {
            var pageErrors = new List<string>();
            page.PageError += (_, error) => pageErrors.Add(error);

            await _auth.GotoAsync(page, $"/games/{gameId}", 1280, 800, networkIdleTimeoutMs: 0);
            var canvas = page.Locator(".game-canvas");
            if (gameId == "frontline-tower-defense")
            {
                await page.Locator(".frontline-stage--menu").WaitForAsync(Visible());
                await page.GetByRole(AriaRole.Button, new() { Name = "PLAY", Exact = true }).ClickAsync();
                await page.Locator(".frontline-hotspot[aria-label='Mission 1']").WaitForAsync(Visible());
                await page.Locator(".frontline-hotspot[aria-label='Mission 1']").ClickAsync();
                await page.Locator(".frontline-board").WaitForAsync(Visible());
                canvas = page.Locator(".frontline-board");
            }
            else
            {
                await canvas.WaitForAsync(Visible());
                await page.GetByText("How to play").First.WaitForAsync(Visible());
            }

            var desktopBox = await canvas.BoundingBoxAsync();
            Assert.NotNull(desktopBox);
            Assert.True(desktopBox.Width > 100, $"Game canvas for '{gameId}' did not render.");

            await canvas.FocusAsync();
            await page.Keyboard.PressAsync("ArrowLeft");
            await page.Keyboard.PressAsync("ArrowRight");
            await page.Keyboard.PressAsync("Enter");

            foreach (var (width, height) in Viewports)
            {
                await page.SetViewportSizeAsync(width, height);
                await page.WaitForTimeoutAsync(150);

                var box = await canvas.BoundingBoxAsync();
                Assert.NotNull(box);
                Assert.True(box.Width > 100, $"Game canvas for '{gameId}' is too narrow at {width}px.");
                Assert.True(box.Width <= width, $"Canvas width {box.Width}px exceeds viewport {width}px.");
                Assert.True(await page.EvaluateAsync<int>("document.documentElement.scrollWidth") <= width,
                    $"Page content exceeds viewport {width}px for '{gameId}'.");
            }

            Assert.Empty(pageErrors);
        }
    }

    public static IEnumerable<object[]> GameRouteData() =>
        GameIds.Select(gameId => new object[] { gameId });

    private static LocatorWaitForOptions Visible(float timeout = 30000) => new()
    {
        State = WaitForSelectorState.Visible,
        Timeout = timeout
    };
}
