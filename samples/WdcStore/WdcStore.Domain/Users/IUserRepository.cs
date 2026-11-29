using Wdc.Domain;

namespace WdcStore.Domain.Users;

public interface IUserRepository : IRepository<User, UserCriteria, long>;
