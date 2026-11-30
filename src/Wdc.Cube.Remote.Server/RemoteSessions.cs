using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Wdc.Cube.Remote.Server;

/// <summary>
/// The sessions alive on this instance, by id: each one made on its client's first handshake and released when its
/// socket closes (unless it outlives it) or when it expires.
/// </summary>
internal sealed class RemoteSessions
{
    private readonly ConcurrentDictionary<string, Lazy<Task<RemoteSession>>> _sessions = new(StringComparer.Ordinal);
    private readonly Func<RemoteSessionContext, RemoteApplication> _factory;
    private readonly IServiceProvider _services;

    public RemoteSessions(RemoteOptions options, WireCatalog wires, Func<RemoteSessionContext, RemoteApplication> factory,
        IServiceProvider services, IHostEnvironment environment, ILoggerFactory? loggers = null, TimeProvider? time = null,
        System.Diagnostics.Metrics.IMeterFactory? meters = null)
    {
        Options = options;
        Wires = new WireCatalog([new BrowserScopeWire(), .. wires.All]);
        _factory = factory;
        _services = services;
        Logger = (ILogger?)loggers?.CreateLogger<RemoteSessions>() ?? Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;
        Time = time ?? TimeProvider.System;
        Metrics = new RemoteServerMetrics.Instruments(meters);
        if (options.Key is null && !environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "RemoteOptions.Key is missing (32 bytes or more): it signs the session ids and the addresses.");
        }

        if (options.Key is null)
        {
            Logger.LogWarning("RemoteOptions.Key is not set: a random key is used, and sessions and addresses die with the process.");
        }

        Signer = new RemoteSigner(options.Key ?? RandomNumberGenerator.GetBytes(32));
    }

    public RemoteOptions Options { get; }

    /// <summary>The application's wires, and the browser tab's.</summary>
    public WireCatalog Wires { get; }

    public RemoteSigner Signer { get; }

    public ILogger Logger { get; }

    public TimeProvider Time { get; }

    public RemoteServerMetrics.Instruments Metrics { get; }

    public int Count => _sessions.Count;

    /// <summary>The session <paramref name="id"/>, if it is alive here.</summary>
    public RemoteSession? Find(string id) =>
        _sessions.TryGetValue(id, out var session) && session.Value is { IsCompletedSuccessfully: true } started && !started.Result.IsReleased
            ? started.Result
            : null;

    /// <summary>The session <paramref name="id"/>, made and started at <paramref name="path"/> when it is not alive.</summary>
    /// <exception cref="RemoteSessionLimitException">There are as many sessions as allowed.</exception>
    public async Task<RemoteSession> GetOrCreate(string id, string? path)
    {
        if (!_sessions.ContainsKey(id) && _sessions.Count >= Options.MaxSessions)
        {
            throw new RemoteSessionLimitException();
        }

        var made = new Lazy<Task<RemoteSession>>(() => Make(id, path));
        var session = _sessions.GetOrAdd(id, made);
        try
        {
            return await session.Value;
        }
        catch
        {
            _sessions.TryRemove(new KeyValuePair<string, Lazy<Task<RemoteSession>>>(id, session));
            throw;
        }
    }

    private async Task<RemoteSession> Make(string id, string? path)
    {
        var session = await RemoteSession.Start(id, path, this, _factory, _services);
        Metrics.SessionStarted();
        return session;
    }

    /// <summary>The session was released.</summary>
    public void Forget(RemoteSession session)
    {
        if (_sessions.TryGetValue(session.Id, out var entry) && entry.IsValueCreated && entry.Value.IsCompletedSuccessfully
            && ReferenceEquals(entry.Value.Result, session) && _sessions.TryRemove(new KeyValuePair<string, Lazy<Task<RemoteSession>>>(session.Id, entry)))
        {
            Metrics.SessionEnded();
        }
    }

    /// <summary>Releases the sessions past their life with no socket; one with a socket lives on.</summary>
    public async Task RemoveExpired()
    {
        var now = Time.GetUtcNow();
        foreach (var entry in _sessions.Values)
        {
            if (entry.IsValueCreated && entry.Value.IsCompletedSuccessfully && entry.Value.Result is { IsReleased: false } session
                && session.IsExpired(now))
            {
                try
                {
                    await session.Dispatcher.InvokeAsync(session.Expire);
                }
                catch (ObjectDisposedException)
                {
                    // released meanwhile
                }
            }
        }
    }
}
