namespace Wdc.Generators;

// The parts of a described entity.

internal abstract record Member(string Name, string? Doc);

internal record ScalarMember(string Name, FieldType Type, string Column, bool InDefaultProjection, string? Doc)
    : Member(Name, Doc);

internal sealed record KeyMember(string Name, FieldType Type, string Column, bool Generated, string? Doc)
    : ScalarMember(Name, Type, Column, true, Doc);

internal sealed record ReferenceMember(string Name, string Target, string Column, string? Doc) : Member(Name, Doc);

internal sealed record CollectionMember(string Name, string Target, string Column, bool CascadeDelete, string? Doc)
    : Member(Name, Doc);

/// <summary>Over a field (<see cref="On"/>), or written by hand (<see cref="CustomType"/>).</summary>
internal sealed record FilterMember(string Name, Match Match, string? On, FieldType? CustomType, string? Doc);

internal sealed record OrderingMember(string Name, IReadOnlyList<SortColumn> Columns);
