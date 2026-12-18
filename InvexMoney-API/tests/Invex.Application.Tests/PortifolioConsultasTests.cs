using Invex.Application.Tests.Helpers;
using Invex.Domain.Entidades;
using Invex.Domain.Enums;
using Invex.Repository.Interfaces;
using Invex.Services.Dtos.Response;
using Invex.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Invex.Application.Tests;

public class PortifolioConsultasTests
{
    private readonly Mock<IPortifolioRepository> _repoMock = new();
    private readonly Mock<IBrapiService> _brapiMock = new();
    private readonly Mock<IBancoCentralService> _bcbMock = new();

    // 16/12/2026 às 15:00 UTC (12:00 Brasília)
    private static readonly DateTimeOffset AgoraPadraoUtc = new(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);
    private static readonly DateTime HojeBrasilia = new(2026, 12, 16);

    private PortifolioApplication CriarSut()
    {
        var cache = new MemoryCache(new MemoryCacheOptions());
        var tempo = new TempoFixoProvider(AgoraPadraoUtc);
        return new PortifolioApplication(
            _repoMock.Object,
            _brapiMock.Object,
            _bcbMock.Object,
            cache,
            tempo,
            NullLogger<PortifolioApplication>.Instance);
    }

    [Fact]
    public async Task ObterResumoAsync_DeveConsolidarRendaVariavelERendaFixaCorretamente()
    {
        // Arrange (CA-12): PETR4 (200 x 35,80 = 7.160 investido; cotação 38,42 -> 7.684) + CDB 100% CDI (1000 -> 1010)
        var transacoes = new List<TransacaoRendaVariavel>
        {
            new(1, "PETR4", "Petrobras PN", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 11, 1), 200m, 35.80m, HojeBrasilia)
        };
        var rf = CriarRendaFixaComId(1, 1, "CDB 100% CDI", TipoIndexadorRendaFixa.PercentualCdi, 100m, 1000m, new DateTime(2026, 12, 14), new DateTime(2027, 12, 14));

        _repoMock.Setup(r => r.ListarTransacoesPorUsuarioAsync(1)).ReturnsAsync(transacoes);
        _repoMock.Setup(r => r.ListarAplicacoesRendaFixaPorUsuarioAsync(1)).ReturnsAsync(new List<AplicacaoRendaFixa> { rf });
        _brapiMock.Setup(b => b.ObterCotacoesAsync(It.IsAny<List<string>>())).ReturnsAsync(new Dictionary<string, BrapiQuoteItemResponse>(StringComparer.OrdinalIgnoreCase)
        {
            ["PETR4"] = new() { Symbol = "PETR4", ShortName = "Petrobras PN", RegularMarketPrice = 38.42m }
        });
        _bcbMock.Setup(b => b.ObterRegistrosPorPeriodoAsync(12, It.IsAny<DateTime>(), It.IsAny<DateTime>())).ReturnsAsync(new List<BancoCentralRegistroResponse>
        {
            new() { Data = "15/12/2026", Valor = 1.0m }
        });

        var sut = CriarSut();

        // Act
        var resumo = await sut.ObterResumoAsync(1);

