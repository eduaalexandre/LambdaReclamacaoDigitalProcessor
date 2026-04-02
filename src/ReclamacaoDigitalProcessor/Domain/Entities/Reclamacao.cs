using ReclamacaoDigitalProcessor.Domain.Enums;
using ReclamacaoDigitalProcessor.Domain.Exceptions;
using ReclamacaoDigitalProcessor.Domain.ValueObjects;

namespace ReclamacaoDigitalProcessor.Domain.Entities;

/// <summary>
/// Entidade raiz do Rich Domain Model conforme seção 11.1 do SDD.
/// Encapsula invariantes e transições de status (tabela 11.4).
/// </summary>
public class Reclamacao
{
    public Guid ReclamacaoId { get; private set; }
    public string Protocolo { get; private set; } = string.Empty;
    public CanalReclamacao Canal { get; private set; }
    public StatusReclamacao Status { get; private set; }
    public string StatusGrupo { get; private set; } = string.Empty;
    public Reclamante Reclamante { get; private set; } = null!;
    public string TextoReclamacao { get; private set; } = string.Empty;
    public Classificacao? Classificacao { get; private set; }
    public RespostaAtendente? Resposta { get; private set; }
    public DateTimeOffset RecebidoEm { get; private set; }
    public DateTimeOffset PrazoSLA { get; private set; }
    public int Version { get; private set; }

    // Required for DynamoDB deserialization / mapper
    private Reclamacao() { }

    /// <summary>
    /// Factory method para criar nova reclamação com status Recebida.
    /// Usado exclusivamente pelo Processor no fluxo feliz.
    /// </summary>
    public static Reclamacao CriarDigital(
        Guid reclamacaoId,
        string protocolo,
        Reclamante reclamante,
        string textoReclamacao,
        DateTimeOffset recebidoEm)
    {
        if (reclamacaoId == Guid.Empty)
            throw new DomainException("ReclamacaoId não pode ser vazio.");

        if (string.IsNullOrWhiteSpace(protocolo))
            throw new DomainException("Protocolo é obrigatório.");

        if (string.IsNullOrWhiteSpace(textoReclamacao))
            throw new DomainException("TextoReclamacao é obrigatório.");

        return new Reclamacao
        {
            ReclamacaoId = reclamacaoId,
            Protocolo = protocolo,
            Canal = CanalReclamacao.Digital,
            Status = StatusReclamacao.Recebida,
            StatusGrupo = "ATIVO",
            Reclamante = reclamante,
            TextoReclamacao = textoReclamacao,
            Classificacao = null,
            Resposta = null,
            RecebidoEm = recebidoEm,
            PrazoSLA = recebidoEm.AddDays(10),
            Version = 1
        };
    }

    /// <summary>
    /// Reconstitui a entidade a partir de dados persistidos (mapper).
    /// </summary>
    public static Reclamacao Reconstituir(
        Guid reclamacaoId,
        string protocolo,
        CanalReclamacao canal,
        StatusReclamacao status,
        string statusGrupo,
        Reclamante reclamante,
        string textoReclamacao,
        Classificacao? classificacao,
        RespostaAtendente? resposta,
        DateTimeOffset recebidoEm,
        DateTimeOffset prazoSLA,
        int version)
    {
        return new Reclamacao
        {
            ReclamacaoId = reclamacaoId,
            Protocolo = protocolo,
            Canal = canal,
            Status = status,
            StatusGrupo = statusGrupo,
            Reclamante = reclamante,
            TextoReclamacao = textoReclamacao,
            Classificacao = classificacao,
            Resposta = resposta,
            RecebidoEm = recebidoEm,
            PrazoSLA = prazoSLA,
            Version = version
        };
    }

    /// <summary>
    /// Transiciona o status respeitando a tabela 11.4 do SDD.
    /// Lança TransicaoStatusInvalidaException para transições não permitidas.
    /// </summary>
    public void TransicionarStatus(StatusReclamacao novoStatus)
    {
        if (!TransicaoPermitida(Status, novoStatus))
            throw new TransicaoStatusInvalidaException(Status, novoStatus);

        Status = novoStatus;

        // Atualiza StatusGrupo conforme status
        StatusGrupo = novoStatus == StatusReclamacao.Encerrada ? "ENCERRADO" : "ATIVO";
    }

    /// <summary>
    /// Verifica se a reclamação está encerrada.
    /// </summary>
    public bool EstaEncerrada => Status == StatusReclamacao.Encerrada;

    /// <summary>
    /// Verifica se o SLA está em risco (faltam 2 dias ou menos para
    /// o prazo e a reclamação ainda não foi respondida/encerrada).
    /// </summary>
    public bool SlaEmRisco(DateTimeOffset agora)
    {
        if (EstaEncerrada || Status == StatusReclamacao.Respondida)
            return false;

        var diasRestantes = (PrazoSLA - agora).TotalDays;
        return diasRestantes <= 2 && diasRestantes > 0;
    }

    /// <summary>
    /// Verifica se o SLA foi violado (prazo expirou sem resposta/encerramento).
    /// </summary>
    public bool SlaViolado(DateTimeOffset agora)
    {
        if (EstaEncerrada || Status == StatusReclamacao.Respondida)
            return false;

        return agora > PrazoSLA;
    }

    /// <summary>
    /// Tabela 11.4 do SDD — transições válidas de status.
    /// Recebida → EmAnalise
    /// EmAnalise → Respondida
    /// Respondida → Encerrada
    /// Respondida → Reaberta
    /// Reaberta → EmAnalise
    /// </summary>
    private static bool TransicaoPermitida(StatusReclamacao atual, StatusReclamacao novo)
    {
        return (atual, novo) switch
        {
            (StatusReclamacao.Recebida, StatusReclamacao.EmAnalise) => true,
            (StatusReclamacao.EmAnalise, StatusReclamacao.Respondida) => true,
            (StatusReclamacao.Respondida, StatusReclamacao.Encerrada) => true,
            (StatusReclamacao.Respondida, StatusReclamacao.Reaberta) => true,
            (StatusReclamacao.Reaberta, StatusReclamacao.EmAnalise) => true,
            _ => false
        };
    }
}
