namespace Invex.Application.Dtos.Response;

public class IndicadoresMercadoResponse
{
    public DateTime AtualizadoEm { get; set; }
    public List<IndicadorResponse> Indicadores { get; set; } = new();
}
