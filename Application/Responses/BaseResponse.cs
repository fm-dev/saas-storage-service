namespace SaasStorage.Application.Responses;

public sealed record BaseResponse<T>(string ResponseMessage, bool Status, T? Data, string? ErrorCode = null)
{
    public static BaseResponse<T> Success(T data, string responseMessage = "Success")
        => new(responseMessage, true, data);

    public static BaseResponse<T> Error(string responseMessage, int statusCode = 400, int errorNumber = 1000)
        => new(responseMessage, false, default, $"ssmf-{statusCode}-{errorNumber}");
}
