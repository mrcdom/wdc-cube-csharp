namespace Wdc.Domain;

/// <summary>
/// Who is acting: an identifier and the roles, as the application writes them. The framework only
/// compares them; what a role may do is the application's policies.
/// </summary>
public sealed class Actor
{
    /// <summary>Creates the actor <paramref name="id"/> with its roles.</summary>
    public Actor(string id, IEnumerable<string> roles)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(roles);
        Id = id;
        Roles = new HashSet<string>(roles, StringComparer.Ordinal);
    }

    /// <summary>The identifier, as the application writes it (a login, a user key).</summary>
    public string Id { get; }

    /// <summary>The roles, compared by ordinal.</summary>
    public IReadOnlySet<string> Roles { get; }

    /// <summary>Whether the actor has <paramref name="role"/>.</summary>
    public bool HasRole(string role) => Roles.Contains(role);

    /// <summary>The identifier and the roles, for logs.</summary>
    public override string ToString() => $"{Id} [{string.Join(", ", Roles)}]";
}
