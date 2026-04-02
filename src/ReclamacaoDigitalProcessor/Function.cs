using System.Text.Json;
using Amazon.Lambda.Core;
using Amazon.Lambda.SQSEvents;
using Microsoft.Extensions.DependencyInjection;
using ReclamacaoDigitalProcessor.Application.Commands;
using ReclamacaoDigitalProcessor.Infrastructure.Sqs;

// Assembly attribute for Lambda serializer
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace ReclamacaoDigitalProcessor;

/// <summary>
/// Entry point Lambda (Humble Object) conforme seção 7.
/// Deserializa o SQSEvent, resolve o handler via DI e delega.
/// Zero lógica de negócio.
/// </summary>
public class Function
{
    private readonly ProcessarReclamacaoDigitalCommandHandler _handler;

    /// <summary>
    /// Construtor usado pelo runtime Lambda — resolve o handler via DI.
    /// </summary>
    public Function()
    {
        _handler = Startup.ServiceProvider.GetRequiredService<ProcessarReclamacaoDigitalCommandHandler>();
    }

    /// <summary>
    /// Construtor para testes — permite injetar o handler mockado.
    /// </summary>
    public Function(ProcessarReclamacaoDigitalCommandHandler handler)
    {
        _handler = handler ?? throw new ArgumentNullException(nameof(handler));
    }

    /// <summary>
    /// Handler invocado pelo SQS trigger. Processa cada mensagem individualmente.
    /// BatchSize=1 conforme template.yaml — sempre uma única mensagem por invocação.
    /// </summary>
    public async Task FunctionHandler(SQSEvent sqsEvent, ILambdaContext context)
    {
        foreach (var record in sqsEvent.Records)
        {
            context.Logger.LogInformation($"Processando mensagem SQS: {record.MessageId}");

            var sqsMessage = JsonSerializer.Deserialize<DigitalSqsMessage>(record.Body)
                ?? throw new InvalidOperationException("Falha ao deserializar DigitalSqsMessage do corpo da mensagem SQS.");

            var command = new ProcessarReclamacaoDigitalCommand(
                ReclamacaoId: sqsMessage.ReclamacaoId,
                NomeCompleto: sqsMessage.NomeCompleto,
                Email: sqsMessage.Email,
                Cpf: sqsMessage.Cpf,
                Telefone: sqsMessage.Telefone,
                TextoReclamacao: sqsMessage.TextoReclamacao
            );

            await _handler.HandleAsync(command);

            context.Logger.LogInformation($"Mensagem {record.MessageId} processada com sucesso.");
        }
    }
}