        // Assert: Patrimônio = 7684 + 1010 = 8694; Investido = 7160 + 1000 = 8160; Resultado = +534 (+6,54%)
        Assert.False(resumo.CarteiraVazia);
        Assert.False(resumo.PossuiAvisoParcial);
        Assert.Equal(2, resumo.QuantidadeAtivos);
        Assert.Equal(8694.00m, resumo.PatrimonioAtual);
        Assert.Equal(8160.00m, resumo.TotalInvestido);
        Assert.Equal(534.00m, resumo.ResultadoValor);
        Assert.Equal(6.54m, resumo.ResultadoPercentual);
    }

    [Fact]
    public async Task ObterDistribuicaoAsync_DeveRetornarTodosOsAtivosSemOutrosESomar100PorCento()
    {
        // Arrange (CA-13 + borda de arredondamento): 12 ativos (não agrupa em "Outros")
        var transacoes = new List<TransacaoRendaVariavel>();
        var cotacoes = new Dictionary<string, BrapiQuoteItemResponse>(StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i <= 12; i++)
        {
            var ticker = $"ATV{i:00}3";
            transacoes.Add(new(1, ticker, $"Ativo {i}", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 10, 1), 10m, 10m, HojeBrasilia));
            cotacoes[ticker] = new() { Symbol = ticker, ShortName = $"Ativo {i}", RegularMarketPrice = 10m };
        }

        _repoMock.Setup(r => r.ListarTransacoesPorUsuarioAsync(1)).ReturnsAsync(transacoes);
        _repoMock.Setup(r => r.ListarAplicacoesRendaFixaPorUsuarioAsync(1)).ReturnsAsync(new List<AplicacaoRendaFixa>());
        _brapiMock.Setup(b => b.ObterCotacoesAsync(It.IsAny<List<string>>())).ReturnsAsync(cotacoes);

        var sut = CriarSut();

        // Act
        var distribuicao = await sut.ObterDistribuicaoAsync(1);

        // Assert: retorna todos os 12 sem "Outros" e a soma fecha exatamente em 100,00%
        Assert.Equal(12, distribuicao.Itens.Count);
        Assert.DoesNotContain(distribuicao.Itens, i => i.Identificador.Equals("Outros", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(100.00m, distribuicao.Itens.Sum(i => i.Percentual));
    }

    [Fact]
    public async Task ObterMeusAtivosAsync_DeveRetornar4ListasNaOrdemFixaComLimite10EExpandirNoVerTodos()
    {
        // Arrange (CA-16, CA-17): 11 ações + 1 BDR (total 12 em Ações), 1 FII, 1 ETF, 1 Renda Fixa
        var transacoes = new List<TransacaoRendaVariavel>();
        var cotacoes = new Dictionary<string, BrapiQuoteItemResponse>(StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i <= 11; i++)
        {
            var ticker = $"ACA{i:00}3";
            transacoes.Add(new(1, ticker, $"Ação {i}", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 10, 1), 10m, 10m, HojeBrasilia));
            cotacoes[ticker] = new() { Symbol = ticker, ShortName = $"Ação {i}", RegularMarketPrice = 10m + i };
        }

        // BDR entra no grupo Ações (RN-11)
        transacoes.Add(new(1, "AAPL34", "Apple BDR", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 10, 1), 5m, 50m, HojeBrasilia));
        cotacoes["AAPL34"] = new() { Symbol = "AAPL34", ShortName = "Apple BDR", RegularMarketPrice = 60m };

        transacoes.Add(new(1, "MXRF11", "Maxi Renda FII", CategoriaAtivo.Fii, TipoOperacao.Compra, new DateTime(2026, 10, 1), 100m, 10m, HojeBrasilia));
        cotacoes["MXRF11"] = new() { Symbol = "MXRF11", ShortName = "Maxi Renda FII", RegularMarketPrice = 10.50m };

        transacoes.Add(new(1, "BOVA11", "iShares Ibovespa ETF", CategoriaAtivo.Etf, TipoOperacao.Compra, new DateTime(2026, 10, 1), 10m, 120m, HojeBrasilia));
        cotacoes["BOVA11"] = new() { Symbol = "BOVA11", ShortName = "iShares Ibovespa ETF", RegularMarketPrice = 125m };

        var rf = CriarRendaFixaComId(1, 1, "Tesouro Prefixado", TipoIndexadorRendaFixa.Prefixado, 12m, 2000m, new DateTime(2026, 11, 1), new DateTime(2028, 11, 1));

        _repoMock.Setup(r => r.ListarTransacoesPorUsuarioAsync(1)).ReturnsAsync(transacoes);
        _repoMock.Setup(r => r.ListarAplicacoesRendaFixaPorUsuarioAsync(1)).ReturnsAsync(new List<AplicacaoRendaFixa> { rf });
        _brapiMock.Setup(b => b.ObterCotacoesAsync(It.IsAny<List<string>>())).ReturnsAsync(cotacoes);

        var sut = CriarSut();

        // Act 1: modo padrão (limite 10)
        var padrao = await sut.ObterMeusAtivosAsync(1, verTodos: false);

        // Act 2: ver todos na categoria Acoes
        var expandido = await sut.ObterMeusAtivosAsync(1, verTodos: true, categoria: "Acoes");

        // Assert ordem fixa das 4 listas: Acoes -> Fiis -> Etfs -> RendaFixa
        Assert.Equal(4, padrao.Grupos.Count);
        Assert.Equal("Acoes", padrao.Grupos[0].CodigoGrupo);
        Assert.Equal("Fiis", padrao.Grupos[1].CodigoGrupo);
        Assert.Equal("Etfs", padrao.Grupos[2].CodigoGrupo);
        Assert.Equal("RendaFixa", padrao.Grupos[3].CodigoGrupo);

        // Assert corte de 10 no modo padrão
        Assert.Equal(12, padrao.Grupos[0].TotalItens);
        Assert.True(padrao.Grupos[0].PossuiMais);
        Assert.Equal(10, padrao.Grupos[0].Itens.Count);

        // Assert expansão no verTodos=true
        Assert.Equal(12, expandido.Grupos[0].TotalItens);
        Assert.False(expandido.Grupos[0].PossuiMais);
        Assert.Equal(12, expandido.Grupos[0].Itens.Count);
        Assert.Contains(expandido.Grupos[0].Itens, i => i.Identificador == "AAPL34");
    }

    [Theory]
    [InlineData("DesdeInicio")]
    [InlineData("1M")]
    [InlineData("3M")]
    [InlineData("6M")]
    [InlineData("12M")]
    public async Task ObterDesempenhoAsync_DeveAceitarTodosOs5PeriodosValidos(string periodo)
    {
        // Arrange (CA-14)
        var transacoes = new List<TransacaoRendaVariavel>
        {
            new(1, "PETR4", "Petrobras PN", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 12, 10), 100m, 35m, HojeBrasilia)
        };
        _repoMock.Setup(r => r.ListarTransacoesPorUsuarioAsync(1)).ReturnsAsync(transacoes);
        _repoMock.Setup(r => r.ListarAplicacoesRendaFixaPorUsuarioAsync(1)).ReturnsAsync(new List<AplicacaoRendaFixa>());
        _brapiMock.Setup(b => b.ObterHistoricoCotacaoAsync("PETR4", It.IsAny<string>())).ReturnsAsync(new List<BrapiHistoricoItemResponse>
        {
            new() { Date = new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds(), Close = 35m },
            new() { Date = new DateTimeOffset(2026, 12, 11, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds(), Close = 38.50m },
            new() { Date = new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds(), Close = 36.575m },
            new() { Date = new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds(), Close = 38.00m }
        });

        var sut = CriarSut();

        // Act
        var desempenho = await sut.ObterDesempenhoAsync(1, periodo);

        // Assert
        Assert.False(desempenho.CarteiraVazia);
        Assert.Equal(periodo, desempenho.Periodo);
        Assert.NotEmpty(desempenho.Serie);
        Assert.Equal(10.00m, desempenho.MaiorAltaPercentual);
        Assert.Equal(-5.00m, desempenho.MaiorQuedaPercentual);
        Assert.True(desempenho.VolatilidadePercentual > 0m);
    }

    [Fact]
    public async Task ObterDesempenhoAsync_DeveLancarArgumentException_QuandoPeriodoForInvalido()
    {
        // Arrange (CA-15)
        var sut = CriarSut();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => sut.ObterDesempenhoAsync(1, "2A"));
    }

    [Fact]
    public async Task Consultas_DeveRetornarCarteiraVaziaComTotaisZerados_QuandoInvestidorNaoPossuirAtivos()
    {
        // Arrange (CA-18)
        _repoMock.Setup(r => r.ListarTransacoesPorUsuarioAsync(1)).ReturnsAsync(new List<TransacaoRendaVariavel>());
        _repoMock.Setup(r => r.ListarAplicacoesRendaFixaPorUsuarioAsync(1)).ReturnsAsync(new List<AplicacaoRendaFixa>());
        var sut = CriarSut();

        // Act
        var resumo = await sut.ObterResumoAsync(1);
        var distribuicao = await sut.ObterDistribuicaoAsync(1);
        var meusAtivos = await sut.ObterMeusAtivosAsync(1);
        var desempenho = await sut.ObterDesempenhoAsync(1, "DesdeInicio");

        // Assert
        Assert.True(resumo.CarteiraVazia);
        Assert.False(string.IsNullOrWhiteSpace(resumo.MensagemCarteiraVazia));
        Assert.Equal(0m, resumo.PatrimonioAtual);
        Assert.Equal(0, resumo.QuantidadeAtivos);

        Assert.True(distribuicao.CarteiraVazia);
        Assert.Empty(distribuicao.Itens);

        Assert.True(meusAtivos.CarteiraVazia);
        Assert.Equal(4, meusAtivos.Grupos.Count);
        Assert.All(meusAtivos.Grupos, g => Assert.Empty(g.Itens));

        Assert.True(desempenho.CarteiraVazia);
        Assert.Empty(desempenho.Serie);

        // Não deve desperdiçar chamadas em APIs externas quando carteira está vazia
        _brapiMock.Verify(b => b.ObterCotacoesAsync(It.IsAny<List<string>>()), Times.Never);
        _bcbMock.Verify(b => b.ObterRegistrosPorPeriodoAsync(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public async Task Consultas_DeveRetornarAvisoParcialPreservandoDadosSalvos_QuandoBrapiEBancoCentralFalharem()
    {
        // Arrange (CA-19): Brapi lança erro e Banco Central lança erro
        var transacoes = new List<TransacaoRendaVariavel>
        {
            new(1, "PETR4", "Petrobras PN", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 11, 1), 100m, 35.00m, HojeBrasilia)
        };
        var rf = CriarRendaFixaComId(1, 1, "CDB 110% CDI", TipoIndexadorRendaFixa.PercentualCdi, 110m, 5000m, new DateTime(2026, 11, 1), new DateTime(2028, 11, 1));

        _repoMock.Setup(r => r.ListarTransacoesPorUsuarioAsync(1)).ReturnsAsync(transacoes);
        _repoMock.Setup(r => r.ListarAplicacoesRendaFixaPorUsuarioAsync(1)).ReturnsAsync(new List<AplicacaoRendaFixa> { rf });
        _brapiMock.Setup(b => b.ObterCotacoesAsync(It.IsAny<List<string>>())).ThrowsAsync(new HttpRequestException("Brapi fora do ar"));
        _bcbMock.Setup(b => b.ObterRegistrosPorPeriodoAsync(12, It.IsAny<DateTime>(), It.IsAny<DateTime>())).ThrowsAsync(new HttpRequestException("BCB timeout"));

        var sut = CriarSut();

        // Act
        var meusAtivos = await sut.ObterMeusAtivosAsync(1);

        // Assert: não derruba a requisição, gera aviso parcial e preserva quantidade, preço médio e valor aplicado
        Assert.False(meusAtivos.CarteiraVazia);
        Assert.True(meusAtivos.PossuiAvisoParcial);
        Assert.NotEmpty(meusAtivos.Avisos);

        var acao = Assert.Single(meusAtivos.Grupos[0].Itens);
        Assert.Equal("PETR4", acao.Identificador);
        Assert.Equal(100m, acao.Quantidade);
        Assert.Equal(35.00m, acao.PrecoMedio);
        Assert.Null(acao.CotacaoAtual);
        Assert.False(acao.CotacaoDisponivel);
        Assert.Equal(3500.00m, acao.SaldoAtual);

        var rendaFixa = Assert.Single(meusAtivos.Grupos[3].Itens);
        Assert.Equal("CDB 110% CDI", rendaFixa.Nome);
        Assert.Equal(5000.00m, rendaFixa.PrecoMedio);
        Assert.Equal(5000.00m, rendaFixa.SaldoAtual);
        Assert.False(rendaFixa.CotacaoDisponivel);
    }

    [Fact]
    public async Task ObterResumoAsync_DeveLancarUnauthorizedAccessException_QuandoUsuarioIdForInvalido()
    {
        // Arrange (CA-01)
        var sut = CriarSut();

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => sut.ObterResumoAsync(0));
    }

    [Fact]
    public async Task ObterDesempenhoAsync_NaoDeveGerarQuedaFalsaNoResgateDeRendaFixa_QuandoValorResgatadoForNulo()
    {
        // Arrange (Achado 1 do Debugger): CDB Prefixado 12% a.a. aplicado em 01/12 e resgatado em 16/12 sem ValorResgatado informado
        var rfResgatada = new AplicacaoRendaFixa(
            1,
            "CDB Prefixado 12%",
            TipoAplicacaoRendaFixa.Cdb,
            TipoIndexadorRendaFixa.Prefixado,
            12m,
            10000m,
            new DateTime(2026, 12, 1),
            new DateTime(2027, 12, 1),
            new DateTime(2026, 12, 16),
            null,
            HojeBrasilia);
        typeof(AplicacaoRendaFixa).GetProperty("Id")!.SetValue(rfResgatada, 1);

        _repoMock.Setup(r => r.ListarTransacoesPorUsuarioAsync(1)).ReturnsAsync(new List<TransacaoRendaVariavel>());
        _repoMock.Setup(r => r.ListarAplicacoesRendaFixaPorUsuarioAsync(1)).ReturnsAsync(new List<AplicacaoRendaFixa> { rfResgatada });

        var sut = CriarSut();

        // Act
        var desempenho = await sut.ObterDesempenhoAsync(1, "DesdeInicio");

        // Assert: um título prefixado positivo que foi resgatado jamais deve registrar queda artificial
        Assert.False(desempenho.CarteiraVazia);
        Assert.Equal(0m, desempenho.MaiorQuedaPercentual);
        Assert.True(desempenho.MaiorAltaPercentual > 0m);
    }

    [Fact]
    public async Task ObterResumoAsync_NaoDeveCachearSerieVaziaDoBancoCentral_QuandoPrimeiraConsultaRetornarVazio()
    {
        // Arrange (Achado 4 do Debugger): 1ª chamada BCB retorna vazio (404 temporário); 2ª chamada retorna taxa válida
        var rf = CriarRendaFixaComId(1, 1, "CDB 100% CDI", TipoIndexadorRendaFixa.PercentualCdi, 100m, 1000m, new DateTime(2026, 12, 14), new DateTime(2027, 12, 14));

        _repoMock.Setup(r => r.ListarTransacoesPorUsuarioAsync(1)).ReturnsAsync(new List<TransacaoRendaVariavel>());
        _repoMock.Setup(r => r.ListarAplicacoesRendaFixaPorUsuarioAsync(1)).ReturnsAsync(new List<AplicacaoRendaFixa> { rf });
        _bcbMock.SetupSequence(b => b.ObterRegistrosPorPeriodoAsync(12, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(new List<BancoCentralRegistroResponse>())
            .ReturnsAsync(new List<BancoCentralRegistroResponse> { new() { Data = "15/12/2026", Valor = 1.0m } });

        var sut = CriarSut();

        // Act
        var primeiroResumo = await sut.ObterResumoAsync(1);
        var segundoResumo = await sut.ObterResumoAsync(1);

        // Assert: 2ª consulta não ficou presa no cache vazio e refletiu o rendimento de 1% (R$ 1.010,00)
        Assert.Equal(1000.00m, primeiroResumo.PatrimonioAtual);
        Assert.Equal(1010.00m, segundoResumo.PatrimonioAtual);
        _bcbMock.Verify(b => b.ObterRegistrosPorPeriodoAsync(12, It.IsAny<DateTime>(), It.IsAny<DateTime>()), Times.Exactly(2));
    }

    private static AplicacaoRendaFixa CriarRendaFixaComId(
        int id,
        int usuarioId,
        string nome,
        TipoIndexadorRendaFixa indexador,
        decimal taxa,
        decimal valorAplicado,
        DateTime dataAplicacao,
        DateTime dataVencimento)
    {
        var entidade = new AplicacaoRendaFixa(
            usuarioId, nome, TipoAplicacaoRendaFixa.Cdb, indexador, taxa, valorAplicado, dataAplicacao, dataVencimento, null, null, HojeBrasilia);

        typeof(AplicacaoRendaFixa).GetProperty("Id")!.SetValue(entidade, id);
        return entidade;
    }
}
