using Application.Factory.FactoryInterface.SystemDefaults;
using Domain.Core;
using Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ApiServer.StartupConfig;

// Runs once on startup: optional schema script backup (Development), DB connectivity check, and the system
// defaults (SystemDefaultUow) when StartupSettings:RunSystemDefaults is true. Seed data goes in SystemDefaultUow.
public class InitializationService : IHostedService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;

    public InitializationService(IServiceProvider serviceProvider, IConfiguration configuration, IHostEnvironment environment)
    {
        _serviceProvider = serviceProvider;
        _configuration = configuration;
        _environment = environment;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();

        try
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<DbFirstDbContext>();

            // FullDb.sql is a development aid only: never written in a deployed environment (IIS, Production),
            // whatever the setting says. In Development it goes to <source>/Infrastructure/Backups/FullDb.sql.
            if (_environment.IsDevelopment() && _configuration.GetValue<bool>("StartupSettings:GenerateDbScriptBackup"))
            {
                // Database name comes from the configured connection string (no hard-coded name).
                DatabaseScriptGenerator.GenerateSqlBackup(
                    dbContext, dbContext.Database.GetDbConnection().Database, _environment.ContentRootPath);
            }

            if (!await dbContext.Database.CanConnectAsync(cancellationToken))
            {
                Console.Error.WriteLine("[Startup] Database is not reachable. Check ConnectionStrings:DefaultConnectionV2.");
                return;
            }

            Console.WriteLine("[Startup] Database connection OK.");

            // System defaults: on/off with appsettings StartupSettings:RunSystemDefaults (default: off when missing).
            if (_configuration.GetValue<bool>("StartupSettings:RunSystemDefaults"))
            {
                var systemDefaultUow = scope.ServiceProvider.GetRequiredService<ISystemDefaultFactory>().systemDefaultUowFactory();
                systemDefaultUow.SetInput();
                var result = await systemDefaultUow.RunAsync();

                if (result.IsSuccessful)
                    Console.WriteLine($"[Startup] {result.ErrorMessage}");
                else
                    Console.Error.WriteLine($"[Startup] System defaults failed (errorCode {result.ErrorCode}): {result.ErrorMessage}");
            }
            else
            {
                Console.WriteLine("[Startup] System defaults skipped (StartupSettings:RunSystemDefaults is false).");
            }
        }
        catch (Exception ex)
        {
            // Startup must not crash the API; the failure is visible in the console.
            Console.Error.WriteLine($"[Startup] Initialization failed: {ex.Message}");
        }
        finally
        {
            AppLogContext.Current = null!;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
