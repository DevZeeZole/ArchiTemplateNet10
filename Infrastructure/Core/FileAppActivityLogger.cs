using System.Text;
using Domain.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Infrastructure.Core;

public class FileAppActivityLogger : IAppActivityLogger
{
    private static readonly SemaphoreSlim _semaphore = new(1, 1);
    private readonly IRequestContextService _requestContext;
    private readonly IUserContextService _userContext;
    private readonly string _baseLogDirectory;

    public FileAppActivityLogger(
        IConfiguration configuration,
        IRequestContextService requestContext,
        IUserContextService userContext,
        IHostEnvironment hostEnvironment)
    {
        _requestContext = requestContext;
        _userContext = userContext;

        var pathFromConfig = configuration["Logging:AppActivityLogPath"] ?? "logs/ActivityLogs";
        _baseLogDirectory = Path.IsPathFullyQualified(pathFromConfig)
            ? pathFromConfig
            : Path.GetFullPath(Path.Combine(hostEnvironment.ContentRootPath, pathFromConfig));

        Directory.CreateDirectory(_baseLogDirectory);

        Console.WriteLine($"APP logs root folder: {_baseLogDirectory}");
    }

    private string LogFilePath => Path.Combine(_baseLogDirectory, $"app-trace-{DateTime.UtcNow:yyyy-MM-dd}.log");

    private async Task AppendAsync(string text)
    {
        await _semaphore.WaitAsync();
        try
        {
            await File.AppendAllTextAsync(LogFilePath, text, Encoding.UTF8);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public Task LogHeaderAsync(string header)
    {
        const int lineWidth = 100;

        var title = $"[ {header} ]";
        var padding = Math.Max(0, (lineWidth - title.Length) / 2);

        var logBuilder = new StringBuilder();
        logBuilder.AppendLine(new string('-', lineWidth));
        logBuilder.AppendLine(new string(' ', padding) + title);
        logBuilder.AppendLine(new string('-', lineWidth));

        return AppendAsync(logBuilder.ToString());
    }

    public Task LogStartAsync(int currentUserId)
    {
        var logBuilder = new StringBuilder();
        logBuilder.AppendLine($"[{DateTime.UtcNow:O}]");
        logBuilder.AppendLine($"CorrelationId: {_requestContext.GetCorrelationId()}");
        logBuilder.AppendLine($"UserId: {_userContext.GetCurrentUserId()}");
        logBuilder.AppendLine($"LogUserId: {currentUserId}");

        return AppendAsync(logBuilder.ToString());
    }

    public Task LogSectionAsync(string sectionHeader)
    {
        return AppendAsync($"[ # {sectionHeader} ]{Environment.NewLine}");
    }

    public Task LogMessageAsync(string messageHeader, string messageDetail)
    {
        return AppendAsync($"{messageHeader}: {messageDetail}{Environment.NewLine}");
    }

    public Task LogErrorMessageAsync(string messageHeader, string messageDetail)
    {
        var logBuilder = new StringBuilder();
        logBuilder.AppendLine($"{messageHeader}:");

        foreach (var line in WrapText(messageDetail, 90).Split(Environment.NewLine))
        {
            logBuilder.AppendLine($"    {line}");
        }

        return AppendAsync(logBuilder.ToString());
    }

    public Task LogLineBreakAsync()
    {
        return AppendAsync(Environment.NewLine);
    }

    private static string WrapText(string text, int maxLineLength = 100)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        var words = text.Split(' ');
        var sb = new StringBuilder();
        var line = new StringBuilder();

        foreach (var word in words)
        {
            if (line.Length + word.Length + 1 > maxLineLength)
            {
                sb.AppendLine(line.ToString());
                line.Clear();
            }

            if (line.Length > 0)
                line.Append(' ');

            line.Append(word);
        }

        if (line.Length > 0)
            sb.AppendLine(line.ToString());

        return sb.ToString().TrimEnd();
    }
}
