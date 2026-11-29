namespace WdcStore.Presentation.Tests;

/// <summary>The login's tables on PostgreSQL.</summary>
public sealed class SecurityStoreTests(StoreDatabaseFixture db) : SecurityStoreTestsBase(db), IClassFixture<StoreDatabaseFixture>;
