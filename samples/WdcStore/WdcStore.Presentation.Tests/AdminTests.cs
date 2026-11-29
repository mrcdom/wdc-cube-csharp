namespace WdcStore.Presentation.Tests;

public sealed class AdminTests(StoreDatabaseFixture db) : AdminTestsBase(db), IClassFixture<StoreDatabaseFixture>;
