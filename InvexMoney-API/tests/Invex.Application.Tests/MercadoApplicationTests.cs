using Invex.Application.Tests.Helpers;
using Invex.Services.Dtos.Response;
using Invex.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Invex.Application.Tests;

public class MercadoApplicationTests
{
    private readonly Mock<IBrapiService> _brapiMock = new();
    private readonly Mock<IBancoCentralService> _bcbMock = new();

    private MercadoApplication CriarSut(DateTimeOffset? agoraUtc = null)
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        // Padrão: quarta-feira 09/12/2026 às 14:00 UTC (11:00 em Brasília — pregão aberto)
        var tempo = new TempoFixoProvider(agoraUtc ?? new DateTimeOffset(2026, 12, 9, 14, 0, 0, TimeSpan.Zero));
        return new MercadoApplication(_brapiMock.Object, _bcbMock.Object, cache, tempo, NullLogger<MercadoApplication>.Instance);
    }

    private static TickerResponse CriarTicker(string symbol, string nome, decimal preco, decimal variacao, bool? isActive = true)
    {
        return new TickerResponse
        {
            Symbol = symbol,
            Name = nome,
            Sector = "Financeiro",
            IsActive = isActive,
            Quote = new QuoteResponse { LastPrice = preco, ChangePercent = variacao }
        };
    }

    [Fact]
    public async Task ObterDestaquesAsync_DeveFiltrarApenasAcoesEUnitsDaB3_QuandoBrapiRetornarFracionariosEOutrosPapeis()
    {
        // Arrange
        var listaBrapi = new List<TickerResponse>
        {
            CriarTicker("PETR4", "Petrobras PN", 38.42m, 1.57m),
            CriarTicker("VALE3", "Vale ON", 61.18m, -0.77m),
            CriarTicker("TAEE11", "Taesa Unit", 35.10m, 0.80m),
            CriarTicker("USIM5", "Usiminas PNA", 6.20m, 2.10m),
            CriarTicker("KLBN6", "Klabin PNB", 4.50m, 0.50m),
            CriarTicker("PRIO3F", "Prio Fracionário", 55.10m, -6.61m),
            CriarTicker("AZUL97", "Azul Subscrição", 0.65m, 30.00m),
            CriarTicker("AZUL99", "Azul Subscrição 99", 0.60m, 20.00m),
            CriarTicker("AAPL34", "Apple BDR", 60.00m, 5.00m),
            CriarTicker("ITUB4", "Itaú Inativo", 34.98m, 1.87m, isActive: false)
        };
        _brapiMock.Setup(b => b.ObterAtivosAsync(300)).ReturnsAsync(listaBrapi);
        var sut = CriarSut();

        // Act
        var resultado = await sut.ObterDestaquesAsync();

        // Assert
        var tickersRetornados = resultado.FaixaCotacoes.Select(a => a.Ticker).ToList();
        Assert.Equal(5, tickersRetornados.Count);
        Assert.Contains("PETR4", tickersRetornados);
        Assert.Contains("VALE3", tickersRetornados);
        Assert.Contains("TAEE11", tickersRetornados);
        Assert.Contains("USIM5", tickersRetornados);
        Assert.Contains("KLBN6", tickersRetornados);
        Assert.DoesNotContain("PRIO3F", tickersRetornados);
        Assert.DoesNotContain("AZUL97", tickersRetornados);
        Assert.DoesNotContain("AZUL99", tickersRetornados);
        Assert.DoesNotContain("AAPL34", tickersRetornados);
        Assert.DoesNotContain("ITUB4", tickersRetornados);
    }

    [Fact]
    public async Task ObterDestaquesAsync_DeveOrdenarAltasQuedasEContarCorretamente_QuandoHouverAtivosElegiveis()
    {
        // Arrange
        var listaBrapi = new List<TickerResponse>
        {
            CriarTicker("PETR4", "Petrobras", 38m, 3.5m),
            CriarTicker("ITUB4", "Itaú", 35m, 1.2m),
            CriarTicker("VALE3", "Vale", 61m, -2.4m),
            CriarTicker("BBAS3", "Banco do Brasil", 27m, -0.5m),
            CriarTicker("WEGE3", "WEG", 50m, 0m),
            CriarTicker("ABEV3", "Ambev", 12m, 5.0m)
        };
        _brapiMock.Setup(b => b.ObterAtivosAsync(300)).ReturnsAsync(listaBrapi);
        var sut = CriarSut();

        // Act
        var resultado = await sut.ObterDestaquesAsync();

        // Assert
        Assert.Equal("ABEV3", resultado.MaioresAltas[0].Ticker);
        Assert.Equal("PETR4", resultado.MaioresAltas[1].Ticker);
        Assert.Equal("VALE3", resultado.MaioresQuedas[0].Ticker);
        Assert.Equal("BBAS3", resultado.MaioresQuedas[1].Ticker);
        Assert.Equal(3, resultado.AtivosSubindo);
        Assert.Equal(2, resultado.AtivosCaindo);
    }

    [Fact]
    public async Task ObterDestaquesAsync_DeveLimitarFaixaCotacoesA12ItensNaOrdemDaBrapi_QuandoHouverMaisDe12Ativos()
    {
        // Arrange
        var listaBrapi = new List<TickerResponse>();
        for (int i = 0; i < 15; i++)
        {
            var letra = (char)('A' + i);
            listaBrapi.Add(CriarTicker($"{letra}BC{letra}4", $"Empresa {i}", 10m + i, 1m));
        }
        _brapiMock.Setup(b => b.ObterAtivosAsync(300)).ReturnsAsync(listaBrapi);
        var sut = CriarSut();

        // Act
        var resultado = await sut.ObterDestaquesAsync();

        // Assert
        Assert.Equal(12, resultado.FaixaCotacoes.Count);
        Assert.Equal("ABCA4", resultado.FaixaCotacoes[0].Ticker);
        Assert.Equal("LBCL4", resultado.FaixaCotacoes[11].Ticker);
    }

    [Fact]
    public async Task ObterDestaquesAsync_DeveIndicarPregaoAberto_QuandoForDiaUtilDentroDoHorarioDaB3()
    {
        // Arrange — quarta 09/12/2026 às 14:00 UTC = 11:00 Brasília
        _brapiMock.Setup(b => b.ObterAtivosAsync(300)).ReturnsAsync(new List<TickerResponse>());
        var sut = CriarSut(new DateTimeOffset(2026, 12, 9, 14, 0, 0, TimeSpan.Zero));

        // Act
        var resultado = await sut.ObterDestaquesAsync();

        // Assert
        Assert.True(resultado.PregaoAberto);
        Assert.Equal(new DateOnly(2026, 12, 9), resultado.DataReferencia);
    }

    [Fact]
    public async Task ObterDestaquesAsync_DeveIndicarPregaoFechadoEDataDeSexta_QuandoForSabado()
    {
        // Arrange — sábado 12/12/2026 às 15:00 UTC = 12:00 Brasília
        _brapiMock.Setup(b => b.ObterAtivosAsync(300)).ReturnsAsync(new List<TickerResponse>());
        var sut = CriarSut(new DateTimeOffset(2026, 12, 12, 15, 0, 0, TimeSpan.Zero));

        // Act
        var resultado = await sut.ObterDestaquesAsync();

        // Assert
        Assert.False(resultado.PregaoAberto);
        Assert.Equal(new DateOnly(2026, 12, 11), resultado.DataReferencia);
    }

    [Fact]
    public async Task ObterDestaquesAsync_DeveIndicarPregaoFechadoEDataDeSexta_QuandoForSegundaAntesDas10h()
    {
        // Arrange — segunda 14/12/2026 às 11:30 UTC = 08:30 Brasília
        _brapiMock.Setup(b => b.ObterAtivosAsync(300)).ReturnsAsync(new List<TickerResponse>());
        var sut = CriarSut(new DateTimeOffset(2026, 12, 14, 11, 30, 0, TimeSpan.Zero));

        // Act
        var resultado = await sut.ObterDestaquesAsync();

        // Assert
        Assert.False(resultado.PregaoAberto);
        Assert.Equal(new DateOnly(2026, 12, 11), resultado.DataReferencia);
    }

    [Fact]
    public async Task ObterIndicadoresAsync_DeveCalcularVariacaoDoDolarERetornarQuatroIndicadores_QuandoFontesResponderem()
    {
        // Arrange
        _bcbMock.Setup(b => b.ObterUltimosRegistrosAsync(1, 2)).ReturnsAsync(new List<BancoCentralRegistroResponse>
        {
            new() { Data = "10/12/2026", Valor = 5.00m },
            new() { Data = "11/12/2026", Valor = 5.10m }
        });
        _bcbMock.Setup(b => b.ObterUltimosRegistrosAsync(432, 1)).ReturnsAsync(new List<BancoCentralRegistroResponse>
        {
            new() { Data = "11/12/2026", Valor = 15.00m }
        });
        _bcbMock.Setup(b => b.ObterUltimosRegistrosAsync(13522, 1)).ReturnsAsync(new List<BancoCentralRegistroResponse>
        {
            new() { Data = "01/11/2026", Valor = 4.68m }
        });
        _brapiMock.Setup(b => b.ObterIndiceAsync("^BVSP")).ReturnsAsync(new BrapiQuoteItemResponse
        {
            Symbol = "^BVSP",
            RegularMarketPrice = 158412m,
            RegularMarketChangePercent = 0.92m
        });

        var sut = CriarSut();

        // Act
        var resultado = await sut.ObterIndicadoresAsync();

        // Assert
        Assert.Equal(4, resultado.Indicadores.Count);
        var dolar = resultado.Indicadores.Single(i => i.Codigo == "DOLAR");
        var ibov = resultado.Indicadores.Single(i => i.Codigo == "IBOV");

        Assert.True(dolar.Disponivel);
        Assert.Equal(5.10m, dolar.Valor);
        Assert.Equal(2.00m, dolar.Variacao);
        Assert.True(ibov.Disponivel);
        Assert.Equal(158412m, ibov.Valor);
        Assert.Equal(0.92m, ibov.Variacao);
    }

    [Fact]
    public async Task ObterIndicadoresAsync_DeveMarcarApenasIbovespaComoIndisponivel_QuandoBrapiFalhar()
    {
        // Arrange
        _bcbMock.Setup(b => b.ObterUltimosRegistrosAsync(1, 2)).ReturnsAsync(new List<BancoCentralRegistroResponse>
        {
            new() { Data = "11/12/2026", Valor = 5.42m }
        });
        _bcbMock.Setup(b => b.ObterUltimosRegistrosAsync(432, 1)).ReturnsAsync(new List<BancoCentralRegistroResponse>
        {
            new() { Data = "11/12/2026", Valor = 15.00m }
        });
        _bcbMock.Setup(b => b.ObterUltimosRegistrosAsync(13522, 1)).ReturnsAsync(new List<BancoCentralRegistroResponse>
        {
            new() { Data = "01/11/2026", Valor = 4.68m }
        });
        _brapiMock.Setup(b => b.ObterIndiceAsync("^BVSP")).ThrowsAsync(new Exception("Erro Brapi"));

        var sut = CriarSut();

        // Act
        var resultado = await sut.ObterIndicadoresAsync();

        // Assert
        Assert.True(resultado.Indicadores.Single(i => i.Codigo == "DOLAR").Disponivel);
        Assert.True(resultado.Indicadores.Single(i => i.Codigo == "SELIC").Disponivel);
        Assert.True(resultado.Indicadores.Single(i => i.Codigo == "IPCA").Disponivel);

        var ibov = resultado.Indicadores.Single(i => i.Codigo == "IBOV");
        Assert.False(ibov.Disponivel);
        Assert.Null(ibov.Valor);
    }

    [Fact]
    public async Task BuscarAtivosAsync_DeveFiltrarPorTickerENomeLimitandoA6EReaproveitarCache_QuandoTermoForValido()
    {
        // Arrange
        var listaBrapi = new List<TickerResponse>
        {
            CriarTicker("PETR4", "Petrobras PN", 38m, 1m),
            CriarTicker("PETR3", "Petrobras ON", 40m, 1m),
            CriarTicker("PRIO3", "PetroRio ON", 50m, 1m),
            CriarTicker("RECV3", "PetroReconcavo", 18m, 1m),
            CriarTicker("BRAV3", "Brava Petro", 20m, 1m),
            CriarTicker("PETZ3", "Petz ON", 4m, 1m),
            CriarTicker("PSSA3", "Porto Seguro Petro", 30m, 1m)
        };
        _brapiMock.Setup(b => b.ObterAtivosAsync(300)).ReturnsAsync(listaBrapi);
        var sut = CriarSut();

        // Act
        var primeiraBusca = await sut.BuscarAtivosAsync("petr");
        var segundaBusca = await sut.BuscarAtivosAsync("PETZ3");

        // Assert
        Assert.Equal(6, primeiraBusca.Count);
        Assert.Single(segundaBusca);
        Assert.Equal("PETZ3", segundaBusca[0].Ticker);
        // Garante que o cache evitou uma segunda chamada à Brapi
        _brapiMock.Verify(b => b.ObterAtivosAsync(300), Times.Once);
    }

    [Fact]
    public async Task BuscarAtivosAsync_DeveRetornarListaVazia_QuandoTermoForVazioOuInexistente()
    {
        // Arrange
        _brapiMock.Setup(b => b.ObterAtivosAsync(300)).ReturnsAsync(new List<TickerResponse>
        {
            CriarTicker("PETR4", "Petrobras", 38m, 1m)
        });
        var sut = CriarSut();

        // Act
        var vazio = await sut.BuscarAtivosAsync("   ");
        var inexistente = await sut.BuscarAtivosAsync("ZZZZ9");

        // Assert
        Assert.Empty(vazio);
        Assert.Empty(inexistente);
    }

    [Fact]
    public async Task ObterDestaquesAsync_DeveIgnorarAtivosSemCotacaoValida_QuandoQuoteForNuloOuPrecoZero()
    {
        // Arrange
        var listaBrapi = new List<TickerResponse>
        {
            CriarTicker("PETR4", "Petrobras PN", 38.42m, 1.57m),
            CriarTicker("VALE3", "Vale Sem Preço", 0m, 0m),
            new() { Symbol = "ITUB4", Name = "Itaú Sem Quote", IsActive = true, Quote = null }
        };
        _brapiMock.Setup(b => b.ObterAtivosAsync(300)).ReturnsAsync(listaBrapi);
        var sut = CriarSut();

        // Act
        var resultado = await sut.ObterDestaquesAsync();

        // Assert
        Assert.Single(resultado.FaixaCotacoes);
        Assert.Equal("PETR4", resultado.FaixaCotacoes[0].Ticker);
    }

    [Fact]
    public async Task ObterIndicadoresAsync_DeveUsarDataDeSextaNoIbovespaEReaproveitarCache_QuandoForSabado()
    {
        // Arrange — sábado 12/12/2026 às 15:00 UTC (12:00 Brasília)
        _bcbMock.Setup(b => b.ObterUltimosRegistrosAsync(It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync(new List<BancoCentralRegistroResponse> { new() { Data = "11/12/2026", Valor = 5.42m } });
        _brapiMock.Setup(b => b.ObterIndiceAsync("^BVSP")).ReturnsAsync(new BrapiQuoteItemResponse
        {
            Symbol = "^BVSP",
            RegularMarketPrice = 158412m,
            RegularMarketChangePercent = 0.92m
        });

        var sut = CriarSut(new DateTimeOffset(2026, 12, 12, 15, 0, 0, TimeSpan.Zero));

        // Act
        var primeira = await sut.ObterIndicadoresAsync();
        var segunda = await sut.ObterIndicadoresAsync();

        // Assert
        var ibov = primeira.Indicadores.Single(i => i.Codigo == "IBOV");
        Assert.Equal("11/12/2026", ibov.DataReferencia);
        Assert.Equal(4, segunda.Indicadores.Count);
        _brapiMock.Verify(b => b.ObterIndiceAsync("^BVSP"), Times.Once);
    }
}
