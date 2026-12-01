namespace Wdc.Domain;

/// <summary>An <see cref="IActorSource"/> whose actor is set by its owner (a login, a request, a test).</summary>
public sealed class ActorSource : IActorSource
{
    /// <summary>Creates the source with <paramref name="current"/> acting (nobody by default).</summary>
    public ActorSource(Actor? current = null) => Current = current;

    /// <inheritdoc/>
    public Actor? Current { get; set; }
}
