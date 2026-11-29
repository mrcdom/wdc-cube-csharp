using Microsoft.CodeAnalysis;

namespace Wdc.Generators.Analyzer;

internal static class Diagnostics
{
    public static readonly DiagnosticDescriptor NotPartial = Error("WDCG001", "The class must be partial",
        "'{0}' must be a partial class, not nested and not generic, to be generated into");

    public static readonly DiagnosticDescriptor UnsupportedType = Error("WDCG002", "Unsupported field type",
        "'{0}' has no field type: use a nullable scalar, an entity, a List<> of an entity, or list it in [Entity(Ignore)]");

    public static readonly DiagnosticDescriptor NoKey = Error("WDCG003", "The entity has no key",
        "'{0}' has no key: declare a property Id, or name one in [Entity(Key)]");

    public static readonly DiagnosticDescriptor UnknownName = Error("WDCG004", "Unknown name",
        "'{0}' names '{1}', which is not one of its {2}");

    public static readonly DiagnosticDescriptor NotNullable = Error("WDCG005", "A field must be nullable",
        "'{0}' must be nullable: a field left out of a projection is null");

    public static readonly DiagnosticDescriptor HandWrittenStorage = new("WDCG006", "Not taken as a field",
        "'{0}' is not a field: it keeps its value in a private field written by hand. Use the 'field' keyword, or list it in [Entity(Ignore)].",
        "Wdc.Generators", DiagnosticSeverity.Warning, true);

    public static readonly DiagnosticDescriptor Inheritance = Error("WDCG007", "Inheritance is not supported",
        "'{0}' derives from a class: an [Entity] declares all its fields itself");

    public static readonly DiagnosticDescriptor HasConstructor = Error("WDCG008", "The criteria declares a constructor",
        "'{0}' has partial criteria, which the generated constructor creates: remove its constructor");

    public static readonly DiagnosticDescriptor CriterionType = Error("WDCG009", "Unsupported criterion type",
        "'{0}' must be a TextCriterion, a ComparableCriterion or a Criterion of a nullable scalar, with only a getter");

    public static readonly DiagnosticDescriptor NotARepository = Error("WDCG010", "Not a repository of the entity",
        "'{0}' must be a partial SqlRepository of '{1}' to have its mapping generated");

    public static readonly DiagnosticDescriptor NotGenerated = Error("WDCG011", "The entity has no generated model",
        "'{0}' must be marked [Entity] for its mapping to be generated");

    public static readonly DiagnosticDescriptor UnmappedRelation = Error("WDCG012", "Relation not mapped",
        "'{0}' does not say how '{1}' is stored: add [{2}(nameof(...), \"column\")]");

    public static readonly DiagnosticDescriptor ChildRepository = Error("WDCG013", "No single repository for the child",
        "'{0}': {1} repositories map '{2}'; name one in the attribute's Repository");

    public static readonly DiagnosticDescriptor ChildCriteria = Error("WDCG014", "Several criteria for the child",
        "'{0}': more than one class filters '{1}'; name one in its [Entity(Criteria)]");

    private static DiagnosticDescriptor Error(string id, string title, string message) =>
        new(id, title, message, "Wdc.Generators", DiagnosticSeverity.Error, true);
}
