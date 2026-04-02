using Microsoft.Extensions.Logging;
using ReclamacaoDigitalProcessor.Application.Interfaces;
using ReclamacaoDigitalProcessor.Domain.Entities;
using ReclamacaoDigitalProcessor.Domain.Exceptions;
using ReclamacaoDigitalProcessor.Domain.ValueObjects;

namespace ReclamacaoDigitalProcessor.Application.Commands;

/// <summary>
/// Command Handler conforme seção 5 — um caso de uso, um handler, uma responsabilidade.
/// Orquestra todos os passos do fluxo feliz sem lógica no entry point.
/// Detalhes de implementação serão completados nas Tasks A.4 e A.5.
/// </summary>
public class ProcessarReclamacaoDigitalCommandHandler
{
    private readonly IReclamacaoRepository _reclamacaoRepository;
    private readonly IProtocoloRepository _protocoloRepository;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILogger<ProcessarReclamacaoDigitalCommandHandler> _logger;

    public ProcessarReclamacaoDigitalCommandHandler(
        IReclamacaoRepository reclamacaoRepository,
        IProtocoloRepository protocoloRepository,
        IEventPublisher eventPublisher,
        ILogger<ProcessarReclamacaoDigitalCommandHandler> logger)
    {
        _reclamacaoRepository = reclamacaoRepository ?? throw new ArgumentNullException(nameof(reclamacaoRepository));
        _protocoloRepository = protocoloRepository ?? throw new ArgumentNullException(nameof(protocoloRepository));
        _eventPublisher = eventPublisher ?? throw new ArgumentNullException(nameof(eventPublisher));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Processa a reclamação digital conforme fluxo feliz da seção 5.
    /// Stub de orquestração — lógica completa será implementada na TASK-A.4.
    /// </summary>
    public async Task HandleAsync(ProcessarReclamacaoDigitalCommand command, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Iniciando processamento da reclamação. ReclamacaoId: {ReclamacaoId}", command.ReclamacaoId);

        try
        {
            // [2] Validar campos obrigatórios
            ValidarCamposObrigatorios(command);

            // [3] Verificar idempotência
            var jaExiste = await _reclamacaoRepository.ExistsByIdAsync(command.ReclamacaoId, cancellationToken);
            if (jaExiste)
            {
                _logger.LogInformation("Reclamação já existe (idempotência). ReclamacaoId: {ReclamacaoId}", command.ReclamacaoId);
                return; // Idempotência legítima — seção 6.2
            }

            // [4] Normalizar e sanitizar dados — stub
            var nomeNormalizado = command.NomeCompleto;
            var emailNormalizado = command.Email;
            var cpfNormalizado = command.Cpf;
            var textoSanitizado = command.TextoReclamacao;

            // [5] Gerar Protocolo via contador atômico
            var protocolo = await _protocoloRepository.GerarProximoProtocoloAsync(cancellationToken);

            // [6] Construir entidade Reclamacao via Rich Domain Model
            var reclamante = new Reclamante(nomeNormalizado, emailNormalizado, cpfNormalizado, command.Telefone);
            var reclamacao = Reclamacao.CriarDigital(
                command.ReclamacaoId,
                protocolo,
                reclamante,
                textoSanitizado,
                DateTimeOffset.UtcNow);

            // [7] Persistir no DynamoDB
            await _reclamacaoRepository.PutAsync(reclamacao, cancellationToken);

            // [8] Publicar ReclamacaoRecebidaEvent no EventBridge
            await _eventPublisher.PublicarReclamacaoRecebidaAsync(reclamacao, cancellationToken);

            _logger.LogInformation("Reclamação processada com sucesso. ReclamacaoId: {ReclamacaoId}, Protocolo: {Protocolo}",
                command.ReclamacaoId, protocolo);
        }
        catch (DomainException ex)
        {
            _logger.LogError(ex, "Erro de domínio ao processar reclamação. ReclamacaoId: {ReclamacaoId}", command.ReclamacaoId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao processar reclamação. ReclamacaoId: {ReclamacaoId}", command.ReclamacaoId);
            throw;
        }
    }

    private void ValidarCamposObrigatorios(ProcessarReclamacaoDigitalCommand command)
    {
        if (command.ReclamacaoId == Guid.Empty)
        {
            _logger.LogError("Validação falhou: ReclamacaoId é obrigatório.");
            throw new DomainException("ReclamacaoId é obrigatório.");
        }

        if (string.IsNullOrWhiteSpace(command.NomeCompleto))
        {
            _logger.LogError("Validação falhou: NomeCompleto é obrigatório. ReclamacaoId: {ReclamacaoId}", command.ReclamacaoId);
            throw new DomainException("NomeCompleto é obrigatório.");
        }

        if (string.IsNullOrWhiteSpace(command.Email))
        {
            _logger.LogError("Validação falhou: Email é obrigatório. ReclamacaoId: {ReclamacaoId}", command.ReclamacaoId);
            throw new DomainException("Email é obrigatório.");
        }

        if (string.IsNullOrWhiteSpace(command.Cpf))
        {
            _logger.LogError("Validação falhou: Cpf é obrigatório. ReclamacaoId: {ReclamacaoId}", command.ReclamacaoId);
            throw new DomainException("Cpf é obrigatório.");
        }

        if (string.IsNullOrWhiteSpace(command.TextoReclamacao))
        {
            _logger.LogError("Validação falhou: TextoReclamacao é obrigatório. ReclamacaoId: {ReclamacaoId}", command.ReclamacaoId);
            throw new DomainException("TextoReclamacao é obrigatório.");
        }
    }
}
