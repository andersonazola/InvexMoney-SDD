using System.Globalization;
using System.Net.Http.Json;
using Invex.Services.Dtos.Response;
using Invex.Services.Interfaces;

namespace Invex.Services.BancoCentral;

public class BancoCentralService : IBancoCentralService
{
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
            var registros = new List<BancoCentralRegistroResponse>();
            if (indices == null)
                return registros;

            foreach (var i in indices)
            {
                // O Banco Central retorna decimal com ponto; InvariantCulture evita depender do idioma do sistema operacional
                var valor = decimal.Parse(i.Valor, CultureInfo.InvariantCulture);
                registros.Add(new BancoCentralRegistroResponse
                {
                    Data = i.Data,
                    Valor = valor
                });
            }

            return registros;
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
}
