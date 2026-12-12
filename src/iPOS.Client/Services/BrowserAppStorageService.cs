using Blazored.LocalStorage;
using iPOS.Shared.Services;

namespace iPOS.Client.Services;

/// <summary>
/// WebAssembly adapter wrapping Blazored.LocalStorage behind <see cref="IAppStorageService"/>.
/// </summary>
public sealed class BrowserAppStorageService : IAppStorageService
{
    private readonly ILocalStorageService _localStorage;

    public BrowserAppStorageService(ILocalStorageService localStorage)
    {
        _localStorage = localStorage;
    }

    public ValueTask<T?> GetItemAsync<T>(string key, CancellationToken ct = default)
        => _localStorage.GetItemAsync<T?>(key, ct);

    public ValueTask SetItemAsync<T>(string key, T value, CancellationToken ct = default)
        => _localStorage.SetItemAsync(key, value, ct);

    public ValueTask RemoveItemAsync(string key, CancellationToken ct = default)
        => _localStorage.RemoveItemAsync(key, ct);
}
