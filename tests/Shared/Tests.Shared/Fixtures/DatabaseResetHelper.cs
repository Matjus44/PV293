using Npgsql;
using Respawn;

namespace Tests.Shared.Fixtures;

/// <summary>
/// Helper for resetting the database between tests using Respawn.
/// </summary>
public static class DatabaseResetHelper
{
    private static Respawner? _respawner;

    public static async Task InitializeRespawner(string connectionString, params string[] schemas)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        _respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            SchemasToInclude = schemas.Length > 0 ? schemas : ["public", "product", "equipment", "inspection", "ncr"],
            DbAdapter = DbAdapter.Postgres
        });
    }

    public static async Task ResetDatabase(string connectionString)
    {
        if (_respawner == null)
        {
            throw new InvalidOperationException("Respawner not initialized. Call InitializeRespawner first.");
        }

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await _respawner.ResetAsync(connection);
    }

    public static async Task ResetDatabaseWithSchemas(string connectionString, params string[] schemas)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        var respawner = await Respawner.CreateAsync(connection, new RespawnerOptions
        {
            SchemasToInclude = schemas,
            DbAdapter = DbAdapter.Postgres
        });

        await respawner.ResetAsync(connection);
    }
}
