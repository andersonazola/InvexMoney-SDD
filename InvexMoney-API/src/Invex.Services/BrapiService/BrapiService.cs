using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Invex.Services.Dtos.Response;
using Invex.Services.Interfaces;
using Microsoft.Extensions.Configuration;

namespace Invex.Services.Brapi;

public class BrapiService : IBrapiService
{
    private readonly HttpClient _client;

    public BrapiService(HttpClient client, IConfiguration config)
    {
        _client = client;
        _client.BaseAddress = new Uri("https://brapi.dev/");
        _client.Timeout = TimeSpan.FromSeconds(60);

        var token = config["Brapi:Token"];
        if (!string.IsNullOrWhiteSpace(token))
        {
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }

    public async Task<List<TickerResponse>> ObterAtivosAsync(int limite)
    {
        try
        {
            var response = await _client.GetFromJsonAsync<BrapiTickersResponse>($"/api/v2/tickers?type=stock&sortBy=marketCap&sortOrder=desc&limit={limite}");
            return response?.Results ?? new List<TickerResponse>();
        }
        catch (UnauthorizedAccessException)
        {
            throw new UnauthorizedAccessException("Você não tem permissão para executar esse método");
        }
        catch (Exception ex)
        {
            throw new Exception($"Falha interna, {ex.Message}");
        }
    }

    public async Task<BrapiQuoteItemResponse?> ObterIndiceAsync(string simbolo)
    {
        try
        {
            var simboloUrl = Uri.EscapeDataString(simbolo);
            var response = await _client.GetFromJsonAsync<BrapiQuoteResponse>($"/api/quote/{simboloUrl}");
            return response?.Results?.FirstOrDefault();
        }
        catch (UnauthorizedAccessException)
        {
            throw new UnauthorizedAccessException("Você não tem permissão para executar esse método");
        }
        catch (Exception ex)
        {
            throw new Exception($"Falha interna ao consultar índice {simbolo}, {ex.Message}", ex);
        }
    }

    public async Task<BrapiQuoteItemResponse?> ObterCotacaoAsync(string ticker)
    {
        if (string.IsNullOrWhiteSpace(ticker))
            return null;

        var tickerLimpo = ticker.Trim().ToUpperInvariant();
        var tickerUrl = Uri.EscapeDataString(tickerLimpo);

        using var respostaHttp = await _client.GetAsync($"/api/quote/{tickerUrl}");

        // 404 indica que o ticker não existe na Brapi (não é erro inesperado de rede).
        if (respostaHttp.StatusCode == HttpStatusCode.NotFound)
            return null;

        respostaHttp.EnsureSuccessStatusCode();

        var conteudo = await respostaHttp.Content.ReadFromJsonAsync<BrapiQuoteResponse>();
        return conteudo?.Results?.FirstOrDefault();
    }

    public async Task<Dictionary<string, BrapiQuoteItemResponse>> ObterCotacoesAsync(List<string> tickers)
    {
        var resultado = new Dictionary<string, BrapiQuoteItemResponse>(StringComparer.OrdinalIgnoreCase);
        if (tickers == null || tickers.Count == 0)
            return resultado;

        var tickersUnicos = NormalizarTickersUnicos(tickers);
        if (tickersUnicos.Count == 0)
            return resultado;

        // Tenta buscar em lote primeiro (mais rápido em planos que permitem múltiplos tickers).
        if (tickersUnicos.Count > 1)
        {
            var loteCarregado = await TentarObterCotacoesEmLoteAsync(tickersUnicos, resultado);
            if (loteCarregado)
                return resultado;
        }

        // Fallback individual: garante funcionamento no plano gratuito (1 ticker por requisição)
        // e impede que 1 ticker com falha derrube a cotação dos demais.
        foreach (var ticker in tickersUnicos)
        {
            try
            {
                var cotacao = await ObterCotacaoAsync(ticker);
                if (cotacao != null && !string.IsNullOrWhiteSpace(cotacao.Symbol))
                {
                    resultado[cotacao.Symbol.Trim().ToUpperInvariant()] = cotacao;
                }
            }
            catch
            {
                // Ignora a falha pontual; a camada Application identificará a ausência no dicionário
                // e devolverá aviso parcial mantendo os dados salvos do investidor (RN-14).
            }
        }

        return resultado;
    }

    public async Task<List<BrapiHistoricoItemResponse>> ObterHistoricoCotacaoAsync(string ticker, string range)
    {
        if (string.IsNullOrWhiteSpace(ticker))
            return new List<BrapiHistoricoItemResponse>();

        var tickerLimpo = ticker.Trim().ToUpperInvariant();
        var tickerUrl = Uri.EscapeDataString(tickerLimpo);
        var rangeUrl = Uri.EscapeDataString(range.Trim());

        using var respostaHttp = await _client.GetAsync($"/api/quote/{tickerUrl}?range={rangeUrl}&interval=1d");

        if (respostaHttp.StatusCode == HttpStatusCode.NotFound)
            return new List<BrapiHistoricoItemResponse>();

        respostaHttp.EnsureSuccessStatusCode();

        var conteudo = await respostaHttp.Content.ReadFromJsonAsync<BrapiQuoteResponse>();
        var item = conteudo?.Results?.FirstOrDefault();
        return item?.HistoricalDataPrice ?? new List<BrapiHistoricoItemResponse>();
    }

    private async Task<bool> TentarObterCotacoesEmLoteAsync(
        List<string> tickersUnicos,
        Dictionary<string, BrapiQuoteItemResponse> destino)
    {
        try
        {
            var simbolosEscapados = new List<string>();
            foreach (var ticker in tickersUnicos)
            {
                simbolosEscapados.Add(Uri.EscapeDataString(ticker));
            }

            var simbolosUrl = string.Join(",", simbolosEscapados);

            using var respostaHttp = await _client.GetAsync($"/api/quote/{simbolosUrl}");
            if (!respostaHttp.IsSuccessStatusCode)
                return false;

            var conteudo = await respostaHttp.Content.ReadFromJsonAsync<BrapiQuoteResponse>();
            if (conteudo?.Results == null || conteudo.Results.Count == 0)
                return false;

            foreach (var item in conteudo.Results)
            {
                if (!string.IsNullOrWhiteSpace(item.Symbol))
                {
                    destino[item.Symbol.Trim().ToUpperInvariant()] = item;
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static List<string> NormalizarTickersUnicos(List<string> tickers)
    {
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lista = new List<string>();

        foreach (var ticker in tickers)
        {
            if (string.IsNullOrWhiteSpace(ticker))
                continue;

            var limpo = ticker.Trim().ToUpperInvariant();
            if (vistos.Add(limpo))
                lista.Add(limpo);
        }

        return lista;
    }
}
