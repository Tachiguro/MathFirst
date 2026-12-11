namespace MathFirst.Core.Tests;

using MathFirst.Application.Persistence;
using MathFirst.Domain;
using MathFirst.Domain.Curriculum;
using Microsoft.Data.Sqlite;
using SQLitePCL;

public sealed class Issue161LearnerInitializationTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("MathFirstIssue161Learner_");
    private string DatabasePath => Path.Combine(_directory.FullName, "synthetic-learner.db");

    [Fact]
    public async Task FreshEmptyDatabase_DisposalClosesTheFirstPooledHandleAndPersistsDefaults()
    {
        var firstHandle = await PrimeLearnerPoolAsync();

        using (var store = new SqliteLearnerStore(DatabasePath))
        {
            await store.InitializeAsync();
            var snapshot = await store.LoadSnapshotAsync();
            AssertSchemaAndRevision(snapshot, expectedRevision: 1);
            Assert.Equal(0, snapshot.Progression.PracticePosition);
            Assert.Equal(CurriculumStage.Stage1_Addition, snapshot.Progression.CurriculumStage);
            Assert.Equal(Enum.GetValues<ArithmeticOperation>().Length, snapshot.Progression.OperationProgressions.Count);
            Assert.All(snapshot.Progression.OperationProgressions.Values, operation =>
            {
                Assert.Equal(0, operation.BandIndex);
                Assert.Equal(0, operation.BandStartedPracticePosition);
            });
            Assert.Empty(snapshot.ItemStates);
            Assert.Empty(snapshot.RecentAttempts);
            Assert.False(firstHandle.IsClosed);
        }

        Assert.True(firstHandle.IsClosed, "Disposing a fresh learner store must close its first initialization handle.");
        AssertExclusiveAccessOnWindows();

        // The public reader can synthesize a default learner row if it is missing.
        using var persisted = OpenNonPooledConnection();
        using var command = persisted.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM learner_progression WHERE id = 1 AND practice_position = 0 AND curriculum_stage = 1;";
        Assert.Equal(1L, await command.ExecuteScalarAsync());
    }

    [Fact]
    public async Task CurrentSchema_DisposalClosesItsHandleAndRetainsExistingProgression()
    {
        await WriteSchemaInfoAsync(LearnerProgression.DefaultSchemaVersion, revision: 7);
        var saved = CreateUpdatedProgression();
        using (var seed = new SqliteLearnerStore(DatabasePath))
        {
            await seed.InitializeAsync();
            await seed.SaveProgressionAsync(saved);
        }

        var firstHandle = await PrimeLearnerPoolAsync();
        using (var store = new SqliteLearnerStore(DatabasePath))
        {
            await store.InitializeAsync();
            await store.InitializeAsync();
            var snapshot = await store.LoadSnapshotAsync();
            AssertSchemaAndRevision(snapshot, expectedRevision: 7);
            AssertSavedProgression(saved, snapshot.Progression);
        }

        Assert.True(firstHandle.IsClosed, "Disposing a current-schema store must close its initialization handle.");
        AssertExclusiveAccessOnWindows();
    }

    [Fact]
    public async Task PublicSave_InitializesFreshStoreAndPersistsProgressionAcrossCloseAndReopen()
    {
        using var store = new SqliteLearnerStore(DatabasePath);
        var saved = CreateUpdatedProgression();

        Assert.False(File.Exists(DatabasePath));
        await store.SaveProgressionAsync(saved);
        await store.InitializeAsync();
        await store.CloseAsync();
        AssertExclusiveAccessOnWindows();

        await store.InitializeAsync();
        var snapshot = await store.LoadSnapshotAsync();
        AssertSchemaAndRevision(snapshot, expectedRevision: 1);
        AssertSavedProgression(saved, snapshot.Progression);
    }

    [Fact]
    public async Task NewerSchema_RejectionClosesTheHandleAndTheSameStoreCanRetry()
    {
        var newerVersion = LearnerProgression.DefaultSchemaVersion + 1;
        await WriteSchemaInfoAsync(newerVersion, revision: 7);
        var firstHandle = await PrimeLearnerPoolAsync();
        using var store = new SqliteLearnerStore(DatabasePath);

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => store.InitializeAsync());
        Assert.Equal(
            $"Unsupported database schema version {newerVersion}. Maximum supported version is {LearnerProgression.DefaultSchemaVersion}.",
            failure.Message);
        Assert.True(firstHandle.IsClosed, "A rejected initialization must release the opened connection before returning.");
        AssertExclusiveAccessOnWindows();

        await WriteSchemaInfoAsync(LearnerProgression.DefaultSchemaVersion, revision: 7);
        await store.InitializeAsync();
        var saved = CreateUpdatedProgression();
        await store.SaveProgressionAsync(saved);
        var snapshot = await store.LoadSnapshotAsync();
        AssertSchemaAndRevision(snapshot, expectedRevision: 7);
        AssertSavedProgression(saved, snapshot.Progression);
    }

    [Fact]
    public async Task PreCanceledInitialization_PropagatesCancellationAndAllowsRetry()
    {
        using var store = new SqliteLearnerStore(DatabasePath);
        var canceled = new CancellationToken(canceled: true);

        var failure = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.InitializeAsync(canceled));
        Assert.Equal(canceled, failure.CancellationToken);
        Assert.False(File.Exists(DatabasePath));

        await store.InitializeAsync();
        AssertSchemaAndRevision(await store.LoadSnapshotAsync(), expectedRevision: 1);
        await store.CloseAsync();
        AssertExclusiveAccessOnWindows();
    }

    private async Task<sqlite3> PrimeLearnerPoolAsync()
    {
        // Match the store's pool key. Keep the handle observable after the lease is returned.
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Default,
            ForeignKeys = true
        }.ToString());
        await connection.OpenAsync();
        var handle = connection.Handle!;
        connection.Close();
        Assert.False(handle.IsClosed);
        return handle;
    }

    private SqliteConnection OpenNonPooledConnection()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Pooling = false
        }.ToString());
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private async Task WriteSchemaInfoAsync(int version, long revision)
    {
        using var connection = OpenNonPooledConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS schema_info (key TEXT PRIMARY KEY, value TEXT NOT NULL);
            INSERT OR REPLACE INTO schema_info (key, value) VALUES ('schema_version', $version), ('store_revision', $revision);
            """;
        command.Parameters.AddWithValue("$version", version);
        command.Parameters.AddWithValue("$revision", revision);
        await command.ExecuteNonQueryAsync();
    }

    private static LearnerProgression CreateUpdatedProgression()
    {
        var progression = new LearnerProgression
        {
            PracticePosition = 12,
            CurriculumStage = CurriculumStage.Stage2_Subtraction,
            UpdatedAt = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)
        };
        progression.OperationProgressions[ArithmeticOperation.Addition] = new OperationProgression(ArithmeticOperation.Addition, 2, 8);
        return progression;
    }

    private static void AssertSavedProgression(LearnerProgression expected, LearnerProgression actual)
    {
        Assert.Equal(expected.PracticePosition, actual.PracticePosition);
        Assert.Equal(expected.CurriculumStage, actual.CurriculumStage);
        Assert.Equal(expected.UpdatedAt, actual.UpdatedAt);
        Assert.Equal(expected.OperationProgressions.Count, actual.OperationProgressions.Count);
        foreach (var (operation, progression) in expected.OperationProgressions)
        {
            Assert.Equal(progression, actual.OperationProgressions[operation]);
        }
    }

    private static void AssertSchemaAndRevision(LearnerSnapshot snapshot, long expectedRevision)
    {
        Assert.Equal(LearnerProgression.DefaultSchemaVersion, snapshot.SchemaVersion);
        Assert.Equal(LearnerProgression.DefaultSchemaVersion, snapshot.Progression.SchemaVersion);
        Assert.Equal(expectedRevision, snapshot.Revision);
        Assert.Equal(expectedRevision, snapshot.Progression.StoreRevision);
    }

    private void AssertExclusiveAccessOnWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            using var exclusive = File.Open(DatabasePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            Assert.True(exclusive.Length > 0);
        }
    }

    public void Dispose() => _directory.Delete(recursive: true);
}
