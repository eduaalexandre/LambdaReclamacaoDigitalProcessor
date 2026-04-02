using ReclamacaoDigitalProcessor.Domain.Exceptions;

namespace ReclamacaoDigitalProcessor.Domain.ValueObjects;

/// <summary>
/// Value Object que representa o reclamante com dados pessoais validados.
/// </summary>
public record Reclamante
{
    public string NomeCompleto { get; }
    public string Email { get; }
    public string Cpf { get; }
    public string? Telefone { get; }

    public Reclamante(string nomeCompleto, string email, string cpf, string? telefone)
    {
        if (string.IsNullOrWhiteSpace(nomeCompleto))
            throw new DomainException("NomeCompleto é obrigatório.");

        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Email é obrigatório.");

        if (string.IsNullOrWhiteSpace(cpf))
            throw new DomainException("CPF é obrigatório.");

        NomeCompleto = nomeCompleto;
        Email = email;
        Cpf = cpf;
        Telefone = string.IsNullOrWhiteSpace(telefone) ? null : telefone;
    }
}
