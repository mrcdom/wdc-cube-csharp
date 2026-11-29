using System.Collections;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Wdc.Generators.Analyzer;

// What the generators carry between their steps: values only, compared by content, so an edit elsewhere in the
// project does not generate again.

internal readonly struct EquatableArray<T>(ImmutableArray<T> items) : IEquatable<EquatableArray<T>>, IEnumerable<T>
    where T : IEquatable<T>
{
    private readonly ImmutableArray<T> _items = items;

    private ImmutableArray<T> Items => _items.IsDefault ? ImmutableArray<T>.Empty : _items;

    public int Count => Items.Length;

    public bool Equals(EquatableArray<T> other) => Items.SequenceEqual(other.Items);

    public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

    public override int GetHashCode() => Items.Aggregate(17, (hash, item) => unchecked((hash * 31) + item.GetHashCode()));

    public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)Items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

internal static class EquatableArray
{
    public static EquatableArray<T> Of<T>(IEnumerable<T> items)
        where T : IEquatable<T> => new(items.ToImmutableArray());
}

internal sealed record DiagnosticInfo(DiagnosticDescriptor Descriptor, string Path, TextSpan Span, LinePositionSpan Lines,
    EquatableArray<string> Arguments)
{
    public static DiagnosticInfo Of(DiagnosticDescriptor descriptor, ISymbol? symbol, params string[] arguments)
    {
        var location = symbol?.Locations.FirstOrDefault(l => l.IsInSource);
        return new DiagnosticInfo(descriptor, location?.SourceTree?.FilePath ?? string.Empty, location?.SourceSpan ?? default,
            location?.GetLineSpan().Span ?? default, EquatableArray.Of(arguments));
    }

    public Diagnostic Create() => Diagnostic.Create(Descriptor,
        Path.Length == 0 ? Location.None : Location.Create(Path, Span, Lines), Arguments.Cast<object>().ToArray());
}

/// <summary>A generated file, or the reasons it was not generated.</summary>
internal sealed record Output(string? HintName, string? Source, EquatableArray<DiagnosticInfo> Diagnostics)
{
    public static void Add(SourceProductionContext context, Output output)
    {
        foreach (var diagnostic in output.Diagnostics)
        {
            context.ReportDiagnostic(diagnostic.Create());
        }

        if (output.Source is not null)
        {
            context.AddSource(output.HintName!, output.Source);
        }
    }
}

internal sealed record Pair(string Key, string Value);
