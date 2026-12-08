namespace MathFirst.Core.Tests.CyberDefense;

using System.Text.RegularExpressions;
using MathFirst.Application;
using MathFirst.Application.Copy;
using MenuFixture = Issue125GameMenuTests.MenuFixture;

public sealed class Issue146GameHubTests : IDisposable
{
    private readonly Issue125GameMenuTests _suite = new();

    public void Dispose() => _suite.Dispose();

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 30)]
    public async Task HubCannotBeOpenedWithoutCyberDefenseAndDiscovery(bool calmMode, int level)
    {
        await using var f = await MenuFixture.CreateAsync(_suite, new(PlayerLevel: level, CyberDefense: !calmMode));
        await f.StartAsync();
        Assert.Single(Regex.Matches(MenuFixture.Header(await f.HtmlAsync()), "<button"));

        await f.InvokeAsync("OpenGameHub");
        Assert.Equal(PracticeGateState.Running, f.Session.PracticeGate);
        Assert.True(f.Session.IsTimingActive);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UpgradeTerminalReturnsToItsPausedOrigin_WithoutChangingPractice(bool fromHub)
    {
        await using var f = await MenuFixture.CreateAsync(_suite, new(PlayerLevel: 2));
        await f.StartAsync();
        f.Clock.Advance(700);
        var fact = f.Session.FactInstanceRevision;
        var activation = f.Session.PracticeGateActivationRevision;
        var progression = await f.Store.GetProgressionAsync();
        var menu = fromHub ? "OpenGameHub" : "OpenGameMenu";
        var otherMenu = fromHub ? "OpenGameMenu" : "OpenGameHub";

        await f.Dispatch(() => f.Invoke(menu));
        Assert.Equal(PracticeGateState.ManualPause, f.Session.PracticeGate);
        Assert.False(f.Session.IsTimingActive);
        Assert.Equal(activation + 1, f.Session.PracticeGateActivationRevision);
        await f.InvokeAsync(menu);
        await f.InvokeAsync(otherMenu);
        AssertOrigin(await f.RenderedHtmlAsync(), fromHub);

        var pause = (PracticeGatePresentationIdentity)f.Property("CurrentPracticeGateIdentity")!;
        var menuRevision = f.Field<long>("_terminalOpeningRevision");
        await f.InvokeAsync("OpenUpgradeFromPausedMenuAsync", pause, menuRevision);
        var opening = f.Field<long>("_terminalOpeningRevision");
        await f.InvokeAsync("OpenUpgradeFromPausedMenuAsync", pause, menuRevision);
        Assert.Equal(opening, f.Field<long>("_terminalOpeningRevision"));
        Assert.Single(Regex.Matches(await f.RenderedHtmlAsync(), "upgrade-terminal-dialog"));
        await f.InvokeAsync("ContinuePracticeGate", pause, menuRevision);
        await f.PressKeyAsync("Enter");
        Assert.True(await f.PressBackAsync());
        await f.PressKeyAsync("Escape");
        await f.Dispatch(() => f.Session.SetAppForeground(false));
        f.Clock.Advance(20_000);
        await f.Dispatch(() => f.Session.SetAppForeground(true));
        await f.InvokeAsync("CloseUpgradeTerminalForOpeningAsync", opening);
        await f.InvokeAsync("CloseUpgradeTerminalForOpeningAsync", opening);
        await f.InvokeAsync("OpenUpgradeFromPausedMenuAsync", pause, menuRevision);
        await f.InvokeAsync("ContinuePracticeGate", pause, menuRevision);

        AssertOrigin(await f.RenderedHtmlAsync(), fromHub);
        Assert.Equal(PracticeGateState.ManualPause, f.Session.PracticeGate);
        Assert.False(f.Session.IsTimingActive);
        Assert.Equal(700, f.Session.GetCurrentActiveElapsedMs());
        Assert.Equal(fact, f.Session.FactInstanceRevision);
        Assert.Equal(0, f.Learner.CommitCalls);
        Assert.Empty(f.Learner.Attempts);
        Assert.Equal(progression, await f.Store.GetProgressionAsync());

        await f.InvokeAsync("ContinuePracticeGate", pause, opening);
        await f.InvokeAsync("ContinuePracticeGate", pause, opening);
        Assert.Equal(PracticeGateState.Running, f.Session.PracticeGate);
        Assert.True(f.Session.IsTimingActive);
        Assert.Equal(700, f.Session.GetCurrentActiveElapsedMs());
        Assert.Equal(fact, f.Session.FactInstanceRevision);
        Assert.Equal(activation + 1, f.Session.PracticeGateActivationRevision);
        Assert.True(await f.PressBackAsync());
        AssertOrigin(await f.RenderedHtmlAsync(), fromHub: false);
        await f.InvokeAsync("OpenUpgradeFromPausedMenuAsync", pause, opening);
        Assert.DoesNotContain("upgrade-terminal-dialog", await f.RenderedHtmlAsync());
    }

    [Fact]
    public async Task RemountRecoversManualPauseWithoutRestoringAnAbandonedHubOrTerminal()
    {
        await using var f = await MenuFixture.CreateAsync(_suite, new(PlayerLevel: 2));
        await f.StartAsync();
        await f.InvokeAsync("OpenGameHub");
        await f.InvokeAsync("OpenUpgradeTerminalAsync");
        await f.UnmountAsync();
        await f.MountAsync();

        var html = await f.RenderedHtmlAsync();
        Assert.DoesNotContain("upgrade-terminal-dialog", html);
        AssertOrigin(html, fromHub: false);
        Assert.Equal(PracticeGateState.ManualPause, f.Session.PracticeGate);
        Assert.False(f.Session.IsTimingActive);
    }

    private static void AssertOrigin(string html, bool fromHub)
    {
        Assert.Single(Regex.Matches(html, "role=\"dialog\""));
        Assert.DoesNotContain("answer-input", html);
        Assert.DoesNotContain("numeric-keypad", html);
        var menu = MenuFixture.Menu(html);
        Assert.Equal(fromHub, menu.Contains(">Game Hub</h2>", StringComparison.Ordinal));
        Assert.Equal(!fromHub, menu.Contains("game-menu-settings", StringComparison.Ordinal));
        Assert.Single(Regex.Matches(menu, "pause-upgrade-btn"));
    }
}
