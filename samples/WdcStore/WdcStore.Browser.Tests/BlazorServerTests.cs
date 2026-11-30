extern alias BlazorHost;

namespace WdcStore.Browser.Tests;

/// <summary>Blazor Server: the views on the server, over the circuit.</summary>
public sealed class BlazorServerTests(StoreHost<BlazorHost::Program> host, ChromiumFixture chromium)
    : StoreFlowsTestsBase<BlazorHost::Program>(host, chromium);
