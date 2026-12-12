namespace iPOS.LocalData;

public sealed class PrintQueueJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? OrderId { get; set; }
    public int OrderNumber { get; set; }
    public string JobTitle { get; set; } = "Receipt";
    public byte[] EscPosPayload { get; set; } = [];
    public string Status { get; set; } = "pending"; // pending, printed, failed
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Persistent SQLite print queue so receipts survive paper-out, unplugged cables, or app restarts.
/// </summary>
public sealed class SqlitePrintQueueRepository
{
    private readonly SqliteDatabaseContext _db;

    public SqlitePrintQueueRepository(SqliteDatabaseContext db)
    {
        _db = db;
    }

    public async Task<PrintQueueJob> EnqueueAsync(
        Guid? orderId,
        int orderNumber,
        string jobTitle,
        byte[] escPosPayload,
        CancellationToken ct = default)
    {
        var job = new PrintQueueJob
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            OrderNumber = orderNumber,
            JobTitle = jobTitle,
            EscPosPayload = escPosPayload,
            Status = "pending",
            Attempts = 0,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO print_queue (id, order_id, order_number, job_title, escpos_base64, status, attempts, last_error, created_at, updated_at)
            VALUES ($id, $orderId, $orderNumber, $title, $payload, 'pending', 0, NULL, $now, $now);
            """;
        cmd.Parameters.AddWithValue("$id", job.Id.ToString());
        cmd.Parameters.AddWithValue("$orderId", (object?)job.OrderId?.ToString() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$orderNumber", job.OrderNumber);
        cmd.Parameters.AddWithValue("$title", job.JobTitle);
        cmd.Parameters.AddWithValue("$payload", Convert.ToBase64String(job.EscPosPayload));
        cmd.Parameters.AddWithValue("$now", job.CreatedAt.ToString("O"));
        await cmd.ExecuteNonQueryAsync(ct);

        return job;
    }

    public async Task<List<PrintQueueJob>> GetPendingAsync(int maxAttempts = 5, CancellationToken ct = default)
    {
        var jobs = new List<PrintQueueJob>();
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, order_id, order_number, job_title, escpos_base64, status, attempts, last_error, created_at, updated_at
            FROM print_queue
            WHERE status IN ('pending', 'failed') AND attempts < $maxAttempts
            ORDER BY created_at ASC
            LIMIT 50;
            """;
        cmd.Parameters.AddWithValue("$maxAttempts", maxAttempts);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            jobs.Add(ReadJob(reader));
        }

        return jobs;
    }

    public async Task<List<PrintQueueJob>> GetRecentAsync(int limit = 25, CancellationToken ct = default)
    {
        var jobs = new List<PrintQueueJob>();
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT id, order_id, order_number, job_title, escpos_base64, status, attempts, last_error, created_at, updated_at
            FROM print_queue
            ORDER BY created_at DESC
            LIMIT $limit;
            """;
        cmd.Parameters.AddWithValue("$limit", limit);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            jobs.Add(ReadJob(reader));
        }

        return jobs;
    }

    public async Task MarkPrintedAsync(Guid jobId, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE print_queue
            SET status = 'printed', attempts = attempts + 1, last_error = NULL, updated_at = $now
            WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", jobId.ToString());
        cmd.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task MarkFailedAsync(Guid jobId, string error, CancellationToken ct = default)
    {
        await using var conn = await _db.OpenConnectionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE print_queue
            SET status = 'failed', attempts = attempts + 1, last_error = $err, updated_at = $now
            WHERE id = $id;
            """;
        cmd.Parameters.AddWithValue("$id", jobId.ToString());
        cmd.Parameters.AddWithValue("$err", error);
        cmd.Parameters.AddWithValue("$now", DateTimeOffset.UtcNow.ToString("O"));
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static PrintQueueJob ReadJob(Microsoft.Data.Sqlite.SqliteDataReader reader)
    {
        var orderIdRaw = reader.IsDBNull(1) ? null : reader.GetString(1);
        return new PrintQueueJob
        {
            Id = Guid.Parse(reader.GetString(0)),
            OrderId = Guid.TryParse(orderIdRaw, out var oid) ? oid : null,
            OrderNumber = reader.GetInt32(2),
            JobTitle = reader.GetString(3),
            EscPosPayload = Convert.FromBase64String(reader.GetString(4)),
            Status = reader.GetString(5),
            Attempts = reader.GetInt32(6),
            LastError = reader.IsDBNull(7) ? null : reader.GetString(7),
            CreatedAt = DateTimeOffset.Parse(reader.GetString(8)),
            UpdatedAt = DateTimeOffset.Parse(reader.GetString(9))
        };
    }
}
