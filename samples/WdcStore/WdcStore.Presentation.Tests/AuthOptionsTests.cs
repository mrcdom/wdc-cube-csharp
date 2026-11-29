using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using WdcStore.Server;

namespace WdcStore.Presentation.Tests;

/// <summary>The server's keys: required outside development.</summary>
public sealed class AuthOptionsTests
{
    private static readonly string s_key = Convert.ToBase64String(new byte[32]);

    [Theory]
    [InlineData("Store:Jwt:Key", "Store:History:Key")]
    [InlineData("Store:History:Key", "Store:Jwt:Key")]
    public void OutsideDevelopment_AMissingKey_StopsTheServer(string missing, string present)
    {
        var configuration = Configuration((present, s_key));
        var failure = Assert.Throws<InvalidOperationException>(() =>
            StoreApi.AuthOptions(configuration, new HostEnvironment(Environments.Production), NullLogger.Instance));
        Assert.Contains(missing, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OutsideDevelopment_TheConfiguredKeysAreUsed()
    {
        var jwt = Convert.ToBase64String(Enumerable.Repeat((byte)1, 32).ToArray());
        var options = StoreApi.AuthOptions(Configuration(("Store:Jwt:Key", jwt), ("Store:History:Key", s_key)),
            new HostEnvironment(Environments.Production), NullLogger.Instance);
        Assert.Equal(jwt, Convert.ToBase64String(options.Key));
        Assert.Equal(s_key, Convert.ToBase64String(options.HistoryMasterKey));
    }

    [Fact]
    public void InDevelopment_RandomKeysAreUsed()
    {
        var environment = new HostEnvironment(Environments.Development);
        var first = StoreApi.AuthOptions(Configuration(), environment, NullLogger.Instance);
        var second = StoreApi.AuthOptions(Configuration(), environment, NullLogger.Instance);
        Assert.Equal(32, first.Key.Length);
        Assert.NotEqual(first.Key, second.Key);
    }

    private static IConfiguration Configuration(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => KeyValuePair.Create(v.Key, (string?)v.Value)))
            .Build();

    private sealed class HostEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;

        public string ApplicationName { get; set; } = "WdcStore.Server";

        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
