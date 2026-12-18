namespace Invex.Application.Dtos.Response;

public class AplicacaoRendaFixaResponse
{
    public int Id { get; set; }
    public string NomeTitulo { get; set; }
    public string TipoAplicacao { get; set; }
    public string TipoIndexador { get; set; }
    public decimal TaxaContratada { get; set; }
    public decimal ValorAplicado { get; set; }
    public DateTime DataAplicacao { get; set; }
    public DateTime? DataVencimento { get; set; }
    public DateTime? DataResgate { get; set; }
    public decimal? ValorResgatado { get; set; }
    public bool Ativa { get; set; }
    public DateTime DataCriacao { get; set; }
}
