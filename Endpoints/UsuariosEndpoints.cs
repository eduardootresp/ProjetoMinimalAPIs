using System.Collections.Concurrent;
using ProjetoMinimalApi.Models;
using ProjetoMinimalApi.DTOs;
using Microsoft.AspNetCore.Identity;

public static class UsuarioEndpoints
{
    private static readonly ConcurrentDictionary<Guid, Usuario> _usuarios = new();
    private static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();
    private static bool EmailJaExiste(string email, Guid? ignorarId = null)
    {
        var normalizado = NormalizarEmail(email);
        return _usuarios.Values.Any(u => u.Email == normalizado && u.Id != ignorarId);
    }

    public static IEndpointRouteBuilder MapUsuariosEndpoints(this IEndpointRouteBuilder app)
    {
        var usuariosGroup = app.MapGroup("/api/v1/usuarios")
            .AddEndpointFilter<AuditoriaOperacaoFilter>(); // Seu filtro continua funcionando aqui

        usuariosGroup.MapGet("/", () => 
        {
            var respostas = _usuarios.Values.Select(u => new UsuarioResponse(
                u.Id, u.Nome, u.Email, u.CriadoEm, u.AtualizadoEm, u.Ativo
            ));
            return Results.Ok(respostas);    
        }); 

        usuariosGroup.MapGet("/erro500", () => 
        {
            throw new InvalidCastException("Este é um erro forçado intecionalmente para demonstrar o GlobalExceptionHandler");
        });

        usuariosGroup.MapGet("/{id:guid}", (Guid id) =>
        {
            if (!_usuarios.TryGetValue(id, out var usuario))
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

        usuariosGroup.MapPost("/", (NovoUsuarioRequest novoUsuario, IPasswordHasher<Usuario> passwordHasher, Microsoft.Extensions.Logging.ILogger<Program> logger) =>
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
            _usuarios[usuario.Id] = usuario;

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
            if (!_usuarios.TryGetValue(id, out var usuario))
                return Results.NotFound(new ErroResponse("nao_encontrado", "Usuário não encontrado."));   

            var usuarioAtualizado = usuario with {Nome = dados.Nome.Trim(), Email = NormalizarEmail(dados.Email), AtualizadoEm = DateTime.UtcNow};
            _usuarios[id] = usuarioAtualizado;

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
            if (!_usuarios.TryGetValue(id, out var usuario))
                return Results.NotFound(new ErroResponse("nao_encontrado", "Usuário não encontrado."));

            var usuarioDesativado = usuario with {Ativo = false, AtualizadoEm=DateTime.UtcNow};
            _usuarios[id] = usuarioDesativado;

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

        return app;
    }
}