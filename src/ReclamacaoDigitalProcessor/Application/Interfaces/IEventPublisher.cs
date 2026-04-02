using ReclamacaoDigitalProcessor.Domain.Entities;

namespace ReclamacaoDigitalProcessor.Application.Interfaces;

/// <summary>
/// Abstrai o EventBridge para publicação do evento reclamacao.recebida (Adapter Pattern).
/// Única interface que conhece o mecanismo de publicação (ADR-12).
/// </summary>
public interface IEventPublisher
{
    /// <summary>
    /// Publica o evento ReclamacaoRecebidaEvent no EventBridge custom bus
    /// conforme schema canônico da seção 10.2 do SDD.
    /// </summary>
    Task PublicarReclamacaoRecebidaAsync(Reclamacao reclamacao, CancellationToken cancellationToken = default);
}
