using WdcStore.Persistence;

namespace WdcStore.Presentation.Tests;

public sealed class StoreSqlServerFixture() : StoreDatabaseFixture(DatabaseProvider.SqlServer, "WDC_TEST_SQLSERVER");
