namespace WdcStore.Presentation.Tests;

/// <summary>The same through the WdcStore server: a 429 with <c>Retry-After</c>.</summary>
public sealed class LoginThrottleHttpTests(StoreHttpFixture db) : LoginThrottleTestsBase(db), IClassFixture<StoreHttpFixture>;
