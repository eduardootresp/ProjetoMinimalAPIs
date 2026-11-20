using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Options;


public class RequestTimingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestTimingMiddleware> _logger;

    public RequestTimingMiddleware(RequestDelegate next, ILogger<RequestTimingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // inicia o cronômetro
        var cronometro = Stopwatch.StartNew();

        try
        {
            // passa a execução para o próximo middleware ou endpoint
            await _next(context);
        }
        finally
        {
            // para mesmo se houver exceção
            cronometro.Stop();

            // Apenas informações não sensiveis da requisição
            var method = context.Request.Method;
            var path = context.Request.Path;
            var statusCode = context.Response.StatusCode;
            var elapsedMs = cronometro.ElapsedMilliseconds;

            // NÃO logar Headers, QueryString ou Body para evitar vazamento de tokens/senhas
            _logger.LogInformation(
                "REQ [{Method}] {Path} | Status: {StatusCode} | Tempo: {ElapsedMs}ms",
                method,
                path,
                statusCode,
                elapsedMs
            );

        }
    }
}

public class ResponseEnvelopeMiddleware
{
    private readonly RequestDelegate _next;
    private readonly JsonSerializerOptions _jsonSerializerOptions;

    public ResponseEnvelopeMiddleware(
        RequestDelegate next,
        IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions> jsonOptions)
    {
        _next = next;
        _jsonSerializerOptions = jsonOptions.Value.SerializerOptions;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();

        var originalBodyStream = context.Response.Body;

        using var responseBodyStream = new MemoryStream();
        context.Response.Body = responseBodyStream;

        await _next(context);
        stopwatch.Stop();

        if (context.Response.StatusCode != StatusCodes.Status204NoContent &&
        context.Response.ContentType?.Contains("application/json") == true)
        {
            responseBodyStream.Seek(0, SeekOrigin.Begin);
            var originalResponseBody = await new StreamReader(responseBodyStream).ReadToEndAsync();

            if (string.IsNullOrWhiteSpace(originalResponseBody))
            {
                responseBodyStream.Seek(0, SeekOrigin.Begin);
                await responseBodyStream.CopyToAsync(originalBodyStream);
                return;
            }

            // Cria o Envelope
            var envelope = new
            {
                dados_resposta = JsonSerializer.Deserialize<JsonElement>(originalResponseBody),
                timestamp_resposta = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm:ss"),
                tempo_da_resposta = $"{stopwatch.ElapsedMilliseconds} ms"
            };

            context.Response.ContentType = "application/json";
            await JsonSerializer.SerializeAsync(originalBodyStream, envelope, _jsonSerializerOptions);
        }
        else
        {
            // Se não for 2xx ou não for JSON, apenas repassa a resposta original (ex: erros, 404, etc.)
            responseBodyStream.Seek(0, SeekOrigin.Begin);
            await responseBodyStream.CopyToAsync(originalBodyStream);
        }
    }
}