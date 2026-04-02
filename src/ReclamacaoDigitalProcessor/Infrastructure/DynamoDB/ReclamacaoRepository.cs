using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Microsoft.Extensions.Logging;
using ReclamacaoDigitalProcessor.Application.Interfaces;
using ReclamacaoDigitalProcessor.Domain.Entities;

namespace ReclamacaoDigitalProcessor.Infrastructure.DynamoDB;

/// <summary>
/// Implementação concreta do IReclamacaoRepository usando DynamoDB.
/// Detalhes de implementação em TASK-A.6.
/// </summary>
public class ReclamacaoRepository : IReclamacaoRepository
{
    private readonly IAmazonDynamoDB _dynamoDb;
    private readonly string _tableName;
    private readonly ILogger<ReclamacaoRepository> _logger;

    public ReclamacaoRepository(IAmazonDynamoDB dynamoDb, ILogger<ReclamacaoRepository> logger)
    {
        _dynamoDb = dynamoDb ?? throw new ArgumentNullException(nameof(dynamoDb));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _tableName = Environment.GetEnvironmentVariable("RECLAMACOES_TABLE_NAME") ?? "Reclamacoes";
    }

    public async Task<bool> ExistsByIdAsync(Guid reclamacaoId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new GetItemRequest
            {
                TableName = _tableName,
                Key = new Dictionary<string, AttributeValue>
                {
                    { "PK", new AttributeValue { S = $"RECLAMACAO#{reclamacaoId}" } },
                    { "SK", new AttributeValue { S = "METADATA" } }
                },
                ProjectionExpression = "PK"
            };

            var response = await _dynamoDb.GetItemAsync(request, cancellationToken);
            return response.IsItemSet;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao verificar existência da reclamação no DynamoDB. ReclamacaoId: {ReclamacaoId}, Tabela: {Tabela}",
                reclamacaoId, _tableName);
            throw;
        }
    }

    public async Task PutAsync(Reclamacao reclamacao, CancellationToken cancellationToken = default)
    {
        try
        {
            var item = DynamoDbMapper.ToAttributeMap(reclamacao);

            var request = new PutItemRequest
            {
                TableName = _tableName,
                Item = item,
                ConditionExpression = "attribute_not_exists(PK)"
            };

            await _dynamoDb.PutItemAsync(request, cancellationToken);
        }
        catch (ConditionalCheckFailedException ex)
        {
            _logger.LogError(ex, "Reclamação já existe no DynamoDB (ConditionalCheckFailed). ReclamacaoId: {ReclamacaoId}, Tabela: {Tabela}",
                reclamacao.ReclamacaoId, _tableName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao persistir reclamação no DynamoDB. ReclamacaoId: {ReclamacaoId}, Tabela: {Tabela}",
                reclamacao.ReclamacaoId, _tableName);
            throw;
        }
    }
}
