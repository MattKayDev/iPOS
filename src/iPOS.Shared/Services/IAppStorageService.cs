namespace iPOS.Shared.Services;

/// <summary>
/// Platform-agnostic persistent key-value storage used by the UI services.
/// On WebAssembly, backed by browser LocalStorage; on Android MAUI &amp; Raspberry Pi,
/// backed by crash-safe SQLite WAL storage.
/// </summary>
public interface IAppStorageService
{
    ValueTask<T?> GetItemAsync<T>(string key, CancellationToken ct = default);
    ValueTask SetItemAsync<T>(string key, T value, CancellationToken ct = default);
    ValueTask RemoveItemAsync(string key, CancellationToken ct = default);
}
