using Ghostbill.Api.Analysis;
using Ghostbill.Api.Parsing.Abstractions;
using Ghostbill.Api.Parsing.Parsers;
using Ghostbill.Api.Parsing.Resolution;
using Ghostbill.Api.Parsing.Shared;

var builder = WebApplication.CreateBuilder(args);
const string DevCorsPolicy = "GhostbillDevCors";

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddPolicy(DevCorsPolicy, policy =>
    {
        policy
            .SetIsOriginAllowed(static origin =>
            {
                if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                {
                    return false;
                }

                return uri.Scheme is "http" or "https"
                    && (string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(uri.Host, "127.0.0.1", StringComparison.OrdinalIgnoreCase));
            })
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddSingleton<IRecurringExpenseAnalysisService, RecurringExpenseAnalysisService>();
builder.Services.AddSingleton<HeaderDetectionService>();
builder.Services.AddSingleton<ColumnMappingService>();
builder.Services.AddSingleton<ValueParsingService>();
builder.Services.AddSingleton<RowMaterializationService>();
builder.Services.AddSingleton<PdfRowFilter>();
builder.Services.AddSingleton<CsvParsingService>();
builder.Services.AddSingleton<ITransactionFileParser, CsvFileParserAdapter>();
builder.Services.AddSingleton<ITransactionFileParser, ExcelParsingService>();
builder.Services.AddSingleton<ITransactionFileParser, JsonParsingService>();
builder.Services.AddSingleton<ITransactionFileParser, PdfParsingService>();
builder.Services.AddSingleton<ParserResolutionService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.Services.GetRequiredService<ParserResolutionService>();

app.UseCors(DevCorsPolicy);
app.UseAuthorization();
app.MapControllers();
app.Run();
