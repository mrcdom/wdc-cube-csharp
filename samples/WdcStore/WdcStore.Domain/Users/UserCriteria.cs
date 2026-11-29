using Wdc.Domain;

namespace WdcStore.Domain.Users;

public sealed partial class UserCriteria : Criteria<UserCriteria, User, UserOrderBy>
{
    public partial ComparableCriterion<UserCriteria, long?> UserId { get; }

    /// <summary>The login. The password is deliberately not a criterion.</summary>
    public partial TextCriterion<UserCriteria> UserName { get; }

    public partial TextCriterion<UserCriteria> Name { get; }

    public partial TextCriterion<UserCriteria> Roles { get; }
}
