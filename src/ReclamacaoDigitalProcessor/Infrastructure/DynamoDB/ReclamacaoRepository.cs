using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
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

    public ReclamacaoRepository(IAmazonDynamoDB dynamoDb)
    {
        _dynamoDb = dynamoDb ?? throw new ArgumentNullException(nameof(dynamoDb));
        _tableName = Environment.GetEnvironmentVariable("RECLAMACOES_TABLE_NAME") ?? "Reclamacoes";
    }

    public async Task<bool> ExistsByIdAsync(Guid reclamacaoId, CancellationToken cancellationToken = default)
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

    public async Task PutAsync(Reclamacao reclamacao, CancellationToken cancellationToken = default)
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
}
