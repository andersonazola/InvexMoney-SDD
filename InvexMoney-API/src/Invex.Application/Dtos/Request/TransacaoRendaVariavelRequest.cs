namespace Invex.Application.Dtos.Request;

public class TransacaoRendaVariavelRequest
{
    public string Ticker { get; set; }
    public string Categoria { get; set; }
    public string TipoOperacao { get; set; }
    public DateTime DataOperacao { get; set; }
    public decimal Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
}
