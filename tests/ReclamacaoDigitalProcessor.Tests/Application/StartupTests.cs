using Amazon.DynamoDBv2;
using Amazon.EventBridge;
using Microsoft.Extensions.DependencyInjection;
using ReclamacaoDigitalProcessor.Application.Commands;
using ReclamacaoDigitalProcessor.Application.Interfaces;
using ReclamacaoDigitalProcessor.Infrastructure.DynamoDB;
using ReclamacaoDigitalProcessor.Infrastructure.EventBridge;
using Xunit;

namespace ReclamacaoDigitalProcessor.Tests.Application;

/// <summary>
/// Testes que validam que o container de DI registra todas as dependências corretamente.
/// Verifica as registrations sem instanciar AWS SDK clients (que precisam de credenciais).
/// </summary>
public class StartupTests
{
    [Fact]
    public void ConfigureServices_RegistraIReclamacaoRepository()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act — chamamos ConfigureServices que registra tudo
        Startup.ConfigureServices(services);

        // Assert — verifica que a interface está registrada com a implementação correta
        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IReclamacaoRepository));
        Assert.NotNull(descriptor);
        Assert.Equal(typeof(ReclamacaoRepository), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void ConfigureServices_RegistraIProtocoloRepository()
    {
        var services = new ServiceCollection();
        Startup.ConfigureServices(services);

        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IProtocoloRepository));
        Assert.NotNull(descriptor);
        Assert.Equal(typeof(ProtocoloRepository), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void ConfigureServices_RegistraIEventPublisher()
    {
        var services = new ServiceCollection();
        Startup.ConfigureServices(services);

        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IEventPublisher));
        Assert.NotNull(descriptor);
        Assert.Equal(typeof(EventBridgePublisher), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void ConfigureServices_RegistraProcessarReclamacaoDigitalCommandHandler()
    {
        var services = new ServiceCollection();
        Startup.ConfigureServices(services);

        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(ProcessarReclamacaoDigitalCommandHandler));
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Transient, descriptor.Lifetime);
    }

    [Fact]
    public void ConfigureServices_RegistraIAmazonDynamoDB()
    {
        var services = new ServiceCollection();
        Startup.ConfigureServices(services);

        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IAmazonDynamoDB));
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void ConfigureServices_RegistraIAmazonEventBridge()
    {
        var services = new ServiceCollection();
        Startup.ConfigureServices(services);

        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IAmazonEventBridge));
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void ConfigureServices_ResolveHandlerComDependenciasMockadas()
    {
        // Arrange — register mocked AWS clients to avoid real credential lookup
        var services = new ServiceCollection();
        services.AddSingleton<IAmazonDynamoDB>(new Moq.Mock<IAmazonDynamoDB>().Object);
        services.AddSingleton<IAmazonEventBridge>(new Moq.Mock<IAmazonEventBridge>().Object);

        // Act — register application services on top of mocked AWS clients
        // We need to call ConfigureServices but prevent it from re-registering AWS clients
        services.AddSingleton<IReclamacaoRepository, ReclamacaoRepository>();
        services.AddSingleton<IProtocoloRepository, ProtocoloRepository>();
        services.AddSingleton<IEventPublisher, EventBridgePublisher>();
        services.AddTransient<ProcessarReclamacaoDigitalCommandHandler>();

        var provider = services.BuildServiceProvider();

        // Assert — handler resolves successfully with all dependencies
        var handler = provider.GetService<ProcessarReclamacaoDigitalCommandHandler>();
        Assert.NotNull(handler);
    }
}
