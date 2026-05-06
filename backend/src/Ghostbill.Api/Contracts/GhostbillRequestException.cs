namespace Ghostbill.Api.Contracts;

public sealed class GhostbillRequestException : Exception
{
    public GhostbillRequestException(
        string code,
        string message,
        string? details = null,
        int statusCode = StatusCodes.Status400BadRequest,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Code = code;
        Details = details;
        StatusCode = statusCode;
    }

    public string Code { get; }

    public string? Details { get; }

    public int StatusCode { get; }
}
