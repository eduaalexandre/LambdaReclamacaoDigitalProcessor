namespace ReclamacaoDigitalProcessor.Domain.Enums;

/// <summary>
/// Status possíveis de uma reclamação conforme tabela 11.4 do SDD.
/// </summary>
public enum StatusReclamacao
{
    Recebida,
    EmAnalise,
    Respondida,
    Reaberta,
    Encerrada
}
