using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ProofStack.Infrastructure.Persistence;

/// <summary>Design-time factory so `dotnet ef migrations` / `database update` can build the
/// context without spinning up the full Web host. Reads ConnectionStrings__Default like the app
/// does, falling back to the docker compose default for local development.</summary>
public class ProofStackDbContextFactory : IDesignTimeDbContextFactory<ProofStackDbContext>
{
    public ProofStackDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Host=localhost;Port=5435;Database=herproof;Username=herproof;Password=dev_only_change_me";

        var optionsBuilder = new DbContextOptionsBuilder<ProofStackDbContext>();
        optionsBuilder.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();

        return new ProofStackDbContext(optionsBuilder.Options);
    }
}
