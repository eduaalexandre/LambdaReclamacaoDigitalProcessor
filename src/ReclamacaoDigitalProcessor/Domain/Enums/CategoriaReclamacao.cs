namespace ReclamacaoDigitalProcessor.Domain.Enums;

/// <summary>
/// Categorias de classificação de reclamações conforme seção 11.3 do SDD.
/// </summary>
public enum CategoriaReclamacao
{
    NaoClassificada,
    Cobranca,
    Atendimento,
    Produto,
    Servico,
    Fraude,
    Outros
}
