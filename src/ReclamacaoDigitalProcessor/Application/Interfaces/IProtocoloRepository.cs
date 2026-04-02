namespace ReclamacaoDigitalProcessor.Application.Interfaces;

/// <summary>
/// Abstrai o contador atômico de protocolo no DynamoDB (ADR-11).
/// UpdateItem ADD 1 no Sequencial — PK=CONTADOR#PROTOCOLO / SK=ANO#{YYYY}.
/// </summary>
public interface IProtocoloRepository
{
    /// <summary>
    /// Gera o próximo número de protocolo no formato "YYYY-NNNNN".
    /// </summary>
    Task<string> GerarProximoProtocoloAsync(CancellationToken cancellationToken = default);
}
