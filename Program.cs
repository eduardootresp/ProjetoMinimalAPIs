using System.Collections.Concurrent;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Diagnostics;
using ProjetoMinimalApi.Models;
using ProjetoMinimalApi.DTOs;
using System.Text.Json.Serialization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Cors;


var builder = WebApplication.CreateBuilder(args);
// CONFIGURAÇÃO GLOBAL DO JSON PARA ATENDER AO CONTRATO
builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower; // snake_case
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull; // Omite nulos
    options.SerializerOptions.Converters.Add(new CustomDateTimeConverter());
    options.SerializerOptions.Converters.Add(new CustomNullableDateTimeConverter());
    options.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
});
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddTransient<AuditoriaOperacaoFilter>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("PoliticaFrontend", policy =>
    {
        var AllowedOrigins = builder.Configuration.GetSection("CorsSetting:AllowedOrigins").Get<string[]>();

        if (AllowedOrigins != null && AllowedOrigins.Any())
        {
            policy.WithOrigins(AllowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
        }
    });
});


var app = builder.Build();

app.UseExceptionHandler();
// Deve vir ANTES do UseRouting / MapGet / MapGroup
var logger = app.Logger;
logger.LogInformation("API Minimal inicializada com sucesso. {Environment}", builder .Environment.EnvironmentName);

app.UseCors("PoliticaFrontend"); 
app.UseMiddleware<RequestTimingMiddleware>();
app.UseMiddleware<ResponseEnvelopeMiddleware>();

app.MapGet("/api/v1/", () => "Bem vindo a minimal API!");

// Chama o método de extensão que contém TODAS as rotas de usuários
app.MapUsuariosEndpoints();

app.Run();

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Erro não tratado.");

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        var erro = new ErroResponse("erro_interno", "Ocorreu um erro inesperado. Tente novamente mais tarde.");

        await httpContext.Response.WriteAsJsonAsync(erro, cancellationToken);

        return true;
       
    }

}

public class CustomDateTimeConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    => DateTime.Parse(reader.GetString()!);

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString("dd/MM/yyyy HH:mm:ss"));
}

public class CustomNullableDateTimeConverter : JsonConverter<DateTime?>
{
    public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    => string.IsNullOrEmpty(reader.GetString()) ? null : DateTime.Parse(reader.GetString()!);

    public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
    {
        if (value.HasValue)
            writer.WriteStringValue(value.Value.ToString("dd/MM/yyyy HH:mm:ss"));
        else
            writer.WriteNullValue();
    }
}

