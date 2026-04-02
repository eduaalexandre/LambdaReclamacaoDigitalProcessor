namespace ReclamacaoDigitalProcessor.Application.Commands;

/// <summary>
/// Comando que carrega os dados vindos do DigitalSqsMessage
/// para o handler processar.
/// </summary>
public record ProcessarReclamacaoDigitalCommand(
    Guid ReclamacaoId,
    string NomeCompleto,
    string Email,
    string Cpf,
    string? Telefone,
    string TextoReclamacao
);
