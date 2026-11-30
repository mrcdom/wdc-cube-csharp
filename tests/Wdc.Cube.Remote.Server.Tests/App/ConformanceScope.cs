using Wdc.Cube;

namespace Wdc.Cube.Remote.Server.Tests.App;

/// <summary>A row: its label, and event 1, which removes it.</summary>
public sealed class ConformanceRowScope : Scope
{
    public string Label { get; set => Set(ref field, value); } = string.Empty;

    public Func<Task> OnRemove { get; set; } = ScopeActions.Unbound();
}

/// <summary>The root of the conformance application: a count (event 1 adds one) and rows (event 2 adds one).</summary>
public sealed class ConformanceScope : Scope
{
    public ConformanceScope() => Rows = new ScopeList<ConformanceRowScope>(this, nameof(Rows));

    public int Count { get; set => Set(ref field, value); }

    public ScopeList<ConformanceRowScope> Rows { get; }

    public Func<Task> OnIncrement { get; set; } = ScopeActions.Unbound();

    public Func<string, Task> OnAdd { get; set; } = ScopeActions.Unbound<string>();
}
