using Invex.Services.Dtos.Response;

namespace Invex.Services.Interfaces;

public interface IBrapiService
{
    Task<List<TickerResponse>> ObterAtivosAsync(int limite);
    Task<BrapiQuoteItemResponse?> ObterIndiceAsync(string simbolo);
    Task<BrapiQuoteItemResponse?> ObterCotacaoAsync(string ticker);
    Task<Dictionary<string, BrapiQuoteItemResponse>> ObterCotacoesAsync(List<string> tickers);
    Task<List<BrapiHistoricoItemResponse>> ObterHistoricoCotacaoAsync(string ticker, string range);
}
