namespace Invex.Application.Dtos.Response;

public class ResumoPortifolioResponse
{
    public bool CarteiraVazia { get; set; }
    public string MensagemCarteiraVazia { get; set; }
    public decimal PatrimonioAtual { get; set; }
    public int QuantidadeAtivos { get; set; }
    public decimal TotalInvestido { get; set; }
    public decimal ResultadoValor { get; set; }
    public decimal ResultadoPercentual { get; set; }
    public bool PossuiAvisoParcial { get; set; }
    public List<string> Avisos { get; set; } = new();
    public DateTime AtualizadoEm { get; set; }
}
