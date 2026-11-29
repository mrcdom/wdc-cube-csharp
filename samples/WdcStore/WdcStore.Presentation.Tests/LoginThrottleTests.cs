namespace WdcStore.Presentation.Tests;

/// <summary>The login's limit with the users checked in this process (as Blazor Server does).</summary>
public sealed class LoginThrottleTests(StoreDatabaseFixture db) : LoginThrottleTestsBase(db), IClassFixture<StoreDatabaseFixture>;
