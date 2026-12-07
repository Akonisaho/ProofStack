using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using ProofStack.Infrastructure.Persistence;

namespace ProofStack.Integration.Tests;

/// <summary>Every test class that needs the web host joins this collection instead of using
/// IClassFixture directly, so they share one ProofStackWebApplicationFactory and never spin up two
/// in parallel — doing that triggers a known flaky WebApplicationFactory host-resolution race
/// ("entry point exited without ever building an IHost") when two instances of the same
/// WebApplicationFactory&lt;Program&gt; build concurrently on different xUnit threads.</summary>
[CollectionDefinition(Name)]
public class WebAppFactoryCollection : ICollectionFixture<ProofStackWebApplicationFactory>
{
    public const string Name = "WebAppFactory";
}

public class ProofStackWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ProofStackDbContext>>();
            services.AddDbContext<ProofStackDbContext>(options => options.UseInMemoryDatabase(_databaseName));

            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultScheme = TestAuthHandler.SchemeName;
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                options.DefaultForbidScheme = TestAuthHandler.SchemeName;
            });
        });

        builder.UseEnvironment("Testing");
    }
}
