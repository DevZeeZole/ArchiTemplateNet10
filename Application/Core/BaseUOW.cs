using Application.Handlers;
using Domain.Core;
using Domain.Dto.Common;
using Domain.Enum;

namespace Application.Core;

// Every use case runs inside one DB transaction:
// PreExecute -> Execute -> PostExecute -> Commit, or Rollback on any exception.
public abstract class BaseUOW
{
    protected readonly IUnitOfWork UnitOfWork;
    protected ResultDto<object> Result = new();

    protected BaseUOW(IUnitOfWork unitOfWork)
    {
        UnitOfWork = unitOfWork;
    }

    protected virtual Task PreExecute() => Task.CompletedTask;
    protected virtual Task PostExecute() => Task.CompletedTask;

    protected abstract Task Execute();

    public async Task<ResultDto<object>> RunAsync()
    {
        UnitOfWork.BeginTransaction();
        try
        {
            await AppLogContext.Current.LogSectionAsync("API_BUSINESS_LOGICS");
            await AppLogContext.Current.LogMessageAsync("UOW Starts", GetType().Name);
            await PreExecute();
            await Execute();
            await PostExecute();
            await UnitOfWork.CommitAsync();
            await AppLogContext.Current.LogMessageAsync("UOW Completed", GetType().Name);
            await AppLogContext.Current.LogLineBreakAsync();

            if (Result.Data == null && !Result.IsSuccessful)
            {
                Result.ErrorCode = 800;
                Result.ErrorMessage = "Failed!";
            }
        }
        catch (RepositoryExceptionHandler repoEx)
        {
            await UnitOfWork.RollbackAsync();
            Result.Data = null;
            Result.IsSuccessful = false;
            Result.ErrorMessage = repoEx.InnerException != null ? repoEx.InnerException.Message : repoEx.Message;
            Result.Message = repoEx.Message;
            Result.ErrorCode = (int)ErrorCode.RepositoryError;
            await AppLogContext.Current.LogErrorMessageAsync("RepositoryError", repoEx.Message);
            await AppLogContext.Current.LogLineBreakAsync();
        }
        catch (UnitOfWorkExceptionHandler uowEx)
        {
            await UnitOfWork.RollbackAsync();
            Result.Data = null;
            Result.IsSuccessful = false;
            Result.ErrorMessage = uowEx.Message;
            Result.ErrorCode = (int)ErrorCode.UnitOfWorkError;
        }
        catch (Exception ex)
        {
            await UnitOfWork.RollbackAsync();
            Result.Data = null;
            Result.IsSuccessful = false;
            Result.ErrorMessage = ex.Message;
            Result.ErrorCode = (int)ErrorCode.UnknownError;
            await AppLogContext.Current.LogErrorMessageAsync("UnknownError", ex.Message);
            await AppLogContext.Current.LogLineBreakAsync();
        }

        return Result;
    }
}
