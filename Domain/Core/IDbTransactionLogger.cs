namespace Domain.Core;

public interface IDbTransactionLogger
{
    Task LogAsync(string message, string entityName = "General");
}
