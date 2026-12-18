using Invex.Services.Dtos.Response;

namespace Invex.Services.Interfaces;

public interface IBancoCentralService
{
    Task<List<decimal>> ObterUltimosValores(int codigo, int quantidade);
    Task<List<BancoCentralRegistroResponse>> ObterUltimosRegistrosAsync(int codigo, int quantidade);
    Task<List<BancoCentralRegistroResponse>> ObterRegistrosPorPeriodoAsync(int codigo, DateTime dataInicial, DateTime dataFinal);
}
