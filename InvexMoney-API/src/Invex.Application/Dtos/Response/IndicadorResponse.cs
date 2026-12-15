namespace Invex.Application.Dtos.Response;

public class IndicadorResponse
{
    public string Codigo { get; set; } = string.Empty;
    public string Nome { get; set; } = string.Empty;
    public decimal? Valor { get; set; }
    public decimal? Variacao { get; set; }
    public string Unidade { get; set; } = string.Empty;
    public string DataReferencia { get; set; }
    public bool Disponivel { get; set; }
}
