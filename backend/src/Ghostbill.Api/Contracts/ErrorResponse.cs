namespace Ghostbill.Api.Contracts;

public sealed class ErrorResponse
{
    public string Message { get; init; } = string.Empty;

    public string Code { get; init; } = string.Empty;

    public string? Details { get; init; }
}
