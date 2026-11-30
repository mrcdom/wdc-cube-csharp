extern alias ServerHost;

namespace WdcStore.Browser.Tests;

/// <summary>The WebAssembly app, served by the REST server it talks to.</summary>
public sealed class WasmTests(StoreHost<ServerHost::Program> host, ChromiumFixture chromium)
    : StoreFlowsTestsBase<ServerHost::Program>(host, chromium);
