
using System.Text.Json.Serialization;
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using ProjetoMinimalApi.DTOs;


public static class Services
{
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
}