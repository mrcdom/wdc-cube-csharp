namespace WdcStore.Presentation.Tests;

public sealed class HomeTests(StoreDatabaseFixture db) : HomeTestsBase(db), IClassFixture<StoreDatabaseFixture>;
