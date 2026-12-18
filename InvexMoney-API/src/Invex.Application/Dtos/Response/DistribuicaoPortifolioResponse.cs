namespace Invex.Application.Dtos.Response;

public class DistribuicaoPortifolioResponse
{
    public bool CarteiraVazia { get; set; }
    public decimal PatrimonioAtual { get; set; }
    public List<ItemDistribuicaoResponse> Itens { get; set; } = new();
    public bool PossuiAvisoParcial { get; set; }
    public List<string> Avisos { get; set; } = new();
}

public class ItemDistribuicaoResponse
{
    public string Identificador { get; set; }
    public string Nome { get; set; }
    public string Categoria { get; set; }
    public decimal SaldoAtual { get; set; }
    public decimal Percentual { get; set; }
    public bool CotacaoDisponivel { get; set; }
}
