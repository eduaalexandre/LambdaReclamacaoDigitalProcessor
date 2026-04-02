using System.Text.Json;
using Amazon.Lambda.Core;
using Amazon.Lambda.SQSEvents;
using Moq;
using ReclamacaoDigitalProcessor.Application.Commands;
using ReclamacaoDigitalProcessor.Application.Interfaces;
using ReclamacaoDigitalProcessor.Domain.Entities;
using Xunit;

namespace ReclamacaoDigitalProcessor.Tests.Application;

/// <summary>
/// Testes unitários para Function.cs — valida que o entry point
/// delega corretamente ao handler (Humble Object).
/// </summary>
public class FunctionTests
{
    private readonly Mock<IReclamacaoRepository> _reclamacaoRepoMock;
    private readonly Mock<IProtocoloRepository> _protocoloRepoMock;
    private readonly Mock<IEventPublisher> _eventPublisherMock;
    private readonly Mock<ILambdaContext> _contextMock;
    private readonly Mock<ILambdaLogger> _loggerMock;

    public FunctionTests()
    {
        _reclamacaoRepoMock = new Mock<IReclamacaoRepository>();
        _protocoloRepoMock = new Mock<IProtocoloRepository>();
        _eventPublisherMock = new Mock<IEventPublisher>();
        _contextMock = new Mock<ILambdaContext>();
        _loggerMock = new Mock<ILambdaLogger>();
        _contextMock.Setup(c => c.Logger).Returns(_loggerMock.Object);
    }

    [Fact]
    public async Task FunctionHandler_DeserializaSqsMessageEDelegaAoHandler()
    {
        // Arrange
        var reclamacaoId = Guid.NewGuid();
        var messageBody = JsonSerializer.Serialize(new
        {
            ReclamacaoId = reclamacaoId,
            NomeCompleto = "João Silva",
            Email = "joao@email.com",
            Cpf = "12345678901",
            Telefone = (string?)null,
            TextoReclamacao = "Cobrança indevida na fatura"
        });

        var sqsEvent = new SQSEvent
        {
            Records = new List<SQSEvent.SQSMessage>
            {
                new SQSEvent.SQSMessage
                {
                    MessageId = "msg-001",
                    Body = messageBody
                }
            }
        };

        _reclamacaoRepoMock
            .Setup(r => r.ExistsByIdAsync(reclamacaoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _protocoloRepoMock
            .Setup(r => r.GerarProximoProtocoloAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync("2026-00001");

        var handler = new ProcessarReclamacaoDigitalCommandHandler(
            _reclamacaoRepoMock.Object,
            _protocoloRepoMock.Object,
            _eventPublisherMock.Object
        );

        var function = new Function(handler);

        // Act
        await function.FunctionHandler(sqsEvent, _contextMock.Object);

        // Assert — handler was invoked (verificamos que as dependências foram chamadas)
        _reclamacaoRepoMock.Verify(
            r => r.ExistsByIdAsync(reclamacaoId, It.IsAny<CancellationToken>()),
            Times.Once);
        _protocoloRepoMock.Verify(
            r => r.GerarProximoProtocoloAsync(It.IsAny<CancellationToken>()),
            Times.Once);
        _reclamacaoRepoMock.Verify(
            r => r.PutAsync(It.IsAny<Reclamacao>(), It.IsAny<CancellationToken>()),
            Times.Once);
        _eventPublisherMock.Verify(
            e => e.PublicarReclamacaoRecebidaAsync(It.IsAny<Reclamacao>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task FunctionHandler_CorpoInvalido_LancaExcecao()
    {
        // Arrange
        var sqsEvent = new SQSEvent
        {
            Records = new List<SQSEvent.SQSMessage>
            {
                new SQSEvent.SQSMessage
                {
                    MessageId = "msg-002",
                    Body = "{ invalid json }"
                }
            }
        };

        var handler = new ProcessarReclamacaoDigitalCommandHandler(
            _reclamacaoRepoMock.Object,
            _protocoloRepoMock.Object,
            _eventPublisherMock.Object
        );

        var function = new Function(handler);

        // Act & Assert
        await Assert.ThrowsAsync<JsonException>(
            () => function.FunctionHandler(sqsEvent, _contextMock.Object));
    }

    [Fact]
    public async Task FunctionHandler_MensagemComTelefone_DelegaCorretamente()
    {
        // Arrange
        var reclamacaoId = Guid.NewGuid();
        var messageBody = JsonSerializer.Serialize(new
        {
            ReclamacaoId = reclamacaoId,
            NomeCompleto = "Maria Santos",
            Email = "maria@email.com",
            Cpf = "98765432100",
            Telefone = "11999998888",
            TextoReclamacao = "Problema com cartão de crédito"
        });

        var sqsEvent = new SQSEvent
        {
            Records = new List<SQSEvent.SQSMessage>
            {
                new SQSEvent.SQSMessage
                {
                    MessageId = "msg-003",
                    Body = messageBody
                }
            }
        };

        _reclamacaoRepoMock
            .Setup(r => r.ExistsByIdAsync(reclamacaoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        _protocoloRepoMock
            .Setup(r => r.GerarProximoProtocoloAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync("2026-00002");

        var handler = new ProcessarReclamacaoDigitalCommandHandler(
            _reclamacaoRepoMock.Object,
            _protocoloRepoMock.Object,
            _eventPublisherMock.Object
        );

        var function = new Function(handler);

        // Act
        await function.FunctionHandler(sqsEvent, _contextMock.Object);

        // Assert
        _reclamacaoRepoMock.Verify(
            r => r.PutAsync(
                It.Is<Reclamacao>(rec => rec.Reclamante.Telefone == "11999998888"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
