using System.Text.Json;
using Amazon.EventBridge;
using Amazon.EventBridge.Model;
using Microsoft.Extensions.Logging;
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
    private readonly ILogger<EventBridgePublisher> _logger;

    public EventBridgePublisher(IAmazonEventBridge eventBridge, ILogger<EventBridgePublisher> logger)
    {
        _eventBridge = eventBridge ?? throw new ArgumentNullException(nameof(eventBridge));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _eventBusName = Environment.GetEnvironmentVariable("EVENT_BUS_NAME") ?? "reclamacoes-bus";
    }

    public async Task PublicarReclamacaoRecebidaAsync(Reclamacao reclamacao, CancellationToken cancellationToken = default)
    {
        try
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

            var response = await _eventBridge.PutEventsAsync(request, cancellationToken);

            if (response.FailedEntryCount > 0)
            {
                _logger.LogError("Falha ao publicar evento no EventBridge. ReclamacaoId: {ReclamacaoId}, FailedEntryCount: {FailedEntryCount}, EventBus: {EventBus}",
                    reclamacao.ReclamacaoId, response.FailedEntryCount, _eventBusName);
                throw new InvalidOperationException($"Falha ao publicar evento no EventBridge. FailedEntryCount: {response.FailedEntryCount}");
            }
        }
        catch (InvalidOperationException)
        {
            // Já logado acima — re-throw sem log duplicado
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao publicar evento ReclamacaoRecebida no EventBridge. ReclamacaoId: {ReclamacaoId}, EventBus: {EventBus}",
                reclamacao.ReclamacaoId, _eventBusName);
            throw;
        }
    }
}
