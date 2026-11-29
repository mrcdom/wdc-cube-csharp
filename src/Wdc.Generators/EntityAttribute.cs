namespace Wdc.Generators;

/// <summary>
/// Generates <c>static EntityModel&lt;T&gt; Model</c> for a partial class, and <c>IKeyedEntity</c> by its key.
/// </summary>
/// <remarks>
/// A field is a public property with a getter and a setter that holds its own value (automatic, or using
/// <c>field</c>). A property computed from others, such as <c>UserId => User?.Id</c>, is not a field.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class EntityAttribute : Attribute
{
    /// <summary>The key property; <c>Id</c> when not given.</summary>
    public string? Key { get; set; }

    /// <summary>Fields fetched only when a projection asks for them. A <c>byte[]</c> field is always one of them.</summary>
    public string[] OutOfDefaultProjection { get; set; } = [];

    /// <summary>Properties that are not fields.</summary>
    public string[] Ignore { get; set; } = [];

    /// <summary>
    /// The criteria a projection of a collection of this entity may carry, when more than one class filters it.
    /// </summary>
    public Type? Criteria { get; set; }
}
