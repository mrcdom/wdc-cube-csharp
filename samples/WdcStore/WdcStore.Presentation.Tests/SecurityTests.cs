namespace WdcStore.Presentation.Tests;

/// <summary>The rules in process, as Blazor Server runs them: the repositories protected for the session's actor.</summary>
public sealed class SecurityTests(StoreDatabaseFixture db) : SecurityTestsBase(db), IClassFixture<StoreDatabaseFixture>;
