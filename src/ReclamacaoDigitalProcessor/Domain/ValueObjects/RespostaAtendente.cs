using ReclamacaoDigitalProcessor.Domain.Exceptions;

namespace ReclamacaoDigitalProcessor.Domain.ValueObjects;

/// <summary>
/// Value Object que representa a resposta do atendente à reclamação.
/// Será preenchido em frentes posteriores. Stub para TASK-A.1.
/// </summary>
public record RespostaAtendente
{
    public string Texto { get; }
    public string NomeAtendente { get; }
    public DateTimeOffset RespondidoEm { get; }

    public RespostaAtendente(string texto, string nomeAtendente, DateTimeOffset respondidoEm)
    {
        if (string.IsNullOrWhiteSpace(texto))
            throw new DomainException("Texto da resposta é obrigatório.");

        if (string.IsNullOrWhiteSpace(nomeAtendente))
            throw new DomainException("Nome do atendente é obrigatório.");

        Texto = texto;
        NomeAtendente = nomeAtendente;
        RespondidoEm = respondidoEm;
    }
}
