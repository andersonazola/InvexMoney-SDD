namespace Invex.Application.Dtos.Response;

public class DesempenhoPortifolioResponse
{
    public bool CarteiraVazia { get; set; }
    public string Periodo { get; set; }
    public decimal MaiorAltaPercentual { get; set; }
    public decimal MaiorQuedaPercentual { get; set; }
    public decimal VolatilidadePercentual { get; set; }
    public List<PontoDesempenhoResponse> Serie { get; set; } = new();
    public bool PossuiAvisoParcial { get; set; }
    public List<string> Avisos { get; set; } = new();
}

public class PontoDesempenhoResponse
{
    public DateTime Data { get; set; }
    public decimal ValorCarteira { get; set; }
    public decimal RetornoAcumuladoPercentual { get; set; }
}
