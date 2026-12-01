// Generated from WdcStore.Generators/Metadata/entities/User.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Domain;

namespace WdcStore.Domain.Users;

public sealed class User : IKeyedEntity
{
    public static readonly EntityModel<User> Model = EntityModel.For(() => new User())
        .Key(ValueKinds.Int64, "id", u => u.Id, (u, value) => u.Id = value)
        .Field(ValueKinds.String, "userName", u => u.UserName, (u, value) => u.UserName = value)
        .Field(ValueKinds.String, "password", u => u.Password, (u, value) => u.Password = value, inDefaultProjection: false)
        .Field(ValueKinds.String, "name", u => u.Name, (u, value) => u.Name = value)
        .Field(ValueKinds.String, "roles", u => u.Roles, (u, value) => u.Roles = value)
        .Build();

    public long? Id { get; set; }

    /// <summary>The login.</summary>
    public string? UserName { get; set; }

    /// <summary>The password hash (<see cref="PasswordHash"/>). Never in the default projection.</summary>
    public string? Password { get; set; }

    /// <summary>The display name.</summary>
    public string? Name { get; set; }

    /// <summary>Comma-separated <see cref="Role"/> names.</summary>
    public string? Roles { get; set; }

    object? IKeyedEntity.Key => Id;

    // <custom-code>
    // </custom-code>
}
