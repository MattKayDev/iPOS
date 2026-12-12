using Microsoft.Data.Sqlite;

namespace iPOS.LocalData;

/// <summary>
/// Manages the local crash-safe SQLite database in WAL mode for offline-first tablets and Raspberry Pi kiosks.
/// </summary>
public sealed class SqliteDatabaseContext
{
    private readonly string _connectionString;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _initialized;

    public string DatabasePath { get; }

    public SqliteDatabaseContext(string databasePath)
    {
        DatabasePath = databasePath;
        var dir = Path.GetDirectoryName(databasePath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared
        }.ToString();
    }

    public async Task<SqliteConnection> OpenConnectionAsync(CancellationToken ct = default)
    {
        var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(ct);

        if (!_initialized)
        {
            await _initLock.WaitAsync(ct);
            try
            {
                if (!_initialized)
                {
                    await InitializeSchemaAsync(conn, ct);
                    _initialized = true;
                }
            }
            finally
            {
                _initLock.Release();
            }
        }
        else
        {
            using var busyCmd = conn.CreateCommand();
            busyCmd.CommandText = "PRAGMA busy_timeout = 5000;";
            await busyCmd.ExecuteNonQueryAsync(ct);
        }

        return conn;
    }

    private static async Task InitializeSchemaAsync(SqliteConnection conn, CancellationToken ct)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            PRAGMA journal_mode = WAL;
            PRAGMA synchronous = NORMAL;
            PRAGMA busy_timeout = 5000;
            PRAGMA temp_store = MEMORY;

            CREATE TABLE IF NOT EXISTS kv_store (
                key TEXT PRIMARY KEY NOT NULL,
                value_json TEXT NOT NULL,
                updated_at TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS local_orders (
                id TEXT PRIMARY KEY NOT NULL,
                order_number INTEGER NOT NULL,
                status TEXT NOT NULL,
                created_at TEXT NOT NULL,
                total REAL NOT NULL,
                payload_json TEXT NOT NULL,
                synced INTEGER NOT NULL DEFAULT 0
            );

            CREATE INDEX IF NOT EXISTS idx_local_orders_number ON local_orders(order_number DESC);
            CREATE INDEX IF NOT EXISTS idx_local_orders_status ON local_orders(status);
            CREATE INDEX IF NOT EXISTS idx_local_orders_created ON local_orders(created_at DESC);

            CREATE TABLE IF NOT EXISTS print_queue (
                id TEXT PRIMARY KEY NOT NULL,
                order_id TEXT NULL,
                order_number INTEGER NOT NULL DEFAULT 0,
                job_title TEXT NOT NULL,
                escpos_base64 TEXT NOT NULL,
                status TEXT NOT NULL DEFAULT 'pending',
                attempts INTEGER NOT NULL DEFAULT 0,
                last_error TEXT NULL,
                created_at TEXT NOT NULL,
                updated_at TEXT NOT NULL
            );

            CREATE INDEX IF NOT EXISTS idx_print_queue_status ON print_queue(status, created_at ASC);
            """;
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
