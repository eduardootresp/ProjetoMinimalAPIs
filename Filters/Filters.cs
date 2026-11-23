using System.Diagnostics;
using Microsoft.AspNetCore.Http;

public class AuditoriaOperacaoFilter : IEndpointFilter
{
    private readonly ILogger<AuditoriaOperacaoFilter> _logger;

    public AuditoriaOperacaoFilter(ILogger<AuditoriaOperacaoFilter> logger)
    {
        _logger = logger;
    }

    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var method = httpContext.Request.Method;

        // 1. Filtra para auditar APENAS operações que modificam dados
        var metodosDeEscrita = new[] {"POST", "PUT", "PATCH", "DELETE"};
        if (!metodosDeEscrita.Contains(method))
        {
            // Se for GET, apenas executa o endpoint sem auditar
            return await next(context);
        }

        // 2. Coleta dados para auditoria (incluindo um header simulado de usuário)
        var path = httpContext.Request.Path;
        var routeId = httpContext.Request.RouteValues["id"]?.ToString() ?? "N/A";
        var usuarioSistema = httpContext.Request.Headers["X-User-Id"].FirstOrDefault() ?? "Anonimo";
        
                var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation(
            "[AUDIT INÍCIO] {Method} {Path} | ID: {Id} | Usuário: {User}", 
            method, path, routeId, usuarioSistema);

        // 3. Executa o endpoint real (ou o próximo filtro na cadeia)
        var result = await next(context);
        
        stopwatch.Stop();
        var statusCode = result is IStatusCodeHttpResult statusResult
            ? statusResult.StatusCode ?? httpContext.Response.StatusCode
            : httpContext.Response.StatusCode;

        // 4. Loga o resultado da operação
        _logger.LogInformation(
            "[AUDIT FIM] {Method} {Path} | Status: {StatusCode} | Tempo: {Elapsed}ms", 
            method, path, statusCode, stopwatch.ElapsedMilliseconds);

        // 5. Retorna o resultado original do endpoint
        return result;
    }
}