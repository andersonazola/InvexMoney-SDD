namespace Invex.Application.Dtos.Response;

public class MeusAtivosPortifolioResponse
{
    public bool CarteiraVazia { get; set; }
    public List<GrupoAtivosResponse> Grupos { get; set; } = new();
    public bool PossuiAvisoParcial { get; set; }
    public List<string> Avisos { get; set; } = new();
}

public class GrupoAtivosResponse
{
    public string CodigoGrupo { get; set; }
    public string TituloGrupo { get; set; }
    public int TotalItens { get; set; }
    public bool PossuiMais { get; set; }
    public List<ItemAtivoPortifolioResponse> Itens { get; set; } = new();
}

public class ItemAtivoPortifolioResponse
{
    public string Identificador { get; set; }
    public string Nome { get; set; }
    public decimal Quantidade { get; set; }
    public decimal PrecoMedio { get; set; }
    public decimal? CotacaoAtual { get; set; }
    public decimal SaldoAtual { get; set; }
    public decimal ResultadoValor { get; set; }
    public decimal ResultadoPercentual { get; set; }
    public bool CotacaoDisponivel { get; set; }
    public string AvisoItem { get; set; }
}
