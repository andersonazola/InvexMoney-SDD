using System.Text.RegularExpressions;
using Invex.Application.Dtos.Response;
using Invex.Application.Interfaces;
using Invex.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Invex.Application;

public class MercadoApplication : IMercadoApplication
{
    private const int CodigoSelic = 432;
    private const int CodigoIpca = 13522;
    private const int CodigoPtax = 1;
    private const string SimboloIbovespa = "^BVSP";

    private const int LimiteAtivosBrapi = 300;
    private const int QuantidadeRanking = 5;
    private const int QuantidadeFaixaCotacoes = 12;
    private const int LimiteBusca = 6;

    private const string ChaveCacheAtivos = "mercado_ativos_elegiveis";
    private const string ChaveCacheIndicadores = "mercado_indicadores";
    private static readonly TimeSpan TempoCacheAtivos = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan TempoCacheIndicadores = TimeSpan.FromMinutes(5);

    // Aceita apenas ações ordinárias (3), preferenciais (4, 5, 6) e units (11) da B3.
    // Exclui mercado fracionário (final F), subscrições/direitos (ex.: AZUL97) e BDRs (34/35).
    private static readonly Regex RegexTickerElegivel = new("^[A-Z]{4}(3|4|5|6|11)$", RegexOptions.Compiled);

    private readonly IBrapiService _brapiService;
    private readonly IBancoCentralService _bancoCentralService;
    private readonly IMemoryCache _cache;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<MercadoApplication> _logger;

