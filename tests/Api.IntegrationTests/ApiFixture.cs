using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Xunit;

namespace Api.IntegrationTests;

/// <summary>The real API on a real PostgreSQL. Each test class gets its own empty database.</summary>
public sealed class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public async ValueTask InitializeAsync() => await _postgres.StartAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development"); // applies the migrations at startup
        builder.UseSetting("ConnectionStrings:coachdb", _postgres.GetConnectionString());
        builder.UseSetting("Library:Account", ""); // the practice army, on every computer
        builder.UseSetting("Library:Folder", "");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
