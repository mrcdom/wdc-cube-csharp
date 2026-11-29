namespace WdcStore.Presentation.Tests;

/// <summary>The login's tables on SQL Server.</summary>
public sealed class SecurityStoreSqlServerTests(StoreSqlServerFixture db) : SecurityStoreTestsBase(db), IClassFixture<StoreSqlServerFixture>;