    public MercadoApplication(
        IBrapiService brapiService,
        IBancoCentralService bancoCentralService,
        IMemoryCache cache,
        TimeProvider timeProvider,
        ILogger<MercadoApplication> logger)
    {
        _brapiService = brapiService;
        _bancoCentralService = bancoCentralService;
        _cache = cache;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<IndicadoresMercadoResponse> ObterIndicadoresAsync()
    {
        if (_cache.TryGetValue(ChaveCacheIndicadores, out IndicadoresMercadoResponse emCache) && emCache != null)
            return emCache;

        var tarefaDolar = ObterDolarAsync();
        var tarefaSelic = ObterIndicadorSimplesBcbAsync("SELIC", "Selic (a.a.)", CodigoSelic, "%");
        var tarefaIpca = ObterIndicadorSimplesBcbAsync("IPCA", "IPCA (12m)", CodigoIpca, "%");
        var tarefaIbovespa = ObterIbovespaAsync();

        var indicadores = await Task.WhenAll(tarefaDolar, tarefaSelic, tarefaIpca, tarefaIbovespa);

        var resposta = new IndicadoresMercadoResponse
        {
            AtualizadoEm = _timeProvider.GetUtcNow().UtcDateTime,
            Indicadores = indicadores.ToList()
        };

        // Só guarda em cache se ao menos um indicador respondeu, evitando travar falha momentânea
        if (resposta.Indicadores.Any(i => i.Disponivel))
        {
            _cache.Set(ChaveCacheIndicadores, resposta, TempoCacheIndicadores);
        }

        return resposta;
    }

    public async Task<MercadoDestaquesResponse> ObterDestaquesAsync()
    {
        var ativosElegiveis = await ObterAtivosElegiveisAsync();

        var maioresAltas = ativosElegiveis
            .OrderByDescending(a => a.Variacao)
            .Take(QuantidadeRanking)
            .ToList();

        var maioresQuedas = ativosElegiveis
            .OrderBy(a => a.Variacao)
            .Take(QuantidadeRanking)
            .ToList();

        // A Brapi já devolve a lista ordenada por maior valor de mercado (marketCap desc)
        var faixaCotacoes = ativosElegiveis
            .Take(QuantidadeFaixaCotacoes)
            .ToList();

        var agoraBrasilia = ObterAgoraBrasilia();
        var pregaoAberto = VerificarPregaoAberto(agoraBrasilia);
        var dataReferencia = ObterDataReferenciaPregao(agoraBrasilia, pregaoAberto);

        return new MercadoDestaquesResponse
        {
            DataReferencia = dataReferencia,
            PregaoAberto = pregaoAberto,
            MaioresAltas = maioresAltas,
            MaioresQuedas = maioresQuedas,
            FaixaCotacoes = faixaCotacoes,
            AtivosSubindo = ativosElegiveis.Count(a => a.Variacao > 0),
            AtivosCaindo = ativosElegiveis.Count(a => a.Variacao < 0)
        };
    }

    public async Task<List<AtivoResponse>> BuscarAtivosAsync(string termo)
    {
        if (string.IsNullOrWhiteSpace(termo))
            return new List<AtivoResponse>();

        var termoLimpo = termo.Trim();
        var ativosElegiveis = await ObterAtivosElegiveisAsync();

        var encontrados = new List<AtivoResponse>();
        foreach (var ativo in ativosElegiveis)
        {
            var combinaTicker = ativo.Ticker.Contains(termoLimpo, StringComparison.OrdinalIgnoreCase);
            var combinaNome = ativo.Nome.Contains(termoLimpo, StringComparison.OrdinalIgnoreCase);

            if (combinaTicker || combinaNome)
            {
                encontrados.Add(ativo);
                if (encontrados.Count == LimiteBusca)
                    break;
            }
        }

        return encontrados;
    }

    private async Task<List<AtivoResponse>> ObterAtivosElegiveisAsync()
    {
        if (_cache.TryGetValue(ChaveCacheAtivos, out List<AtivoResponse> ativosEmCache) && ativosEmCache != null)
            return ativosEmCache;

        var ativosBrapi = await _brapiService.ObterAtivosAsync(LimiteAtivosBrapi);
        var elegiveis = new List<AtivoResponse>();

        foreach (var item in ativosBrapi)
        {
            if (item.IsActive == false)
                continue;

            var ticker = (item.Symbol ?? string.Empty).Trim().ToUpperInvariant();
            if (!EhTickerElegivel(ticker))
                continue;

            if (item.Quote?.LastPrice == null || item.Quote.LastPrice <= 0m)
                continue;

            elegiveis.Add(new AtivoResponse
            {
                Ticker = ticker,
                Nome = item.Name ?? string.Empty,
                Setor = item.Sector ?? string.Empty,
                Preco = item.Quote.LastPrice.Value,
                Variacao = item.Quote.ChangePercent ?? 0m
            });
        }

        if (elegiveis.Count > 0)
        {
            _cache.Set(ChaveCacheAtivos, elegiveis, TempoCacheAtivos);
        }

        return elegiveis;
    }

    private static bool EhTickerElegivel(string ticker)
    {
        if (string.IsNullOrWhiteSpace(ticker))
            return false;

        return RegexTickerElegivel.IsMatch(ticker);
    }

    private async Task<IndicadorResponse> ObterDolarAsync()
    {
        try
        {
            var registros = await _bancoCentralService.ObterUltimosRegistrosAsync(CodigoPtax, 2);
            if (registros.Count == 0)
                return CriarIndicadorIndisponivel("DOLAR", "Dólar", "BRL");

            var atual = registros[registros.Count - 1];
            decimal? variacao = null;

            if (registros.Count >= 2)
            {
                var anterior = registros[registros.Count - 2].Valor;
                if (anterior != 0m)
                {
                    variacao = Math.Round(((atual.Valor - anterior) / anterior) * 100m, 2);
                }
            }

            return new IndicadorResponse
            {
                Codigo = "DOLAR",
                Nome = "Dólar",
                Valor = atual.Valor,
                Variacao = variacao,
                Unidade = "BRL",
                DataReferencia = atual.Data,
                Disponivel = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao consultar PTAX (Dólar) no Banco Central.");
            return CriarIndicadorIndisponivel("DOLAR", "Dólar", "BRL");
        }
    }

    private async Task<IndicadorResponse> ObterIndicadorSimplesBcbAsync(string codigo, string nome, int codigoSerie, string unidade)
    {
        try
        {
            var registros = await _bancoCentralService.ObterUltimosRegistrosAsync(codigoSerie, 1);
            if (registros.Count == 0)
                return CriarIndicadorIndisponivel(codigo, nome, unidade);

            var atual = registros[registros.Count - 1];
            return new IndicadorResponse
            {
                Codigo = codigo,
                Nome = nome,
                Valor = atual.Valor,
                Variacao = null,
                Unidade = unidade,
                DataReferencia = atual.Data,
                Disponivel = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao consultar série {CodigoSerie} ({Nome}) no Banco Central.", codigoSerie, nome);
            return CriarIndicadorIndisponivel(codigo, nome, unidade);
        }
    }

    private async Task<IndicadorResponse> ObterIbovespaAsync()
    {
        try
        {
            var indice = await _brapiService.ObterIndiceAsync(SimboloIbovespa);
            if (indice?.RegularMarketPrice == null)
                return CriarIndicadorIndisponivel("IBOV", "Ibovespa", "PTS");

            decimal? variacao = indice.RegularMarketChangePercent.HasValue
                ? Math.Round(indice.RegularMarketChangePercent.Value, 2)
                : null;

            var agoraBrasilia = ObterAgoraBrasilia();
            var dataRef = ObterDataReferenciaPregao(agoraBrasilia, VerificarPregaoAberto(agoraBrasilia));

            return new IndicadorResponse
            {
                Codigo = "IBOV",
                Nome = "Ibovespa",
                Valor = indice.RegularMarketPrice.Value,
                Variacao = variacao,
                Unidade = "PTS",
                DataReferencia = dataRef.ToString("dd/MM/yyyy"),
                Disponivel = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao consultar índice Ibovespa ({Simbolo}) na Brapi.", SimboloIbovespa);
            return CriarIndicadorIndisponivel("IBOV", "Ibovespa", "PTS");
        }
    }

    private static IndicadorResponse CriarIndicadorIndisponivel(string codigo, string nome, string unidade)
    {
        return new IndicadorResponse
        {
            Codigo = codigo,
            Nome = nome,
            Valor = null,
            Variacao = null,
            Unidade = unidade,
            DataReferencia = null,
            Disponivel = false
        };
    }

    private DateTime ObterAgoraBrasilia()
    {
        var utc = _timeProvider.GetUtcNow();
        var fuso = ObterFusoBrasilia();
        return TimeZoneInfo.ConvertTime(utc, fuso).DateTime;
    }

    private static TimeZoneInfo ObterFusoBrasilia()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        }
    }

    private static bool VerificarPregaoAberto(DateTime agoraBrasilia)
    {
        if (agoraBrasilia.DayOfWeek == DayOfWeek.Saturday || agoraBrasilia.DayOfWeek == DayOfWeek.Sunday)
            return false;

        var hora = agoraBrasilia.TimeOfDay;
        var abertura = new TimeSpan(10, 0, 0);
        var fechamento = new TimeSpan(17, 0, 0);

        return hora >= abertura && hora < fechamento;
    }

    private static DateOnly ObterDataReferenciaPregao(DateTime agoraBrasilia, bool pregaoAberto)
    {
        var hoje = DateOnly.FromDateTime(agoraBrasilia);
        if (pregaoAberto)
            return hoje;

        if (agoraBrasilia.DayOfWeek == DayOfWeek.Saturday)
            return hoje.AddDays(-1);

        if (agoraBrasilia.DayOfWeek == DayOfWeek.Sunday)
            return hoje.AddDays(-2);

        // Em dia útil antes da abertura (10h), o último fechamento foi o dia útil anterior
        if (agoraBrasilia.TimeOfDay < new TimeSpan(10, 0, 0))
        {
            return agoraBrasilia.DayOfWeek == DayOfWeek.Monday
                ? hoje.AddDays(-3)
                : hoje.AddDays(-1);
        }

        // Em dia útil após o fechamento (17h), a referência é o fechamento de hoje
        return hoje;
    }
}
