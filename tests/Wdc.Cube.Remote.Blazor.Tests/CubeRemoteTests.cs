using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Wdc.Cube.Blazor;
using Wdc.Cube.Remote.Conformance.Wire;

namespace Wdc.Cube.Remote.Blazor.Tests;

/// <summary>The page of a remote client, on Blazor's renderer.</summary>
public sealed class CubeRemoteTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public CubeRemoteTests()
    {
        _ctx.Services.AddCubeViews(_ => { });
        _ctx.Services.AddCubeRemoteClient(ConformanceWires.Catalog, o => o.NoSessionMessage = "Open it from its server.");
    }

    [Fact]
    public void APageWithoutASessionId_SaysWhereToOpenIt()
    {
        var module = _ctx.JSInterop.SetupModule("./_content/Wdc.Cube.Remote.Blazor/cube-remote.js");
        module.Setup<string?>("sessionId").SetResult(null);

        var page = _ctx.Render<CubeRemote>();

        page.WaitForAssertion(() => Assert.Equal("Open it from its server.", page.Find("[role=alert]").TextContent));
    }

    public void Dispose() => _ctx.Dispose();
}
