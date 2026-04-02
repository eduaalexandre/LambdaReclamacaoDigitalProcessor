using System.Text.Json;
using Amazon.EventBridge;
using Amazon.EventBridge.Model;
using ReclamacaoDigitalProcessor.Application.Interfaces;
using ReclamacaoDigitalProcessor.Domain.Entities;

namespace ReclamacaoDigitalProcessor.Infrastructure.EventBridge;

/// <summary>
/// Implementação concreta do IEventPublisher usando EventBridge (Adapter Pattern).
/// Constrói o PutEventsRequest conforme schema canônico da seção 10.2 do SDD.
/// Detalhes de implementação em TASK-A.7.
/// </summary>
public class EventBridgePublisher : IEventPublisher
{
    private readonly IAmazonEventBridge _eventBridge;
    private readonly string _eventBusName;

    public EventBridgePublisher(IAmazonEventBridge eventBridge)
    {
        _eventBridge = eventBridge ?? throw new ArgumentNullException(nameof(eventBridge));
        _eventBusName = Environment.GetEnvironmentVariable("EVENT_BUS_NAME") ?? "reclamacoes-bus";
    }

    public async Task PublicarReclamacaoRecebidaAsync(Reclamacao reclamacao, CancellationToken cancellationToken = default)
    {
        var detail = new
        {
            ReclamacaoId = reclamacao.ReclamacaoId,
            Canal = reclamacao.Canal.ToString(),
            NomeReclamante = reclamacao.Reclamante.NomeCompleto,
            Cpf = reclamacao.Reclamante.Cpf,
            Email = reclamacao.Reclamante.Email,
            TextoReclamacao = reclamacao.TextoReclamacao,
            Status = reclamacao.Status.ToString(),
            RecebidoEm = reclamacao.RecebidoEm
        };

        var request = new PutEventsRequest
        {
            Entries = new List<PutEventsRequestEntry>
            {
                new PutEventsRequestEntry
                {
                    Source = "reclamacoes.digital",
                    DetailType = "reclamacao.recebida",
                    Detail = JsonSerializer.Serialize(detail),
                    EventBusName = _eventBusName
                }
            }
        };

        await _eventBridge.PutEventsAsync(request, cancellationToken);
    }
}
