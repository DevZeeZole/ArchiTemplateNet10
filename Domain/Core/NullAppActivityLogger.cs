namespace Domain.Core;

public sealed class NullAppActivityLogger : IAppActivityLogger
{
    public static readonly IAppActivityLogger Instance = new NullAppActivityLogger();

    private NullAppActivityLogger() { }

    public Task LogHeaderAsync(string header) => Task.CompletedTask;
    public Task LogStartAsync(int currentUserId) => Task.CompletedTask;
    public Task LogSectionAsync(string sectionHeader) => Task.CompletedTask;
    public Task LogMessageAsync(string messageHeader, string messageDetail) => Task.CompletedTask;
    public Task LogErrorMessageAsync(string messageHeader, string messageDetail) => Task.CompletedTask;
    public Task LogLineBreakAsync() => Task.CompletedTask;
}
