using Wdc.Rest.Client;
using WdcStore.Domain.Users;

namespace WdcStore.Client;

public sealed class RemoteUserRepository(RestClient client)
    : RemoteRepository<User, UserCriteria, long>(client, "/api/repo/user", User.Model, () => new UserCriteria()), IUserRepository;
