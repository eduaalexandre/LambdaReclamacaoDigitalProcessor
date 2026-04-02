using Amazon.DynamoDBv2;
using Amazon.EventBridge;
using Microsoft.Extensions.DependencyInjection;
using ReclamacaoDigitalProcessor.Application.Commands;
using ReclamacaoDigitalProcessor.Application.Interfaces;
using ReclamacaoDigitalProcessor.Infrastructure.DynamoDB;
using ReclamacaoDigitalProcessor.Infrastructure.EventBridge;

namespace ReclamacaoDigitalProcessor;

/// <summary>
/// Configuração de DI — registra todas as interfaces e implementações.
/// </summary>
public static class Startup
{
    private static IServiceProvider? _serviceProvider;
    private static readonly object _lock = new();

    public static IServiceProvider ServiceProvider
    {
        get
        {
            if (_serviceProvider is null)
            {
                lock (_lock)
                {
                    _serviceProvider ??= ConfigureServices();
                }
            }
            return _serviceProvider;
        }
    }

    public static IServiceProvider ConfigureServices(IServiceCollection? services = null)
    {
        services ??= new ServiceCollection();

        // AWS SDK clients
        services.AddSingleton<IAmazonDynamoDB, AmazonDynamoDBClient>();
        services.AddSingleton<IAmazonEventBridge, AmazonEventBridgeClient>();

        // Repositories
        services.AddSingleton<IReclamacaoRepository, ReclamacaoRepository>();
        services.AddSingleton<IProtocoloRepository, ProtocoloRepository>();

        // Event publisher
        services.AddSingleton<IEventPublisher, EventBridgePublisher>();

        // Command handler
        services.AddTransient<ProcessarReclamacaoDigitalCommandHandler>();

        return services.BuildServiceProvider();
    }
}
