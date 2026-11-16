namespace Application.Handlers;

public class UnitOfWorkExceptionHandler : Exception
{
    public UnitOfWorkExceptionHandler(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
