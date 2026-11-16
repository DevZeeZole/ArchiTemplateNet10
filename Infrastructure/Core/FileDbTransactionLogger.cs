using System.Text;
using Domain.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Infrastructure.Core;

public class FileDbTransactionLogger : IDbTransactionLogger
{
    private static readonly SemaphoreSlim _semaphore = new(1, 1);
    private readonly string _baseLogDirectory;

    public FileDbTransactionLogger(IConfiguration configuration, IHostEnvironment hostEnvironment)
    {
        var pathFromConfig = configuration["Logging:DbTransactionLogPath"] ?? "logs/DbTransactionLog";

        _baseLogDirectory = Path.IsPathFullyQualified(pathFromConfig)
            ? pathFromConfig
            : Path.GetFullPath(Path.Combine(hostEnvironment.ContentRootPath, pathFromConfig));

        Directory.CreateDirectory(_baseLogDirectory);

        Console.WriteLine($"DB logs root folder: {_baseLogDirectory}");
    }

    public async Task LogAsync(string message, string entityName = "General")
    {
        await _semaphore.WaitAsync();
        try
        {
            var entityFolder = Path.Combine(_baseLogDirectory, entityName);
            Directory.CreateDirectory(entityFolder);

            // Daily log file per entity
            var logFilePath = Path.Combine(entityFolder, $"db-transactions-{DateTime.UtcNow:yyyy-MM-dd}.log");

            await File.AppendAllTextAsync(logFilePath, message + Environment.NewLine, Encoding.UTF8);
        }
        finally
        {
            _semaphore.Release();
        }
    }
}
