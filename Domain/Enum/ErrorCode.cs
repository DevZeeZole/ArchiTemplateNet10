namespace Domain.Enum;

public enum ErrorCode
{
    None = 0000,
    ControllerError = 1000,
    UnitOfWorkError = 2000,
    RepositoryError = 3000,
    UnknownError = 4000
}
