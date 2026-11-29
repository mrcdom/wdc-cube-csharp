namespace WdcStore.Presentation.Tests;

public sealed class SealedAddressTests(StoreDatabaseFixture db) : SealedAddressTestsBase(db), IClassFixture<StoreDatabaseFixture>;
