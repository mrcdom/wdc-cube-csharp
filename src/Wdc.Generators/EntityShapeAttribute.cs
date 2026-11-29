using System.ComponentModel;

namespace Wdc.Generators;

/// <summary>
/// Written by the generator on an entity: its fields, one per entry, for a project that maps the entity and sees only
/// its compiled form. Not meant to be written by hand.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class EntityShapeAttribute(params string[] fields) : Attribute
{
    /// <summary>Each as <c>Property|kind</c>, with the child entity's type for a reference or a collection.</summary>
    public string[] Fields { get; } = fields;
}
