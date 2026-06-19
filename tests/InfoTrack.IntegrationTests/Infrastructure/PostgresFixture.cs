using Npgsql;
using TUnit.Core.Interfaces;
using Testcontainers.PostgreSql;

namespace InfoTrack.IntegrationTests.Infrastructure;

/// <summary>
/// Spins up a real PostgreSQL 18 container (with the pgvector extension) for the test assembly.
/// Shared across all tests via TUnit's PerAssembly class data source so the container starts once.
/// Each test asks for its own freshly-created database so tests stay isolated and can run in parallel.
/// </summary>
public sealed class PostgresFixture : IAsyncInitializer, IAsyncDisposable
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("pgvector/pgvector:pg18")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public Task InitializeAsync() => _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    /// <summary>Creates a uniquely-named, empty database and returns a connection string for it.</summary>
    public async Task<string> CreateDatabaseAsync()
    {
        var databaseName = "test_" + Guid.NewGuid().ToString("N");

        await using (var connection = new NpgsqlConnection(ConnectionString))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = $"CREATE DATABASE \"{databaseName}\"";
            await command.ExecuteNonQueryAsync();
        }

        return new NpgsqlConnectionStringBuilder(ConnectionString) { Database = databaseName }.ConnectionString;
    }
}
