using ReclamacaoDigitalProcessor.Domain.Entities;

namespace ReclamacaoDigitalProcessor.Application.Interfaces;

/// <summary>
/// Abstrai o acesso ao DynamoDB para operações com a entidade Reclamacao.
/// O handler nunca acessa o SDK da AWS diretamente (Repository Pattern).
/// </summary>
public interface IReclamacaoRepository
{
    /// <summary>
    /// Verifica se uma reclamação já existe (idempotência — seção 6.2).
    /// </summary>
    Task<bool> ExistsByIdAsync(Guid reclamacaoId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persiste a entidade no DynamoDB com ConditionExpression: attribute_not_exists(PK).
    /// Lança ConditionalCheckFailedException se o item já existir (seção 6.3).
    /// </summary>
    Task PutAsync(Reclamacao reclamacao, CancellationToken cancellationToken = default);
}
