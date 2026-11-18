using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseMiddleware<RequestTimingMiddleware>();

var usuarios = new ConcurrentDictionary<Guid, Usuario>();

static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();

bool EmailJaExiste(string email, Guid? ignorarId = null)
{
    var normalizado = NormalizarEmail(email);
    return usuarios.Values.Any(u => u.Email == normalizado && u.Id != ignorarId);
}

app.MapGet("/api/v1/", () => "Bem vindo a minimal API!");

app.MapGet("/api/v1/usuarios/{id:guid}", (Guid id) =>
{
    if (!usuarios.TryGetValue(id, out var usuario))
        return (IResult)Results.NotFound();

    return (IResult)Results.Ok(ParaResposta(usuario));
});

app.MapGet("/api/v1/usuarios", () => Results.Ok(usuarios.Values.Select(ParaResposta)));

app.MapPost("/api/v1/usuarios", (NovoUsuario novoUsuario, IPasswordHasher<Usuario> passwordHasher) =>
{
    // Duplicidade é regra de negócio, não erro de formato: 409, não 400
    if (EmailJaExiste(novoUsuario.Email))
        return Results.Conflict(new{mensagem = "E-mail já em uso, tente usar um diferente."});

    var agora = DateTime.UtcNow;
    var usuario = new Usuario(
        Guid.NewGuid(),
        novoUsuario.Nome.Trim(),
        NormalizarEmail(novoUsuario.Email),
        string.Empty,
        CriadoEm: agora,
        AtualizadoEm: null,
        true);

    var senhaHash = passwordHasher.HashPassword(usuario, novoUsuario.Senha);
    usuario = usuario with { Senha = senhaHash };

    usuarios[usuario.Id] = usuario;

    return Results.Created($"/api/v1/usuarios/{usuario.Id}", ParaResposta(usuario));
});

app.MapPut("/api/v1/usuarios/{id:guid}", (Guid id, AtualizarUsuario dados) =>
{
    if (!usuarios.TryGetValue(id, out var usuario))
        return (IResult)Results.NotFound();   

    var usuarioAtualizado = usuario with {Nome = dados.Nome.Trim(), Email = NormalizarEmail(dados.Email), AtualizadoEm = DateTime.UtcNow};
    usuarios[id] = usuarioAtualizado;

    return (IResult)Results.Ok(ParaResposta(usuarioAtualizado));
});

app.MapPatch("/api/v1/usuarios/{id:guid}/desativacao", (Guid id) =>
{
    if (!usuarios.TryGetValue(id, out var usuario))
        return (IResult)Results.NotFound();

    var usuarioDesativado = usuario with {Ativo = false, AtualizadoEm=DateTime.UtcNow};
    usuarios[id] = usuarioDesativado;

    return (IResult)Results.Ok(ParaResposta(usuarioDesativado));
});

app.Run();

static object ParaResposta(Usuario u) => new {u.Id, u.Nome, u.Email, u.CriadoEm, u.AtualizadoEm, u.Ativo};
public sealed record NovoUsuario
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    public required string Nome { get; init; }

    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "O e-mail informado não é válido")]
    public required string Email { get; init; }

    [Required(ErrorMessage = "A senha é obrigatória.")]
    [MinLength(8, ErrorMessage = "A senha deve ter pelo menos 8 caracteres.")]
    public required string Senha { get; init; }

}
public sealed record Usuario
(
    Guid Id, 
    string Nome, 
    string Email, 
    string Senha, 
    DateTime CriadoEm, 
    DateTime? AtualizadoEm, 
    bool Ativo
);
public sealed record AtualizarUsuario
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    public required string Nome { get; init; }

    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "O e-mail informado não é válido")]
    public required string Email { get; init; }
    public DateTime AtualizadoEm;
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

        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Erro interno no servidor",
                Detail = "Ocorreu um erro inesperado. Tente novamente mais tarde."
            },
            cancellationToken);

        return true;
       
    }

}
