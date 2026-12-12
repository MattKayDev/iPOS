using System.Text.Json;
using iPOS.Shared.Services;

namespace iPOS.LocalData;

/// <summary>
/// Crash-safe SQLite WAL implementation of <see cref="IAppStorageService"/> for Android tablets &amp; Raspberry Pi.
/// </summary>
public sealed class SqliteAppStorageService : IAppStorageService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SqliteDatabaseContext _db;

    public SqliteAppStorageService(SqliteDatabaseContext db)
    {
        _db = db;
    }

    public async ValueTask<T?> GetItemAsync<T>(string key, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT value_json FROM kv_store WHERE key = $key LIMIT 1;";
        cmd.Parameters.AddWithValue("$key", key);

        var raw = await cmd.ExecuteScalarAsync(ct) as string;
        if (string.IsNullOrWhiteSpace(raw))
            return default;

        try
        {
            return JsonSerializer.Deserialize<T>(raw, JsonOptions);
        }
        catch
        {
            return default;
        }
    }

    public async ValueTask SetItemAsync<T>(string key, T value, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(value, JsonOptions);
        var now = DateTimeOffset.UtcNow.ToString("O");

        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO kv_store (key, value_json, updated_at)
            VALUES ($key, $val, $now)
            ON CONFLICT(key) DO UPDATE SET
                value_json = excluded.value_json,
                updated_at = excluded.updated_at;
            """;
        cmd.Parameters.AddWithValue("$key", key);
        cmd.Parameters.AddWithValue("$val", json);
        cmd.Parameters.AddWithValue("$now", now);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async ValueTask RemoveItemAsync(string key, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM kv_store WHERE key = $key;";
        cmd.Parameters.AddWithValue("$key", key);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
