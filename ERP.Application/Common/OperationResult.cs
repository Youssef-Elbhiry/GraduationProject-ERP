namespace ERP.Application.Common;

public record OperationResult<T>(
    T? Value,
    int StatusCode = 200,
    string? Error = null)
{
    public bool Succeeded => Value is not null;
}
