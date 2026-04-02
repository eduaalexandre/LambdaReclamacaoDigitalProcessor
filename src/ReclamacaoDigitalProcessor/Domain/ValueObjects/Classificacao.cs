using ReclamacaoDigitalProcessor.Domain.Enums;

namespace ReclamacaoDigitalProcessor.Domain.ValueObjects;

/// <summary>
/// Value Object que representa a classificação da reclamação.
/// Será preenchido na frente REQ-B (classificação automática).
/// Stub para TASK-A.1.
/// </summary>
public record Classificacao
{
    public CategoriaReclamacao Categoria { get; }
    public string? Subcategoria { get; }
    public double? Confianca { get; }

    public Classificacao(CategoriaReclamacao categoria, string? subcategoria = null, double? confianca = null)
    {
        Categoria = categoria;
        Subcategoria = subcategoria;
        Confianca = confianca;
    }
}
