namespace WdcStore.Presentation.Tests;

public sealed class BuyingTests(StoreDatabaseFixture db) : BuyingTestsBase(db), IClassFixture<StoreDatabaseFixture>;
