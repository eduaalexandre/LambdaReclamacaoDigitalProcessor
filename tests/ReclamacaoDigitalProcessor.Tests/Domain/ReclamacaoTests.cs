using ReclamacaoDigitalProcessor.Domain.Entities;
using ReclamacaoDigitalProcessor.Domain.Enums;
using ReclamacaoDigitalProcessor.Domain.Exceptions;
using ReclamacaoDigitalProcessor.Domain.ValueObjects;
using Xunit;

namespace ReclamacaoDigitalProcessor.Tests.Domain;

/// <summary>
/// Stub de testes para a entidade Reclamacao.
/// Testes completos serão implementados na TASK-A.2.
/// </summary>
public class ReclamacaoTests
{
    [Fact]
    public void CriarDigital_StatusInicialRecebida()
    {
        // Arrange
        var reclamante = new Reclamante("João Silva", "joao@email.com", "000.000.000-00", null);

        // Act
        var reclamacao = Reclamacao.CriarDigital(
            Guid.NewGuid(),
            "2026-00001",
            reclamante,
            "Cobrança indevida",
            DateTimeOffset.UtcNow);

        // Assert
        Assert.Equal(StatusReclamacao.Recebida, reclamacao.Status);
        Assert.Equal(CanalReclamacao.Digital, reclamacao.Canal);
        Assert.Equal("ATIVO", reclamacao.StatusGrupo);
        Assert.Equal(1, reclamacao.Version);
    }

    [Fact]
    public void CriarDigital_PrazoSLA_RecebidoEmMais10Dias()
    {
        // Arrange
        var reclamante = new Reclamante("João Silva", "joao@email.com", "000.000.000-00", null);
        var recebidoEm = new DateTimeOffset(2026, 4, 1, 10, 0, 0, TimeSpan.Zero);

        // Act
        var reclamacao = Reclamacao.CriarDigital(
            Guid.NewGuid(),
            "2026-00001",
            reclamante,
            "Cobrança indevida",
            recebidoEm);

        // Assert
        Assert.Equal(recebidoEm.AddDays(10), reclamacao.PrazoSLA);
    }
}
