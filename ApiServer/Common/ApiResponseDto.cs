namespace ApiServer.Common;

public class ApiResponseDto<T>
{
    public string Message { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public T? Data { get; set; }
    public bool IsSuccessful { get; set; }
    public int ErrorCode { get; set; }
}
