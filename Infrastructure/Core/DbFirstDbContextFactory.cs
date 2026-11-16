using Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Core;

// Design-time factory for DbFirstDbContext (only used by dotnet-ef tooling).
// EF tooling does not run Program.cs for this context, so configuration is loaded explicitly here,
// in the same order as the ApiServer host: appsettings.json -> appsettings.<Env>.json -> User Secrets
// (shared UserSecretsId, see Infrastructure.csproj / ApiServer.csproj) -> environment variables.
public class DbFirstDbContextFactory : IDesignTimeDbContextFactory<DbFirstDbContext>
{
    private const string ConnectionStringName = "DefaultConnectionV2";

    public DbFirstDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                          ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                          ?? "Development";

        var apiServerDirectory = FindApiServerDirectory();

        var configuration = new ConfigurationBuilder()
            .SetBasePath(apiServerDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddUserSecrets(typeof(DbFirstDbContextFactory).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"[DesignTime] ConnectionStrings:{ConnectionStringName} is not configured (environment '{environment}', " +
                $"settings folder '{apiServerDirectory}'). Set it in ApiServer/appsettings.json.");
        }

        Console.WriteLine($"[DesignTime] DbFirstDbContext: environment '{environment}', settings folder '{apiServerDirectory}'.");

        var optionsBuilder = new DbContextOptionsBuilder<DbFirstDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new DbFirstDbContext(optionsBuilder.Options);
    }

    // dotnet-ef may run from the solution folder, ApiServer/ or Infrastructure/; locate ApiServer's appsettings.json.
    private static string FindApiServerDirectory()
    {
        var current = Directory.GetCurrentDirectory();
        string[] candidates =
        {
            current,
            Path.Combine(current, "ApiServer"),
            Path.Combine(current, "..", "ApiServer"),
            AppContext.BaseDirectory,
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(Path.Combine(candidate, "appsettings.json")))
                return Path.GetFullPath(candidate);
        }

        throw new InvalidOperationException(
            $"[DesignTime] Could not find ApiServer/appsettings.json from '{current}'. Run dotnet-ef from the ArchiTemplateNet10 folder.");
    }
}
