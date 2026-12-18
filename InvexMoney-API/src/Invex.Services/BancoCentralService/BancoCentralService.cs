using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Invex.Services.Dtos.Response;
using Invex.Services.Interfaces;

namespace Invex.Services.BancoCentral;

public class BancoCentralService : IBancoCentralService
{
    // A API SGS do Banco Central limita consultas de séries diárias a janelas de até 10 anos.
    // Fatiar em blocos de 9 anos evita rejeição em títulos de longo prazo.
    private const int AnosPorBlocoConsulta = 9;

    private readonly HttpClient _client;

    public BancoCentralService(HttpClient client)
    {
        _client = client;
        _client.BaseAddress = new Uri("https://api.bcb.gov.br/");
        _client.Timeout = TimeSpan.FromSeconds(60);
    }

    public async Task<List<decimal>> ObterUltimosValores(int codigo, int quantidade)
    {
        var registros = await ObterUltimosRegistrosAsync(codigo, quantidade);
        var valores = new List<decimal>();

        foreach (var registro in registros)
        {
            valores.Add(registro.Valor);
        }

        return valores;
    }

    public async Task<List<BancoCentralRegistroResponse>> ObterUltimosRegistrosAsync(int codigo, int quantidade)
    {
        try
        {
            var indices = await _client.GetFromJsonAsync<List<BancoCentralResponse>>($"dados/serie/bcdata.sgs.{codigo}/dados/ultimos/{quantidade}?formato=json");
            return ConverterRegistros(indices);
        }
        catch (UnauthorizedAccessException)
        {
            throw new UnauthorizedAccessException("Você não tem permissão para executar esse método");
        }
        catch (Exception ex)
        {
            throw new Exception($"Erro ao executar método, {ex.Message}");
        }
    }

    public async Task<List<BancoCentralRegistroResponse>> ObterRegistrosPorPeriodoAsync(int codigo, DateTime dataInicial, DateTime dataFinal)
    {
        var inicioTotal = dataInicial.Date;
        var fimTotal = dataFinal.Date;

        if (fimTotal < inicioTotal)
            return new List<BancoCentralRegistroResponse>();

        var resultado = new List<BancoCentralRegistroResponse>();
        var inicioBloco = inicioTotal;

        while (inicioBloco <= fimTotal)
        {
            var fimBloco = inicioBloco.AddYears(AnosPorBlocoConsulta);
            if (fimBloco > fimTotal)
                fimBloco = fimTotal;

            var inicioTexto = inicioBloco.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            var fimTexto = fimBloco.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            var url = $"dados/serie/bcdata.sgs.{codigo}/dados?formato=json&dataInicial={inicioTexto}&dataFinal={fimTexto}";

            using var respostaHttp = await _client.GetAsync(url);

            // 404 ocorre quando não há publicações no intervalo (ex.: fim de semana ou mês ainda sem IPCA).
            if (respostaHttp.StatusCode != HttpStatusCode.NotFound)
            {
                respostaHttp.EnsureSuccessStatusCode();
                var indices = await respostaHttp.Content.ReadFromJsonAsync<List<BancoCentralResponse>>();
                var convertidos = ConverterRegistros(indices);
                resultado.AddRange(convertidos);
            }

            inicioBloco = fimBloco.AddDays(1);
        }

        return resultado;
    }

    private static List<BancoCentralRegistroResponse> ConverterRegistros(List<BancoCentralResponse>? indices)
    {
        var registros = new List<BancoCentralRegistroResponse>();
        if (indices == null)
            return registros;

        foreach (var item in indices)
        {
            // O Banco Central retorna decimal com ponto; InvariantCulture evita depender do idioma do sistema operacional.
            if (decimal.TryParse(item.Valor, NumberStyles.Any, CultureInfo.InvariantCulture, out var valor))
            {
                registros.Add(new BancoCentralRegistroResponse
                {
                    Data = item.Data,
                    Valor = valor
                });
            }
        }

        return registros;
    }
}
