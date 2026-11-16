namespace Domain.Core;

public interface IAppActivityLogger
{
    Task LogHeaderAsync(string header);
    Task LogStartAsync(int currentUserId);
    Task LogSectionAsync(string sectionHeader);
    Task LogMessageAsync(string messageHeader, string messageDetail);
    Task LogErrorMessageAsync(string messageHeader, string messageDetail);
    Task LogLineBreakAsync();
}
