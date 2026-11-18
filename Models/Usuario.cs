namespace ProjetoMinimalApi.Models;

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