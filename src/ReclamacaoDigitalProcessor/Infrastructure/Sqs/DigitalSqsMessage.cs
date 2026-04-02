using System.Text.Json.Serialization;

namespace ReclamacaoDigitalProcessor.Infrastructure.Sqs;

/// <summary>
/// Contrato de entrada desserializado da fila SQS conforme seção 3 da Spec.
/// O ReclamacaoId é sempre gerado pelo Intake Handler — o Processor nunca o gera.
/// </summary>
public record DigitalSqsMessage(
    [property: JsonPropertyName("ReclamacaoId")] Guid ReclamacaoId,
    [property: JsonPropertyName("NomeCompleto")] string NomeCompleto,
    [property: JsonPropertyName("Email")] string Email,
    [property: JsonPropertyName("Cpf")] string Cpf,
    [property: JsonPropertyName("Telefone")] string? Telefone,
    [property: JsonPropertyName("TextoReclamacao")] string TextoReclamacao
);
