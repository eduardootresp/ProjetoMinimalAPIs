using System.Collections.Concurrent;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ProjetoMinimalApi.Models;
using ProjetoMinimalApi.DTOs;


var builder = WebApplication.CreateBuilder(args);
builder.Services.AddValidation();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddTransient<AuditoriaOperacaoFilter>();

var app = builder.Build();

app.UseExceptionHandler();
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
        return (IResult)Results.NotFound();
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
        return Results.Conflict(new{mensagem = "E-mail já em uso, tente usar um diferente."});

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
        return (IResult)Results.NotFound();   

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
        return (IResult)Results.NotFound();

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


