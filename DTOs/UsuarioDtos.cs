using System.ComponentModel.DataAnnotations;

namespace ProjetoMinimalApi.DTOs;

public sealed record NovoUsuarioRequest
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

public sealed record AtualizarUsuarioRequest
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    public required string Nome { get; init; }

    [Required(ErrorMessage = "O e-mail é obrigatório.")]
    [EmailAddress(ErrorMessage = "O e-mail informado não é válido")]
    public required string Email { get; init;}    
};

public sealed record UsuarioResponse
(
    Guid Id,
    string Nome,
    string Email,
    DateTime CriadoEm,
    DateTime? AtualizadoEm,
    bool Ativo
);

public sealed record ErroResponse(string Codigo, string Mensagem);