using Invex.Application.Dtos.Response;

namespace Invex.Application.Interfaces;

public interface IMercadoApplication
{
    Task<IndicadoresMercadoResponse> ObterIndicadoresAsync();
    Task<MercadoDestaquesResponse> ObterDestaquesAsync();
    Task<List<AtivoResponse>> BuscarAtivosAsync(string termo);
}
