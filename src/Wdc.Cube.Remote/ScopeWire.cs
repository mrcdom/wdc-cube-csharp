namespace Wdc.Cube.Remote;

/// <summary>The wire of the scopes of type <typeparamref name="TScope"/> (see <see cref="IScopeWire"/>).</summary>
public abstract class ScopeWire<TScope> : IScopeWire
    where TScope : Scope
{
    /// <inheritdoc/>
    public abstract string Vid { get; }

    /// <inheritdoc/>
    public Type ScopeType => typeof(TScope);

    /// <inheritdoc/>
    public abstract IReadOnlyList<WireEvent> Events { get; }

    /// <inheritdoc cref="IScopeWire.Create"/>
    public abstract TScope Create();

    /// <inheritdoc cref="IScopeWire.Write"/>
    public abstract void Write(TScope scope, ScopeWriter json);

    /// <inheritdoc cref="IScopeWire.Read"/>
    public abstract void Read(TScope scope, ScopeReader json);

    /// <inheritdoc cref="IScopeWire.Bind"/>
    public abstract void Bind(TScope scope, IRemoteView view);

    Scope IScopeWire.Create() => Create();

    void IScopeWire.Write(Scope scope, ScopeWriter json) => Write((TScope)scope, json);

    void IScopeWire.Read(Scope scope, ScopeReader json) => Read((TScope)scope, json);

    void IScopeWire.Bind(Scope scope, IRemoteView view) => Bind((TScope)scope, view);
}
