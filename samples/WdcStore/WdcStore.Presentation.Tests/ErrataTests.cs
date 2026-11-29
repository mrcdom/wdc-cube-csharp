namespace WdcStore.Presentation.Tests;

/// <summary>The errata in process, as Blazor Server runs it.</summary>
public sealed class ErrataTests(StoreDatabaseFixture db) : ErrataTestsBase(db), IClassFixture<StoreDatabaseFixture>;
