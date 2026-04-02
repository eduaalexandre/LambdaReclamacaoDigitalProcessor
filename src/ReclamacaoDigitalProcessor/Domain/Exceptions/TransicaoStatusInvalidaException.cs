using ReclamacaoDigitalProcessor.Domain.Enums;

namespace ReclamacaoDigitalProcessor.Domain.Exceptions;

/// <summary>
/// Exceção lançada quando uma transição de status inválida é tentada
/// conforme tabela 11.4 do SDD.
/// </summary>
public class TransicaoStatusInvalidaException : DomainException
{
    public StatusReclamacao StatusAtual { get; }
    public StatusReclamacao StatusDesejado { get; }

    public TransicaoStatusInvalidaException(StatusReclamacao statusAtual, StatusReclamacao statusDesejado)
        : base($"Transição de status inválida: {statusAtual} → {statusDesejado}")
    {
        StatusAtual = statusAtual;
        StatusDesejado = statusDesejado;
    }
}
