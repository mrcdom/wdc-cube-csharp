namespace WdcStore.Presentation.Tests;

/// <summary>The same errata through the WdcStore server, with the JWT login.</summary>
public sealed class ErrataHttpTests(StoreHttpFixture db) : ErrataTestsBase(db), IClassFixture<StoreHttpFixture>;
