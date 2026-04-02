using Amazon.DynamoDBv2.Model;
using ReclamacaoDigitalProcessor.Domain.Entities;
using ReclamacaoDigitalProcessor.Domain.Enums;
using ReclamacaoDigitalProcessor.Domain.ValueObjects;

namespace ReclamacaoDigitalProcessor.Infrastructure.DynamoDB;

/// <summary>
/// Mapper bidirecional entre a entidade Reclamacao e Dictionary&lt;string, AttributeValue&gt;.
/// Cobre todos os campos da seção 11.5 do SDD incluindo opcionais e Version.
/// Detalhes de implementação em TASK-A.6.
/// </summary>
public static class DynamoDbMapper
{
    public static Dictionary<string, AttributeValue> ToAttributeMap(Reclamacao reclamacao)
    {
        var item = new Dictionary<string, AttributeValue>
        {
            { "PK", new AttributeValue { S = $"RECLAMACAO#{reclamacao.ReclamacaoId}" } },
            { "SK", new AttributeValue { S = "METADATA" } },
            { "ReclamacaoId", new AttributeValue { S = reclamacao.ReclamacaoId.ToString() } },
            { "Protocolo", new AttributeValue { S = reclamacao.Protocolo } },
            { "Canal", new AttributeValue { S = reclamacao.Canal.ToString() } },
            { "Status", new AttributeValue { S = reclamacao.Status.ToString() } },
            { "StatusGrupo", new AttributeValue { S = reclamacao.StatusGrupo } },
            { "NomeReclamante", new AttributeValue { S = reclamacao.Reclamante.NomeCompleto } },
            { "Email", new AttributeValue { S = reclamacao.Reclamante.Email } },
            { "Cpf", new AttributeValue { S = reclamacao.Reclamante.Cpf } },
            { "TextoReclamacao", new AttributeValue { S = reclamacao.TextoReclamacao } },
            { "RecebidoEm", new AttributeValue { S = reclamacao.RecebidoEm.ToString("o") } },
            { "PrazoSLA", new AttributeValue { S = reclamacao.PrazoSLA.ToString("o") } },
            { "Version", new AttributeValue { N = reclamacao.Version.ToString() } }
        };

        if (reclamacao.Reclamante.Telefone is not null)
        {
            item["Telefone"] = new AttributeValue { S = reclamacao.Reclamante.Telefone };
        }

        return item;
    }

    public static Reclamacao FromAttributeMap(Dictionary<string, AttributeValue> item)
    {
        var reclamante = new Reclamante(
            nomeCompleto: item["NomeReclamante"].S,
            email: item["Email"].S,
            cpf: item["Cpf"].S,
            telefone: item.ContainsKey("Telefone") ? item["Telefone"].S : null
        );

        return Reclamacao.Reconstituir(
            reclamacaoId: Guid.Parse(item["ReclamacaoId"].S),
            protocolo: item["Protocolo"].S,
            canal: Enum.Parse<CanalReclamacao>(item["Canal"].S),
            status: Enum.Parse<StatusReclamacao>(item["Status"].S),
            statusGrupo: item["StatusGrupo"].S,
            reclamante: reclamante,
            textoReclamacao: item["TextoReclamacao"].S,
            classificacao: null, // Será implementado na frente REQ-B
            resposta: null,      // Será implementado em frentes posteriores
            recebidoEm: DateTimeOffset.Parse(item["RecebidoEm"].S),
            prazoSLA: DateTimeOffset.Parse(item["PrazoSLA"].S),
            version: int.Parse(item["Version"].N)
        );
    }
}
