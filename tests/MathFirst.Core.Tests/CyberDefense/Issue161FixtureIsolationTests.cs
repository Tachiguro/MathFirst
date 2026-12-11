namespace MathFirst.Core.Tests.CyberDefense;

using Microsoft.Data.Sqlite;
using Xunit.Abstractions;

[Collection("Combat modifier purchase SQLite isolation")]
public sealed class Issue161FixtureIsolationTests(ITestOutputHelper output)
{
    [Fact]
    public Task UnlockSuiteCleanup_ReleasesItsDatabase() => AssertUnrelatedPoolSurvivesAsync(async () =>
    {
        var suite = new Issue114UnlockRegressionTests();
        using (suite) await suite.R09_FreshFluentLearner_RemainsAdditionOnlyForItsFirstHundredAttempts();
        Assert.False(Directory.Exists(suite.FixtureDirectory));
    });

    [Fact]
    public async Task MasteryReadSuiteCleanup_ReleasesItsSeedDatabase()
    {
        var suite = new Issue114MasteryReadContractTests();
        await AssertUnrelatedPoolSurvivesAsync(async () =>
        {
            using (suite) await suite.M01_UnsupportedQuery_SparseRuntimeSnapshot_NeverUnlocks_AndSupportedStoreRecoversAfterRestart();
        });
        Assert.False(Directory.Exists(suite.FixtureDirectory));
    }

    [Fact]
    public Task ProficiencyPersonaSuiteCleanup_ReleasesItsDatabase() => AssertUnrelatedPoolSurvivesAsync(async () =>
    {
        var suite = new Issue114ProficiencyUnlockPersonaTests(output);
        using (suite) await suite.Persona12_CustomPractice_RemainsIndependentOfCurriculumStage();
        Assert.False(Directory.Exists(suite.FixtureDirectory));
    });

    [Fact]
    public async Task ProficiencyPersonaRestarts_LeaveAnUnrelatedPoolIntactBeforeSuiteCleanup()
    {
        var suite = new Issue114ProficiencyUnlockPersonaTests(output);
        using (suite)
        {
            await AssertUnrelatedPoolSurvivesAsync(
                suite.Persona11_RestartingEveryHundredAttempts_PreservesStagesAndStillEarnsAllOperations);
            using var exclusive = File.Open(Path.Combine(suite.FixtureDirectory, "restart.db"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            Assert.True(exclusive.Length > 0);
        }
        Assert.False(Directory.Exists(suite.FixtureDirectory));
    }

    [Fact]
    public Task SectorRecapCleanup_ReleasesItsMutationDatabase() => AssertUnrelatedPoolSurvivesAsync(async () =>
    {
        var suite = new CyberDefenseSectorRecapTests();
        using (suite) await suite.MissingOrLegacyOrInconsistentEvidence_FailsClosed(CyberDefenseSectorRecapTests.DeleteFirstReceipt);
        Assert.False(Directory.Exists(suite.FixtureDirectory));
    });

    [Fact]
    public Task HomePresentationCleanup_WaitsForRefreshAndReleasesItsSeedDatabase() =>
        AssertUnrelatedPoolSurvivesAsync(CyberDefenseHomePresentationTests.VerifyFixtureCleanupAwaitsRefreshAsync);

    [Fact]
    public Task UiRepairsSuiteCleanup_ReleasesItsSeedDatabase() => AssertUnrelatedPoolSurvivesAsync(async () =>
    {
        var suite = new Issue112UiRepairsRegressionTests();
        using (suite) await suite.UpgradeTerminal_MaxRankCards_AreNotPresentedAsLocked();
        Assert.False(Directory.Exists(Assert.Single(suite.FixtureDirectories)));
    });

    [Fact]
    public Task SyntheticPersonaSuiteCleanup_ReleasesBothStores() => AssertUnrelatedPoolSurvivesAsync(async () =>
    {
        var suite = new Issue112SyntheticPersonaSimulationTests(output);
        using (suite) await suite.PersonaC_Fluent_AdvancesMonotonically_EarnsSkillPoints_AndCanPurchaseUpgrade();
        Assert.False(Directory.Exists(suite.FixtureDirectory));
    });

    [Fact]
    public Task RenderedLayoutSuiteCleanup_ReleasesItsHomeDatabase() => AssertUnrelatedPoolSurvivesAsync(async () =>
    {
        var suite = new Issue117UpgradeTerminalRenderedLayoutTests(output);
        string? path;
        using (suite)
        {
            await using var fixture = await Issue117UpgradeTerminalRenderedLayoutTests.HomeFixture.CreateAsync(suite, "en", playerLevel: 2);
            path = Path.GetDirectoryName(fixture.Store.StoragePath);
        }
        Assert.False(Directory.Exists(path));
    });

    private static async Task AssertUnrelatedPoolSurvivesAsync(Func<Task> exerciseCleanup)
    {
        var directory = Directory.CreateTempSubdirectory("MathFirstIssue161Pool_");
        using var unrelated = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(directory.FullName, "unrelated-synthetic.db"), Pooling = true
        }.ToString());
        try
        {
            await unrelated.OpenAsync();
            var pooledHandle = unrelated.Handle!;
            unrelated.Close();
            Assert.False(pooledHandle.IsClosed);

            await exerciseCleanup();

            Assert.False(pooledHandle.IsClosed, "Fixture cleanup must leave the unrelated idle SQLite handle open.");
            await unrelated.OpenAsync();
            Assert.Same(pooledHandle, unrelated.Handle);
            using var command = unrelated.CreateCommand();
            command.CommandText = "SELECT 123;";
            Assert.Equal(123L, await command.ExecuteScalarAsync());
        }
        finally
        {
            unrelated.Close();
            SqliteConnection.ClearPool(unrelated);
            directory.Delete(recursive: true);
        }
    }
}
