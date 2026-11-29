namespace WdcStore.Presentation.Tests;

/// <summary>The same rules through the WdcStore server, with the JWT login.</summary>
public sealed class SecurityHttpTests(StoreHttpFixture db) : SecurityTestsBase(db), IClassFixture<StoreHttpFixture>;
