using Microsoft.EntityFrameworkCore;

namespace ApiServer.StartupConfig;

// Development helper: writes the full CREATE script of the model to <source>/Infrastructure/Backups/FullDb.sql
// on every startup. It only runs in the Development environment (see InitializationService) and only when the
// source tree is present. A published / IIS deployment has no Infrastructure project folder, so nothing is written there.
public static class DatabaseScriptGenerator
{
    private const string InfrastructureProject = "Infrastructure";
    private const string InfrastructureProjectFile = "Infrastructure.csproj";

    public static void GenerateSqlBackup(DbContext dbContext, string dbName, string contentRootPath)
    {
        var infrastructureFolder = FindInfrastructureFolder(contentRootPath);
        if (infrastructureFolder == null)
        {
            Console.WriteLine("[Startup] FullDb.sql skipped: Infrastructure project folder not found (not a source checkout).");
            return;
        }

        var sqlScript = dbContext.Database.GenerateCreateScript();

        string preamble = $@"
-- Create database if it doesn't exist
--IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'{dbName}')
--BEGIN
--    CREATE DATABASE [{dbName}];
--END;
--GO

USE [{dbName}];
GO

";

        var backupFolder = Path.Combine(infrastructureFolder, "Backups");
        Directory.CreateDirectory(backupFolder);

        var filePath = Path.Combine(backupFolder, "FullDb.sql");
        File.WriteAllText(filePath, preamble + sqlScript);

        Console.WriteLine($"[Startup] FullDb.sql generated at: {filePath}");
    }

    // Walks up from the content root (ApiServer/) to the solution folder that contains Infrastructure/Infrastructure.csproj.
    // Independent of the working directory, so it works from Visual Studio, dotnet run and dotnet ApiServer.dll alike.
    private static string? FindInfrastructureFolder(string contentRootPath)
    {
        for (var dir = new DirectoryInfo(contentRootPath); dir != null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, InfrastructureProject);
            if (File.Exists(Path.Combine(candidate, InfrastructureProjectFile)))
                return candidate;
        }

        return null;
    }
}
