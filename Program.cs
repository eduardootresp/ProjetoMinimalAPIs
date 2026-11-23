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

var logger = app.Logger;
logger.LogInformation("API Minimal inicializada com sucesso. {Environment}", builder .Environment.EnvironmentName);

app.UseExceptionHandler();
// Deve vir ANTES do UseRouting / MapGet / MapGroup
app.UseCors("PoliticaFrontend"); 
app.UseMiddleware<RequestTimingMiddleware>();
app.UseMiddleware<ResponseEnvelopeMiddleware>();

var usuarios = new ConcurrentDictionary<Guid, Usuario>();

static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();

bool EmailJaExiste(string email, Guid? ignorarId = null)
{
    var normalizado = NormalizarEmail(email);
    return usuarios.Values.Any(u => u.Email == normalizado && u.Id != ignorarId);
}

app.MapGet("/api/v1/", () => "Bem vindo a minimal API!");

var usuariosGroup = app.MapGroup("/api/v1/usuarios")
    // 👉 APLICA O FILTER A TODOS OS ENDPOINTS DESTE GRUPO
    .AddEndpointFilter<AuditoriaOperacaoFilter>();

usuariosGroup.MapGet("/", () => 
{
    var respostas = usuarios.Values.Select(u => new UsuarioResponse(
        u.Id, u.Nome, u.Email, u.CriadoEm, u.AtualizadoEm, u.Ativo
    ));
    return Results.Ok(respostas);    
}); 

usuariosGroup.MapGet("/{id:guid}", (Guid id) =>
{
    if (!usuarios.TryGetValue(id, out var usuario))
        return Results.NotFound(new ErroResponse("nao_encontrado", "Usuário não encontrado."));
        
    var resposta = new UsuarioResponse(
        usuario.Id,
        usuario.Nome,
        usuario.Email,
        usuario.CriadoEm,
        usuario.AtualizadoEm,
        usuario.Ativo
    );
    return (IResult)Results.Ok(resposta);

});

usuariosGroup.MapPost("/", (NovoUsuarioRequest novoUsuario, IPasswordHasher<Usuario> passwordHasher) =>
{
    // Duplicidade é regra de negócio, não erro de formato: 409, não 400
    if (EmailJaExiste(novoUsuario.Email))
        return Results.Conflict(new ErroResponse("email_duplicado", "E-mail já em uso, tente usar um diferente."));

    var agora = DateTime.UtcNow;

    var usuario = new Usuario(
        Id: Guid.NewGuid(),
        Nome: novoUsuario.Nome.Trim(),
        Email: NormalizarEmail(novoUsuario.Email),
        Senha: string.Empty,
        CriadoEm: agora,
        AtualizadoEm: null,
        Ativo: true);

    var senhaHash = passwordHasher.HashPassword(usuario, novoUsuario.Senha);
    usuario = usuario with { Senha = senhaHash };
    usuarios[usuario.Id] = usuario;

    logger.LogInformation("Novo usuário criado com sucesso. UserId: {UserId}, Email: {Email}", usuario.Id, usuario.Email);

    var resposta = new UsuarioResponse(
        usuario.Id,
        usuario.Nome,
        usuario.Email,
        usuario.CriadoEm,
        usuario.AtualizadoEm,
        usuario.Ativo
    );
    return Results.Created($"/api/v1/usuarios/{usuario.Id}", resposta);
});

usuariosGroup.MapPut("/{id:guid}", (Guid id, AtualizarUsuarioRequest dados) =>
{
    if (!usuarios.TryGetValue(id, out var usuario))
        return Results.NotFound(new ErroResponse("nao_encontrado", "Usuário não encontrado."));   

    var usuarioAtualizado = usuario with {Nome = dados.Nome.Trim(), Email = NormalizarEmail(dados.Email), AtualizadoEm = DateTime.UtcNow};
    usuarios[id] = usuarioAtualizado;

        var resposta = new UsuarioResponse(
        usuarioAtualizado.Id,
        usuarioAtualizado.Nome,
        usuarioAtualizado.Email,
        usuarioAtualizado.CriadoEm,
        usuarioAtualizado.AtualizadoEm,
        usuarioAtualizado.Ativo
    );
    return (IResult)Results.Ok(resposta);
});
    

usuariosGroup.MapPatch("/{id:guid}/desativacao", (Guid id) =>
{
    if (!usuarios.TryGetValue(id, out var usuario))
        return Results.NotFound(new ErroResponse("nao_encontrado", "Usuário não encontrado."));

    var usuarioDesativado = usuario with {Ativo = false, AtualizadoEm=DateTime.UtcNow};
    usuarios[id] = usuarioDesativado;

        var resposta = new UsuarioResponse(
        usuarioDesativado.Id,
        usuarioDesativado.Nome,
        usuarioDesativado.Email,
        usuarioDesativado.CriadoEm,
        usuarioDesativado.AtualizadoEm,
        usuarioDesativado.Ativo
    );

    return (IResult)Results.Ok(resposta);
});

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

