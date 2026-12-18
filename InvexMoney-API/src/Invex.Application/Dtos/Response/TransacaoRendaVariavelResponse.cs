namespace Invex.Application.Dtos.Response;

public class TransacaoRendaVariavelResponse
{
    public int Id { get; set; }
    public string Ticker { get; set; }
    public string NomeAtivo { get; set; }
    public string Categoria { get; set; }
    public string TipoOperacao { get; set; }
    public DateTime DataOperacao { get; set; }
    public decimal Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
    public decimal ValorTotal { get; set; }
    public DateTime DataCriacao { get; set; }
}
