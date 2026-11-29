namespace WdcStore.Presentation.Tests;

/// <summary>The same, with the repositories and the login through the WdcStore server.</summary>
public sealed class AdminHttpTests(StoreHttpFixture db) : AdminTestsBase(db), IClassFixture<StoreHttpFixture>;
