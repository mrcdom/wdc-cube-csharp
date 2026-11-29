namespace WdcStore.Presentation.Tests;

/// <summary>The same, with the repositories and the login through the WdcStore server.</summary>
public sealed class SessionHttpTests(StoreHttpFixture db) : SessionTestsBase(db), IClassFixture<StoreHttpFixture>;
