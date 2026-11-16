namespace Application.Handlers;

public class RepositoryExceptionHandler : Exception
{
    public RepositoryExceptionHandler(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
