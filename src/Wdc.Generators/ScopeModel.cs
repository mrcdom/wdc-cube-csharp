namespace Wdc.Generators;

/// <summary>
/// How the scopes of an application travel to the client of a remote host, described in code, and the writer of their
/// wires: for each scope, a class that writes it as JSON (on the host), reads it back into the same scope class and
/// binds its actions to events (on the client), and lists its events; and a catalog of them all.
/// </summary>
/// <remarks>
/// The scopes are written by hand. A wire repeats their fields and actions, and does not compile when they disagree;
/// the codes of the events are also in the presenters, and <c>WireCheck</c> compares them in a test.
/// </remarks>
public sealed class ScopeModel
{
    private readonly List<ScopeDefinition> _scopes = [];
    private readonly List<ValueDefinition> _values = [];

    /// <summary>
    /// Adds the scope <paramref name="name"/> of <paramref name="namespace"/>, drawn on the client by the component
    /// <paramref name="vid"/> (12 hex digits, lowercase).
    /// </summary>
    public ScopeDefinition Scope(string name, string vid, string @namespace)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(@namespace);
        if (vid is null || vid.Length != 12 || !vid.All(char.IsAsciiHexDigitLower))
        {
            throw new ModelException($"The vid of {name} must be 12 hex digits, lowercase: '{vid}'.");
        }

        var scope = new ScopeDefinition(name, vid, @namespace);
        _scopes.Add(scope);
        return scope;
    }

    /// <summary>Adds the value <paramref name="name"/> of <paramref name="namespace"/> (a record a scope holds).</summary>
    public ValueDefinition Value(string name, string @namespace)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(@namespace);
        var value = new ValueDefinition(name, @namespace);
        _values.Add(value);
        return value;
    }

    /// <summary>
    /// The files of the wires, with what their custom areas hold in the files <paramref name="read"/> gives (by path;
    /// <see langword="null"/> when there is none). Nothing is written.
    /// </summary>
    public IReadOnlyList<GeneratedFile> Render(WireLayout layout, Func<string, string?> read)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(read);
        Validate();

        var writer = new WireWriter(this, layout, CodeFiles.Header(layout.Source));
        var files = new List<GeneratedFile>();
        foreach (var value in _values)
        {
            Add($"{value.Name}Wire.cs", kept => writer.Value(value, kept));
        }

        foreach (var scope in _scopes)
        {
            Add($"{scope.Name}Wire.cs", kept => writer.Scope(scope, kept));
        }

        Add($"{layout.Catalog}.cs", writer.Catalog);
        return files;

        void Add(string file, Func<IReadOnlyList<string>, string> render)
        {
            var path = Path.Combine(layout.Directory, file);
            files.Add(new GeneratedFile(path, render(CodeFiles.Kept(path, read))));
        }
    }

    /// <summary>Renders over the files on disk and writes those that changed, whose paths it returns.</summary>
    public IReadOnlyList<string> Write(WireLayout layout) =>
        CodeFiles.Write(Render(layout, path => File.Exists(path) ? File.ReadAllText(path) : null));

    internal IReadOnlyList<ScopeDefinition> Scopes => _scopes;

    internal ScopeDefinition FindScope(string name) =>
        _scopes.FirstOrDefault(s => s.Name == name) ?? throw new ModelException($"No scope named {name} is described.");

    internal ValueDefinition FindValue(string name) =>
        _values.FirstOrDefault(v => v.Name == name) ?? throw new ModelException($"No value named {name} is described.");

    private void Validate()
    {
        Unique("scope", _scopes.Select(s => s.Name).Concat(_values.Select(v => v.Name)));
        Unique("vid", _scopes.Select(s => s.Vid));
        foreach (var scope in _scopes)
        {
            Unique($"field of {scope.Name}", scope.Members.Select(m => m.Name));
            Unique($"action of {scope.Name}", scope.Actions.Select(a => a.Name));
            Unique($"event code of {scope.Name}", scope.Actions.Select(a => a.Code.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            if (scope.Members.FirstOrDefault(m => m.WireName == "id") is { } id)
            {
                throw new ModelException($"{scope.Name}.{id.Name} would go as \"id\", the id of the view: name it otherwise.");
            }

            foreach (var member in scope.Members)
            {
                switch (member)
                {
                    case WireField field:
                        CheckType(field.Type);
                        break;
                    case WireView { Of: { } of }:
                        FindScope(of);
                        break;
                    case WireViews views:
                        FindScope(views.Of);
                        break;
                }
            }

            foreach (var action in scope.Actions)
            {
                Unique($"form value of {scope.Name}.{action.Name}", action.Parameters.Select(p => p.Name));
            }
        }

        foreach (var value in _values)
        {
            Unique($"field of {value.Name}", value.Fields.Select(f => f.Name));
            foreach (var field in value.Fields)
            {
                CheckType(field.Type);
            }
        }
    }

    private void CheckType(WireType type)
    {
        if (type.Kind == WireKind.Value)
        {
            FindValue(type.TypeName);
        }
        else if (type.Element is { } element)
        {
            CheckType(element);
        }
    }

    private static void Unique(string what, IEnumerable<string> names)
    {
        if (names.GroupBy(n => n, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is { } repeated)
        {
            throw new ModelException($"The {what} {repeated.Key} is described twice.");
        }
    }
}
