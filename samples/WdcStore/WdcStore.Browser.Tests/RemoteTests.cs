extern alias RemoteHost;

namespace WdcStore.Browser.Tests;

/// <summary>Remote views: the presenters on the server, the screens in the browser over a socket.</summary>
public sealed class RemoteTests(StoreHost<RemoteHost::Program> host, ChromiumFixture chromium)
    : StoreFlowsTestsBase<RemoteHost::Program>(host, chromium);
