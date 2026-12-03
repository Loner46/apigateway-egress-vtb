namespace PsVTBOutService.Models.Common;

public sealed class ApiEnvelope<T>
{
    public string Code { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public T? Data { get; init; }

    public static ApiEnvelope<T> Success(T data, string message = "Операция выполнена успешно") =>
        new() { Code = "0", Message = message, Data = data };

    public static ApiEnvelope<T> Error(string code, string message) =>
        new() { Code = code, Message = message };
}
