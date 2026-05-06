using Ghostbill.Api.Analysis;
using Ghostbill.Api.Contracts;
using Ghostbill.Api.Parsing.Resolution;
using Microsoft.AspNetCore.Mvc;

namespace Ghostbill.Api.Controllers;

[ApiController]
[Route("api/transactions")]
public sealed class TransactionsController : ControllerBase
{
    private readonly ParserResolutionService _parserResolutionService;
    private readonly IRecurringExpenseAnalysisService _analysisService;

    public TransactionsController(
        ParserResolutionService parserResolutionService,
        IRecurringExpenseAnalysisService analysisService)
    {
        _parserResolutionService = parserResolutionService;
        _analysisService = analysisService;
    }

    [HttpPost("analyze")]
    [ProducesResponseType(typeof(AnalysisResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AnalysisResult>> Analyze([FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(CreateError(
                ErrorCodes.InvalidFile,
                "A non-empty transaction file is required."));
        }

        await using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream, cancellationToken);

        if (memoryStream.Length == 0)
        {
            return BadRequest(CreateError(
                ErrorCodes.InvalidFile,
                "The uploaded transaction file was empty or unreadable."));
        }

        memoryStream.Position = 0;

        try
        {
            var parser = _parserResolutionService.Resolve(file.FileName);
            var transactions = parser.Parse(memoryStream, file.FileName);
            var extension = Path.GetExtension(file.FileName);

            if (transactions.Count == 0)
            {
                if (string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase))
                {
                    return BadRequest(CreateError(
                        ErrorCodes.NoDataFound,
                        "The uploaded file did not contain any transaction rows."));
                }

                return BadRequest(CreateError(
                    ErrorCodes.ParseError,
                    "The uploaded file could not be parsed.",
                    "No transaction rows were found for this format."));
            }

            return Ok(_analysisService.Analyze(transactions));
        }
        catch (GhostbillRequestException exception)
        {
            return StatusCode(exception.StatusCode, CreateError(exception.Code, exception.Message, exception.Details));
        }
        catch (NotImplementedException exception)
        {
            return BadRequest(CreateError(
                ErrorCodes.ParseError,
                "The selected parser is scaffolded but not implemented yet.",
                exception.Message));
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException)
        {
            return BadRequest(CreateError(
                ErrorCodes.ParseError,
                "The uploaded file could not be parsed.",
                exception.Message));
        }
    }

    private static ErrorResponse CreateError(string code, string message, string? details = null)
    {
        return new ErrorResponse
        {
            Code = code,
            Message = message,
            Details = details,
        };
    }
}
