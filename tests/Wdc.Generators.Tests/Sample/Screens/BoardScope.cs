using Wdc.Cube;
using Wdc.Generators.Tests.Sample.Domain;

namespace Wdc.Generators.Tests.Sample.Screens;

public sealed record Badge(string Label, Message? Hint, Color Color);

public sealed class RowScope : Scope
{
    public string Label { get; set => Set(ref field, value); } = string.Empty;

    public long Amount { get; set => Set(ref field, value); }

    public Func<Task> OnRemove { get; set; } = ScopeActions.Unbound();

    public Func<double, Task> OnWeigh { get; set; } = ScopeActions.Unbound<double>();
}

/// <summary>A scope with every kind of field the wire carries.</summary>
public sealed class BoardScope : Scope
{
    public BoardScope() => Rows = new ScopeList<RowScope>(this, nameof(Rows));

    public string Title { get; set => Set(ref field, value); } = string.Empty;

    public string? Nickname { get; set => Set(ref field, value); }

    public int Count { get; set => Set(ref field, value); }

    public long Total { get; set => Set(ref field, value); }

    public double? Ratio { get; set => Set(ref field, value); }

    public decimal Price { get; set => Set(ref field, value); }

    public bool Done { get; set => Set(ref field, value); }

    public DateOnly? Since { get; set => Set(ref field, value); }

    public DateTimeOffset? Updated { get; set => Set(ref field, value); }

    public Color Color { get; set => Set(ref field, value); }

    public Message? Notice { get; set => Set(ref field, value); }

    public IReadOnlyList<string> Tags { get; set => Set(ref field, value); } = [];

    public IReadOnlyList<Message> Notes { get; set => Set(ref field, value); } = [];

    public Badge? Badge { get; set => Set(ref field, value); }

    public IReadOnlyList<Badge> Badges { get; set => Set(ref field, value); } = [];

    public Scope? Body { get; set => Set(ref field, value); }

    public RowScope? Selected { get; set => Set(ref field, value); }

    public ScopeList<RowScope> Rows { get; }

    /// <summary>Not described: it stays on the host.</summary>
    public string Password { get; set => Set(ref field, value); } = string.Empty;

    public Func<Task> OnRefresh { get; set; } = ScopeActions.Unbound();

    public Func<string, Task> OnRename { get; set; } = ScopeActions.Unbound<string>();

    public Func<string, string, Task> OnSignIn { get; set; } = ScopeActions.Unbound<string, string>();

    public Func<long, int, bool, Task> OnMove { get; set; } = ScopeActions.Unbound<long, int, bool>();
}
