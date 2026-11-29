using Wdc.Generators;
using Wdc.Persistence;
using WdcStore.Domain.Users;

namespace WdcStore.Persistence;

/// <summary>Users: their table and their criteria. The password is a column, never a criterion.</summary>
[SqlTable(typeof(User), "user_account", "us", GeneratedKey = true)]
public sealed partial class UserRepository(Database database)
    : SqlRepository<User, UserCriteria, long>(database, Mapping), IUserRepository
{
    private static partial IReadOnlyList<SortSpec> Sorting(UserOrderBy order) => order switch
    {
        UserOrderBy.NewestFirst => [SortSpec.Desc("id")],
        UserOrderBy.NameAToZ => [SortSpec.Asc("name")],
        UserOrderBy.LoginAToZ => [SortSpec.Asc("user_name")],
        _ => [SortSpec.Asc("id")],
    };
}
