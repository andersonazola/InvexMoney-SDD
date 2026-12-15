namespace Invex.Application.Dtos.Response;

public class MercadoDestaquesResponse
{
    public DateOnly DataReferencia { get; set; }
    public bool PregaoAberto { get; set; }
    public List<AtivoResponse> MaioresAltas { get; set; } = new();
    public List<AtivoResponse> MaioresQuedas { get; set; } = new();
    public List<AtivoResponse> FaixaCotacoes { get; set; } = new();
    public int AtivosSubindo { get; set; }
    public int AtivosCaindo { get; set; }
}
