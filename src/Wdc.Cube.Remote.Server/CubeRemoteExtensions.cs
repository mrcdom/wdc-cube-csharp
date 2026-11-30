using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Wdc.Cube.Remote.Server;

/// <summary>
/// The remote views host on ASP.NET Core: the presenters of each session run here, and the browser draws their scopes.
/// <code>
/// builder.Services.AddCubeRemote(ShopWires.Catalog, session =&gt;
/// {
///     var app = new ShopApp(session.History, session.Dispatcher);
///     return RemoteApplication.Of(app, app.Start);
/// });
/// …
/// app.UseWebSockets();
/// app.UseCubeRemoteSession();   // the page gets its session id
/// app.MapCubeRemote();          // the socket of the sessions
/// </code>
/// </summary>
public static class CubeRemoteExtensions
{
    /// <summary>The route of the sessions' socket.</summary>
    public const string DefaultPattern = "/dispatcher/{id}";

    /// <summary>
    /// Registers the host: <paramref name="wires"/> say how the application's scopes travel, and
    /// <paramref name="factory"/> makes the application of each new session, on that session's dispatcher.
    /// </summary>
    public static IServiceCollection AddCubeRemote(this IServiceCollection services, WireCatalog wires,
        Func<RemoteSessionContext, RemoteApplication> factory, Action<RemoteOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(wires);
        ArgumentNullException.ThrowIfNull(factory);
        var options = new RemoteOptions();
        configure?.Invoke(options);
        services.AddSingleton(options);
        services.AddSingleton(sp => new RemoteSessions(options, wires, factory, sp, sp.GetRequiredService<IHostEnvironment>(),
            sp.GetService<ILoggerFactory>(), sp.GetService<TimeProvider>(), sp.GetService<System.Diagnostics.Metrics.IMeterFactory>()));
        services.AddHostedService(sp => new RemoteSessionReaper(sp.GetRequiredService<RemoteSessions>()));
        return services;
    }

    /// <summary>Maps the sessions' socket (it needs <c>UseWebSockets</c> before it).</summary>
    public static IEndpointConventionBuilder MapCubeRemote(this IEndpointRouteBuilder endpoints, string pattern = DefaultPattern)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var sessions = endpoints.ServiceProvider.GetRequiredService<RemoteSessions>();
        return endpoints.Map(pattern, context => RemoteEndpoint.Handle(context, sessions));
    }

    /// <summary>
    /// Gives the client's page (<see cref="RemoteOptions.PagePaths"/>) a new session id, signed by the host, in the cookie
    /// <c>app_id</c>, and keeps the page out of caches.
    /// </summary>
    public static IApplicationBuilder UseCubeRemoteSession(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var sessions = app.ApplicationServices.GetRequiredService<RemoteSessions>();
        return app.Use((context, next) =>
        {
            if (HttpMethods.IsGet(context.Request.Method) && sessions.Options.PagePaths.Contains(context.Request.Path.Value ?? string.Empty))
            {
                context.Response.Headers.CacheControl = "no-cache, no-store";
                context.Response.Cookies.Append(RemoteProtocol.SessionCookie, sessions.Signer.NewSessionId(), new CookieOptions
                {
                    Path = "/",
                    MaxAge = TimeSpan.FromSeconds(30),
                    SameSite = SameSiteMode.Strict,
                    Secure = context.Request.IsHttps,
                    HttpOnly = false, // the page reads it to open its socket
                });
            }

            return next(context);
        });
    }
}
