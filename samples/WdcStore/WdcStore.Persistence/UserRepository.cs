// Generated from WdcStore.Generators/Metadata/entities/User.json: change the description there.
// In this file, only the custom area is kept.
using Wdc.Persistence;
using WdcStore.Domain.Users;

namespace WdcStore.Persistence;

/// <summary>Users: their table and their criteria. The password is a column, never a criterion.</summary>
public sealed class UserRepository(Database database)
    : SqlRepository<User, UserCriteria, long>(database, Mapping), IUserRepository
{
    /// <summary>How a user is stored; every relation that reaches a user uses it (and its conditions).</summary>
    public static readonly EntityMapping<User> Mapping = EntityMapping.For(User.Model, "user_account", "us")
        .Key("id", generated: true)
        .Column("userName", "user_name")
        .Column("password")
        .Column("name")
        .Column("roles")
        .Conditions<UserCriteria>(Conditions)
        .Ordering<UserOrderBy>(order => order switch
        {
            UserOrderBy.NewestFirst => [SortSpec.Desc("id")],
            UserOrderBy.NameAToZ => [SortSpec.Asc("name")],
            UserOrderBy.LoginAToZ => [SortSpec.Asc("user_name")],
            _ => [SortSpec.Asc("id")], // OldestFirst
        })
        .Build();

    /// <summary>The criteria of User as SQL conditions on its table.</summary>
    private static ISqlFragment? Conditions(UserCriteria criteria, FilterContext context) => Sql.And([
        context.Translate("id", criteria.UserId),
        context.Translate("user_name", criteria.UserName),
        context.Translate("name", criteria.Name),
        context.Translate("roles", criteria.Roles),
        context.AnyOf(criteria.AnyOf, group => Conditions(group, context)),
    ]);

    // <custom-code>
    // </custom-code>
}
