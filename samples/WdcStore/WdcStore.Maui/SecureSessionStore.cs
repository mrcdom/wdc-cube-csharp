using Microsoft.Maui.Storage;
using WdcStore.Presentation.Infra;

namespace WdcStore.Maui;

/// <summary>
/// The session in the device's secure storage (Keychain on iOS, Keystore on Android): the login outlives closing the
/// app, and its credential is kept encrypted.
/// </summary>
public sealed class SecureSessionStore : ISessionStore
{
    public Task<string?> Get(string key) => SecureStorage.Default.GetAsync(key);

    public Task Set(string key, string value) => SecureStorage.Default.SetAsync(key, value);

    public Task Remove(string key)
    {
        SecureStorage.Default.Remove(key);
        return Task.CompletedTask;
    }
}
