namespace Wdc.Generators;

/// <summary>
/// A kind of scope, as it travels: its fields, its child views and its events. The scope itself is written by hand;
/// its wire is generated from this, and does not compile when the two disagree.
/// </summary>
public sealed class ScopeDefinition
{
    private readonly List<WireMember> _members = [];
    private readonly List<WireAction> _actions = [];
    private readonly List<string> _usings = [];

    internal ScopeDefinition(string name, string vid, string @namespace)
    {
        Name = name;
        Vid = vid;
        Namespace = @namespace;
    }

    internal string Name { get; }

    internal string Vid { get; }

    internal string Namespace { get; }

    internal IReadOnlyList<WireMember> Members => _members;

    internal IReadOnlyList<WireAction> Actions => _actions;

    internal IReadOnlyList<string> Usings => _usings;

    /// <summary>A field of the scope (a property with <c>Set</c>), sent by its name in camel case.</summary>
    public ScopeDefinition Field(string name, WireType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        _members.Add(new WireField(Check(name), type));
        return this;
    }

    /// <summary>
    /// A child scope, drawn by a view of its own: of the scope <paramref name="of"/>, or any scope
    /// (<c>Scope?</c>) when omitted.
    /// </summary>
    public ScopeDefinition View(string name, string? of = null)
    {
        _members.Add(new WireView(Check(name), of));
        return this;
    }

    /// <summary>A list of child scopes (<c>ScopeList&lt;T&gt;</c>), each drawn by a view of its own.</summary>
    public ScopeDefinition Views(string name, string of)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(of);
        _members.Add(new WireViews(Check(name), of));
        return this;
    }

    /// <summary>
    /// An action of the scope that the client sends as the event <paramref name="code"/>, with its arguments in the
    /// form, in order. The presenter binds it with the same code: <c>Action(code, FormParam..., handler)</c>.
    /// </summary>
    public ScopeDefinition Action(string name, int code, params Param[] parameters)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(parameters);
        _actions.Add(new WireAction(name, code, parameters));
        return this;
    }

    /// <summary>A namespace the custom area needs.</summary>
    public ScopeDefinition Using(string @namespace)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(@namespace);
        _usings.Add(@namespace);
        return this;
    }

    private static string Check(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return name;
    }
}
