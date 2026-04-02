using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Microsoft.Extensions.Logging;
using ReclamacaoDigitalProcessor.Application.Interfaces;

namespace ReclamacaoDigitalProcessor.Infrastructure.DynamoDB;

/// <summary>
/// Implementação do contador atômico de protocolo via UpdateItem ADD (ADR-11).
/// Detalhes de implementação em TASK-A.6.
/// </summary>
public class ProtocoloRepository : IProtocoloRepository
{
    private readonly IAmazonDynamoDB _dynamoDb;
    private readonly string _tableName;
    private readonly ILogger<ProtocoloRepository> _logger;

    public ProtocoloRepository(IAmazonDynamoDB dynamoDb, ILogger<ProtocoloRepository> logger)
    {
        _dynamoDb = dynamoDb ?? throw new ArgumentNullException(nameof(dynamoDb));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _tableName = Environment.GetEnvironmentVariable("RECLAMACOES_TABLE_NAME") ?? "Reclamacoes";
    }

    public async Task<string> GerarProximoProtocoloAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var ano = DateTime.UtcNow.Year;

            var request = new UpdateItemRequest
            {
                TableName = _tableName,
                Key = new Dictionary<string, AttributeValue>
                {
                    { "PK", new AttributeValue { S = "CONTADOR#PROTOCOLO" } },
                    { "SK", new AttributeValue { S = $"ANO#{ano}" } }
                },
                UpdateExpression = "ADD Sequencial :inc",
                ExpressionAttributeValues = new Dictionary<string, AttributeValue>
                {
                    { ":inc", new AttributeValue { N = "1" } }
                },
                ReturnValues = ReturnValue.UPDATED_NEW
            };

            var response = await _dynamoDb.UpdateItemAsync(request, cancellationToken);
            var sequencial = int.Parse(response.Attributes["Sequencial"].N);

            return $"{ano}-{sequencial:D5}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao gerar próximo protocolo no DynamoDB. Tabela: {Tabela}", _tableName);
            throw;
        }
    }
}
