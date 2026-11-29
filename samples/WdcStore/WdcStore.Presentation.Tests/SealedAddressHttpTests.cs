namespace WdcStore.Presentation.Tests;

/// <summary>The same, with the key coming from the server's login.</summary>
public sealed class SealedAddressHttpTests(StoreHttpFixture db) : SealedAddressTestsBase(db), IClassFixture<StoreHttpFixture>;
