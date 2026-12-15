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

}



