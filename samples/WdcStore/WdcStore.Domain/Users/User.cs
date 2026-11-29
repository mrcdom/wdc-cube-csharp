using Wdc.Generators;

namespace WdcStore.Domain.Users;

[Entity(OutOfDefaultProjection = [nameof(Password)])]
public sealed partial class User
{
    public long? Id { get; set; }

    /// <summary>The login.</summary>
    public string? UserName { get; set; }

    /// <summary>The password hash (<see cref="PasswordHash"/>). Never in the default projection.</summary>
    public string? Password { get; set; }

    /// <summary>The display name.</summary>
    public string? Name { get; set; }

    /// <summary>Comma-separated <see cref="Role"/> names.</summary>
    public string? Roles { get; set; }
}
