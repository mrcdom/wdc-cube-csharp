namespace Wdc.Cube.Remote;

/// <summary>
/// How a kind of scope travels between a remote host and its client: the id of the component that draws it (its vid),
/// its fields on the wire and its events. Written by <c>Wdc.Generators</c> from a description; see
/// <see cref="ScopeWire{TScope}"/>.
/// </summary>
public interface IScopeWire
{
    /// <summary>The id of the client component that draws this kind of scope: 12 hex digits.</summary>
    string Vid { get; }

    /// <summary>The scope type this wire carries.</summary>
    Type ScopeType { get; }

    /// <summary>The events the client sends, with the form of each.</summary>
    IReadOnlyList<WireEvent> Events { get; }

    /// <summary>A new scope, on the client, for a view the host made.</summary>
    Scope Create();

    /// <summary>The host writes the fields of <paramref name="scope"/>.</summary>
    void Write(Scope scope, ScopeWriter json);

    /// <summary>The client reads the fields into <paramref name="scope"/>.</summary>
    void Read(Scope scope, ScopeReader json);

    /// <summary>The client binds the actions of <paramref name="scope"/> to the events its view sends.</summary>
    void Bind(Scope scope, IRemoteView view);
}
