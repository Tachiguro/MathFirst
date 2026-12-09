namespace MathFirst.Core.Tests.CyberDefense;

using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using MathFirst.Application;
using MathFirst.Application.Gameplay;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

public sealed class CyberDefenseCeremonyRenderingTests
{
    private static readonly CyberDefenseSectorRecap Valid = new("boss", 0, 1, 24, 22, 24000, 178, 1);

    private static async Task<string> RenderAsync(LocalizationService localizer, CyberDefensePresentationStage stage,
        CyberDefenseSectorRecap? recap = null, bool canContinue = false, long presentationId = 7,
        CyberDefenseTerminalSummary? terminalSummary = null)
    {
        await using var services = new ServiceCollection().AddLogging().AddSingleton<ILocalizationService>(localizer).BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        return await renderer.Dispatcher.InvokeAsync(async () => WebUtility.HtmlDecode((await renderer.RenderComponentAsync<global::MathFirst.Core.Tests.CyberDefenseCeremony>(
            ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                ["Stage"] = stage, ["Recap"] = recap, ["TerminalSummary"] = terminalSummary, ["CompletedSector"] = 1,
                ["CanContinue"] = canContinue, ["PresentationId"] = presentationId
            }))).ToHtmlString()));
    }

    private static LocalizationService Localizer(string language)
    {
        var localizer = new LocalizationService();
        localizer.ApplyLanguagePreference(language);
        return localizer;
    }

    private static void AssertLocalized(string html, LocalizationService localizer, string key, params object[] arguments)
    {
        var text = localizer[key, arguments];
        Assert.NotEqual(key, text);
        Assert.Contains(text, html);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("de")]
    [InlineData("ru")]
    public async Task LocalizedVictoryRecapAndRestart_ShowOnlyRealMetrics(string language)
    {
        var localizer = Localizer(language);

        // Issue #138: the victory heading and the recap are one card.
        var summary = await RenderAsync(localizer, CyberDefensePresentationStage.Recap, Valid);
        AssertLocalized(summary, localizer, "CyberDefense_Victory");
        AssertLocalized(summary, localizer, "CyberDefense_RecapTitle", 1);
        AssertLocalized(summary, localizer, "CyberDefense_RecapAccuracy", Valid.AccuracyPercentage);
        AssertLocalized(summary, localizer, "CyberDefense_RecapMistakes", 2);
        AssertLocalized(summary, localizer, "CyberDefense_RecapActiveAnswering", 24m);
        AssertLocalized(summary, localizer, "CyberDefense_RecapXp", 178L);
        AssertLocalized(summary, localizer, "CyberDefense_RecapLevels", 1);

        var missing = await RenderAsync(localizer, CyberDefensePresentationStage.Recap);
        AssertLocalized(missing, localizer, "CyberDefense_RecapUnavailable");
        Assert.DoesNotContain("recap-metrics", missing);
        Assert.DoesNotContain(localizer["CyberDefense_RecapMistakes", 0], missing);

        var restart = await RenderAsync(localizer, CyberDefensePresentationStage.SystemOverload);
        AssertLocalized(restart, localizer, "CyberDefense_SystemOverload");
        AssertLocalized(restart, localizer, "CyberDefense_ProgressRetained");
        Assert.DoesNotContain(localizer["CyberDefense_Victory"], restart);
        Assert.DoesNotContain("recap-metrics", restart);

        Assert.Equal(string.Empty, await RenderAsync(localizer, CyberDefensePresentationStage.None));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("de")]
    [InlineData("ru")]
    public async Task ContinueButton_IsHiddenUntilRevealed_ThenLocalizedOnEveryStage(string language)
    {
        var localizer = Localizer(language);
        var label = localizer["Common_Continue"];
        Assert.NotEqual("Common_Continue", label);
        foreach (var (stage, recap) in new[]
        {
            (CyberDefensePresentationStage.Recap, (CyberDefenseSectorRecap?)Valid),
            (CyberDefensePresentationStage.Recap, null),
            (CyberDefensePresentationStage.SystemOverload, null)
        })
        {
            var hidden = await RenderAsync(localizer, stage, recap, canContinue: false);
            Assert.DoesNotContain("<button", hidden);
            Assert.DoesNotContain(label, hidden);
        }

        foreach (var (stage, recap) in new[]
        {
            (CyberDefensePresentationStage.Recap, Valid),
            (CyberDefensePresentationStage.Recap, null),
            (CyberDefensePresentationStage.SystemOverload, null)
        })
        {
            var shown = await RenderAsync(localizer, stage, recap, canContinue: true);
            var button = Regex.Matches(shown, "<button[^>]*>[\\s\\S]*?</button>");
            var only = Assert.Single(button);
            Assert.Contains("type=\"button\"", only.Value);
            Assert.Contains("ceremony-continue", only.Value);
            Assert.Contains(label, only.Value);
        }
    }

    [Fact]
    public async Task Ceremony_IsAnAccessibleModalDialog_LabelledByItsHeading_AndAnnouncesTheRevealedAction()
    {
        var localizer = Localizer("en");
        var html = await RenderAsync(localizer, CyberDefensePresentationStage.Recap, Valid, canContinue: true);
        Assert.Contains("role=\"dialog\"", html);
        Assert.Contains("aria-modal=\"true\"", html);
        // Issue #138: the boss result card is named by its victory heading and its sector result heading.
        var labelledBy = Regex.Match(html, "aria-labelledby=\"([^\"]+)\"").Groups[1].Value.Split(' ');
        Assert.Equal(2, labelledBy.Length);
        Assert.Matches($"<h2[^>]*id=\"{labelledBy[0]}\"[^>]*tabindex=\"-1\"", html);
        Assert.Matches($"<h3[^>]*id=\"{labelledBy[1]}\"", html);
        Assert.Matches("class=\"ceremony-actions\"[^>]*aria-live=\"polite\"", html);
        Assert.Contains("lang=\"en\"", html);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("de")]
    [InlineData("ru")]
    public async Task LocalizedTerminalSummary_DistinguishesRunAndSessionScopes_AcrossAllLocales(string language)
    {
        var localizer = Localizer(language);
        var runSummary = new CyberDefenseTerminalSummary("loss-run", 0, CyberDefenseTerminalSummaryScope.Run, 3, 40, 34, 52400, null);
        var runHtml = await RenderAsync(localizer, CyberDefensePresentationStage.SystemOverload, canContinue: true, terminalSummary: runSummary);
        AssertLocalized(runHtml, localizer, "CyberDefense_SystemOverload");
        AssertLocalized(runHtml, localizer, "CyberDefense_TerminalRunSummaryTitle");
        AssertLocalized(runHtml, localizer, "CyberDefense_TerminalSectorReached", 3);
        AssertLocalized(runHtml, localizer, "CyberDefense_TerminalCompletedTasks", 40);
        AssertLocalized(runHtml, localizer, "CyberDefense_TerminalCorrectAnswers", 34);
        AssertLocalized(runHtml, localizer, "CyberDefense_RecapMistakes", 6);
        AssertLocalized(runHtml, localizer, "CyberDefense_RecapAccuracy", runSummary.AccuracyPercentage);
        AssertLocalized(runHtml, localizer, "CyberDefense_RecapActiveAnswering", 52.4m);
        AssertLocalized(runHtml, localizer, "CyberDefense_ProgressRetained");
        Assert.Contains("data-summary-scope=\"run\"", runHtml);
        Assert.DoesNotContain(localizer["CyberDefense_TerminalSessionSummaryTitle"], runHtml);
        Assert.Single(Regex.Matches(runHtml, @"class=""combat-ceremony-card[^""]*"""));

        var sessionSummary = new CyberDefenseTerminalSummary("loss-sess", 0, CyberDefenseTerminalSummaryScope.Session, 2, 10, 7, null, 1400);
        var sessionHtml = await RenderAsync(localizer, CyberDefensePresentationStage.SystemOverload, canContinue: true, terminalSummary: sessionSummary);
        AssertLocalized(sessionHtml, localizer, "CyberDefense_SystemOverload");
        AssertLocalized(sessionHtml, localizer, "CyberDefense_TerminalSessionSummaryTitle");
        AssertLocalized(sessionHtml, localizer, "CyberDefense_TerminalRunSectorReached", 2);
        AssertLocalized(sessionHtml, localizer, "CyberDefense_TerminalSessionCompletedTasks", 10);
        AssertLocalized(sessionHtml, localizer, "CyberDefense_TerminalSessionCorrectAnswers", 7);
        AssertLocalized(sessionHtml, localizer, "CyberDefense_TerminalSessionMistakes", 3);
        AssertLocalized(sessionHtml, localizer, "CyberDefense_TerminalSessionAccuracy", sessionSummary.AccuracyPercentage);
        AssertLocalized(sessionHtml, localizer, "CyberDefense_TerminalSessionMedianSpeed", "1.4 s");
        AssertLocalized(sessionHtml, localizer, "CyberDefense_ProgressRetained");
        Assert.Contains("data-summary-scope=\"session\"", sessionHtml);
        Assert.DoesNotContain(localizer["CyberDefense_TerminalRunSummaryTitle"], sessionHtml);

        var sessionNoCorrect = new CyberDefenseTerminalSummary("loss-zero", 0, CyberDefenseTerminalSummaryScope.Session, 1, 2, 0, null, null);
        var noCorrectHtml = await RenderAsync(localizer, CyberDefensePresentationStage.SystemOverload, canContinue: true, terminalSummary: sessionNoCorrect);
        AssertLocalized(noCorrectHtml, localizer, "CyberDefense_TerminalSessionMedianSpeed", localizer["Training_Unavailable"]);
    }

    [Fact]
    public async Task InvalidTerminalSummaryCounts_AreTreatedAsUnavailable_WithoutFabricatingTotals()
    {
        var localizer = Localizer("en");
        foreach (var invalid in new[]
        {
            new CyberDefenseTerminalSummary("loss", 0, CyberDefenseTerminalSummaryScope.Run, 0, 5, 4, 5000, null),
            new CyberDefenseTerminalSummary("loss", 0, CyberDefenseTerminalSummaryScope.Run, 1, 0, 0, 5000, null),
            new CyberDefenseTerminalSummary("loss", 0, CyberDefenseTerminalSummaryScope.Run, 1, 5, 6, 5000, null),
            new CyberDefenseTerminalSummary("loss", 0, CyberDefenseTerminalSummaryScope.Run, 1, 5, -1, 5000, null),
            new CyberDefenseTerminalSummary("loss", 0, CyberDefenseTerminalSummaryScope.Run, 1, 5, 4, null, null),
            new CyberDefenseTerminalSummary("loss", 0, CyberDefenseTerminalSummaryScope.Session, 1, 5, 4, 5000, 1000)
        })
        {
            Assert.False(invalid.HasValidCounts);
            Assert.Null(invalid.MistakeCount);
            var html = await RenderAsync(localizer, CyberDefensePresentationStage.SystemOverload, canContinue: true, terminalSummary: invalid);
            AssertLocalized(html, localizer, "CyberDefense_SystemOverload");
            AssertLocalized(html, localizer, "CyberDefense_ProgressRetained");
            Assert.DoesNotContain("recap-metrics", html);
            Assert.Contains("ceremony-continue", html);
        }
    }

    [Fact]
    public async Task InconsistentRecapCounts_AreTreatedAsUnavailable_NotInventedOrCrashing()
    {
        var localizer = Localizer("en");
        foreach (var invalid in new[]
        {
            new CyberDefenseSectorRecap("boss", 0, 1, 0, 0, 1000, 10, 0),
            new CyberDefenseSectorRecap("boss", 0, 1, 5, 6, 1000, 10, 0),
            new CyberDefenseSectorRecap("boss", 0, 1, 5, -1, 1000, 10, 0),
            new CyberDefenseSectorRecap("boss", 0, 1, 5, 5, -1, 10, 0)
        })
        {
            var html = await RenderAsync(localizer, CyberDefensePresentationStage.Recap, invalid, canContinue: true);
            AssertLocalized(html, localizer, "CyberDefense_RecapUnavailable");
            Assert.DoesNotContain("recap-metrics", html);
            Assert.Contains("ceremony-continue", html);
        }
    }

    [Theory]
    [InlineData(10, 10, 0)]
    [InlineData(24, 22, 2)]
    [InlineData(7, 0, 7)]
    public void RecapMistakes_AreDerivedFromRealAnswerCounts(int answers, int correct, int mistakes)
    {
        var recap = new CyberDefenseSectorRecap("s", 0, 1, answers, correct, 1000, 1, 0);
        Assert.True(recap.HasValidCounts);
        Assert.Equal(mistakes, recap.MistakeCount);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(5, 6, 0)]
    [InlineData(5, -1, 0)]
    [InlineData(5, 5, -1)]
    public void RecapWithImpossibleCounts_FabricatesNoMistakeCount(int answers, int correct, long time)
    {
        var recap = new CyberDefenseSectorRecap("s", 0, 1, answers, correct, time, 1, 0);
        Assert.False(recap.HasValidCounts);
        Assert.Null(recap.MistakeCount);
    }

    [Fact]
    public async Task ContinueActivation_InvokesTheCallbackOnceWithTheRenderedPresentationIdentity()
    {
        var localizer = Localizer("en");
        await using var services = new ServiceCollection().AddLogging().AddSingleton<ILocalizationService>(localizer).BuildServiceProvider();
        await using var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        var received = new List<long>();
        global::MathFirst.Core.Tests.CyberDefenseCeremony? component = null;
        await renderer.Dispatcher.InvokeAsync(() => renderer.RenderComponentAsync<Host>(ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            ["Capture"] = (Action<global::MathFirst.Core.Tests.CyberDefenseCeremony>)(c => component = c),
            ["Callback"] = EventCallback.Factory.Create<long>(this, id => received.Add(id))
        })));
        var activate = typeof(global::MathFirst.Core.Tests.CyberDefenseCeremony)
            .GetMethod("ContinueAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        for (var i = 0; i < 5; i++)
            await renderer.Dispatcher.InvokeAsync(() => (Task)activate.Invoke(component, null)!);
        Assert.Equal(new long[] { 42 }, received);
    }

    private sealed class Host : ComponentBase
    {
        [Parameter] public Action<global::MathFirst.Core.Tests.CyberDefenseCeremony> Capture { get; set; } = null!;
        [Parameter] public EventCallback<long> Callback { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<global::MathFirst.Core.Tests.CyberDefenseCeremony>(0);
            builder.AddAttribute(1, "Stage", CyberDefensePresentationStage.Recap);
            builder.AddAttribute(2, "CanContinue", true);
            builder.AddAttribute(3, "PresentationId", 42L);
            builder.AddAttribute(4, "OnContinue", Callback);
            builder.AddComponentReferenceCapture(5, c => Capture((global::MathFirst.Core.Tests.CyberDefenseCeremony)c));
            builder.CloseComponent();
        }
    }
}
