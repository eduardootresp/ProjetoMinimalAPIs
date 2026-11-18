using System.Diagnostics;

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