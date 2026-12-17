using BlindSystem.Infrastructure.Data.DBContext;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Smart_Blind_System;

namespace SmartBlindSystem.Tests.Integration;

public sealed class IntegrationTestApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public IntegrationTestApplicationFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWT:Key"] = "integration-test-key-with-at-least-32-characters",
                ["JWT:Issuer"] = "SmartBlindSystem.IntegrationTests",
                ["JWT:ValidAudience"] = "SmartBlindSystem.IntegrationTests",
                ["JWT:DurationInDays"] = "1",
                ["Google:ClientId"] = "integration-test-client",
                ["Google:ClientSecret"] = "integration-test-secret"
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<BlindSystemDbContext>>();
            services.RemoveAll<BlindSystemDbContext>();
            services.AddDbContext<BlindSystemDbContext>(options => options.UseSqlite(_connection));
        });
    }

    public async Task InitializeDatabaseAsync()
    {
        using var client = CreateClient();
        await using var scope = Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<BlindSystemDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
