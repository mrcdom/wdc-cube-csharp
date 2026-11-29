namespace WdcStore.Presentation.Tests;

public sealed class SessionTests(StoreDatabaseFixture db) : SessionTestsBase(db), IClassFixture<StoreDatabaseFixture>;
