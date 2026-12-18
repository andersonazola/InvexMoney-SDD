using Invex.Application.Dtos.Request;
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

public class PortifolioLancamentosTests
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
    public async Task CadastrarTransacaoAsync_DevePersistirCompraFracionariaValida_QuandoTickerExistirNaB3()
    {
        // Arrange (CA-03)
        _brapiMock.Setup(b => b.ObterCotacaoAsync("PETR4")).ReturnsAsync(new BrapiQuoteItemResponse
        {
            Symbol = "PETR4",
            ShortName = "Petrobras PN",
            RegularMarketPrice = 38.42m
        });
        _repoMock.Setup(r => r.ListarTransacoesPorTickerAsync(1, "PETR4")).ReturnsAsync(new List<TransacaoRendaVariavel>());
        _repoMock.Setup(r => r.CriarTransacaoAsync(It.IsAny<TransacaoRendaVariavel>())).ReturnsAsync(42);

        var sut = CriarSut();
        var request = new TransacaoRendaVariavelRequest
        {
            Ticker = "petr4",
            Categoria = "Acao",
            TipoOperacao = "Compra",
            DataOperacao = new DateTime(2026, 12, 10),
            Quantidade = 10.5m,
            PrecoUnitario = 35.80m
        };

        // Act
        var resposta = await sut.CadastrarTransacaoAsync(1, request);

        // Assert
        Assert.Equal(42, resposta.Id);
        Assert.Equal("PETR4", resposta.Ticker);
        Assert.Equal("Petrobras PN", resposta.NomeAtivo);
        Assert.Equal("Acoes", resposta.Categoria);
        Assert.Equal(10.5m, resposta.Quantidade);
        Assert.Equal(375.90m, resposta.ValorTotal);
        _repoMock.Verify(r => r.CriarTransacaoAsync(It.IsAny<TransacaoRendaVariavel>()), Times.Once);
    }

    [Fact]
    public async Task CadastrarTransacaoAsync_DeveRejeitarComArgumentException_QuandoTickerNaoExistirNaB3()
    {
        // Arrange (CA-06)
        _brapiMock.Setup(b => b.ObterCotacaoAsync("XXXX9")).ReturnsAsync((BrapiQuoteItemResponse?)null);
        var sut = CriarSut();

        var request = new TransacaoRendaVariavelRequest
        {
            Ticker = "XXXX9",
            Categoria = "Acao",
            TipoOperacao = "Compra",
            DataOperacao = new DateTime(2026, 12, 10),
            Quantidade = 10m,
            PrecoUnitario = 10m
        };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => sut.CadastrarTransacaoAsync(1, request));
        _repoMock.Verify(r => r.CriarTransacaoAsync(It.IsAny<TransacaoRendaVariavel>()), Times.Never);
    }

    [Fact]
    public async Task CadastrarTransacaoAsync_DeveRejeitarVendaAcimaDoSaldo_SemPersistirNoBanco()
    {
        // Arrange (CA-06)
        _brapiMock.Setup(b => b.ObterCotacaoAsync("VALE3")).ReturnsAsync(new BrapiQuoteItemResponse
        {
            Symbol = "VALE3",
            ShortName = "Vale ON",
            RegularMarketPrice = 61.18m
        });
        _repoMock.Setup(r => r.ListarTransacoesPorTickerAsync(1, "VALE3")).ReturnsAsync(new List<TransacaoRendaVariavel>
        {
            new(1, "VALE3", "Vale ON", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 11, 1), 20m, 60m, HojeBrasilia)
        });

        var sut = CriarSut();
        var request = new TransacaoRendaVariavelRequest
        {
            Ticker = "VALE3",
            Categoria = "Acao",
            TipoOperacao = "Venda",
            DataOperacao = new DateTime(2026, 12, 1),
            Quantidade = 25m,
            PrecoUnitario = 62m
        };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => sut.CadastrarTransacaoAsync(1, request));
        _repoMock.Verify(r => r.CriarTransacaoAsync(It.IsAny<TransacaoRendaVariavel>()), Times.Never);
    }

    [Fact]
    public async Task AtualizarTransacaoAsync_DeveLancarKeyNotFoundException_QuandoTransacaoPertencerAOutroUsuario()
    {
        // Arrange (CA-02 anti-IDOR)
        _repoMock.Setup(r => r.ObterTransacaoPorIdAsync(99, 1)).ReturnsAsync((TransacaoRendaVariavel?)null);
        var sut = CriarSut();

        var request = new TransacaoRendaVariavelRequest
        {
            Ticker = "PETR4",
            Categoria = "Acao",
            TipoOperacao = "Compra",
            DataOperacao = new DateTime(2026, 12, 1),
            Quantidade = 10m,
            PrecoUnitario = 35m
        };

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.AtualizarTransacaoAsync(1, 99, request));
        _repoMock.Verify(r => r.AtualizarTransacaoAsync(It.IsAny<TransacaoRendaVariavel>()), Times.Never);
    }

    [Fact]
    public async Task ExcluirTransacaoAsync_DeveBloquearExclusaoDeCompraAntiga_QuandoDeixarVendaPosteriorComSaldoNegativo()
    {
        // Arrange (CA-07): compra de 100 em 01/11 (Id 10) seguida de venda de 60 em 10/11 (Id 11)
        var compra = CriarTransacaoComId(10, 1, "PETR4", TipoOperacao.Compra, new DateTime(2026, 11, 1), 100m, 35m);
        var venda = CriarTransacaoComId(11, 1, "PETR4", TipoOperacao.Venda, new DateTime(2026, 11, 10), 60m, 38m);

        _repoMock.Setup(r => r.ObterTransacaoPorIdAsync(10, 1)).ReturnsAsync(compra);
        _repoMock.Setup(r => r.ListarTransacoesPorTickerAsync(1, "PETR4")).ReturnsAsync(new List<TransacaoRendaVariavel> { compra, venda });

        var sut = CriarSut();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => sut.ExcluirTransacaoAsync(1, 10));
        _repoMock.Verify(r => r.ExcluirTransacaoAsync(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task ExcluirTransacaoAsync_DeveExcluirComSucesso_QuandoHistoricoPermanecerConsistente()
    {
        // Arrange (CA-07)
        var compra = CriarTransacaoComId(10, 1, "PETR4", TipoOperacao.Compra, new DateTime(2026, 11, 1), 100m, 35m);

        _repoMock.Setup(r => r.ObterTransacaoPorIdAsync(10, 1)).ReturnsAsync(compra);
        _repoMock.Setup(r => r.ListarTransacoesPorTickerAsync(1, "PETR4")).ReturnsAsync(new List<TransacaoRendaVariavel> { compra });
        _repoMock.Setup(r => r.ExcluirTransacaoAsync(10, 1)).ReturnsAsync(true);

        var sut = CriarSut();

        // Act
        await sut.ExcluirTransacaoAsync(1, 10);

        // Assert
        _repoMock.Verify(r => r.ExcluirTransacaoAsync(10, 1), Times.Once);
    }

    [Fact]
    public async Task ListarTransacoesAsync_DeveFiltrarPorIntervaloDeDatasERejeitarIntervaloInvalido()
    {
        // Arrange (CA-08)
        var t1 = CriarTransacaoComId(1, 1, "PETR4", TipoOperacao.Compra, new DateTime(2026, 10, 1), 10m, 35m);
        var t2 = CriarTransacaoComId(2, 1, "VALE3", TipoOperacao.Compra, new DateTime(2026, 11, 15), 20m, 60m);

        _repoMock.Setup(r => r.ListarTransacoesPorUsuarioAsync(1)).ReturnsAsync(new List<TransacaoRendaVariavel> { t1, t2 });
        var sut = CriarSut();

        // Act
        var filtradas = await sut.ListarTransacoesAsync(1, null, new DateTime(2026, 11, 1), new DateTime(2026, 11, 30));

        // Assert
        Assert.Single(filtradas);
        Assert.Equal("VALE3", filtradas[0].Ticker);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            sut.ListarTransacoesAsync(1, null, new DateTime(2026, 12, 10), new DateTime(2026, 12, 1)));
    }

    [Fact]
    public async Task CadastrarAplicacaoRendaFixaAsync_DevePersistirTituloValidoERetornarDto()
    {
        // Arrange (CA-09)
        _repoMock.Setup(r => r.CriarAplicacaoRendaFixaAsync(It.IsAny<AplicacaoRendaFixa>())).ReturnsAsync(7);
        var sut = CriarSut();

        var request = new AplicacaoRendaFixaRequest
        {
            NomeTitulo = "CDB Banco Exemplo 110% CDI",
            TipoAplicacao = "Cdb",
            TipoIndexador = "PercentualCdi",
            TaxaContratada = 110m,
            ValorAplicado = 5000m,
            DataAplicacao = new DateTime(2026, 6, 1),
            DataVencimento = new DateTime(2028, 6, 1)
        };

        // Act
        var resposta = await sut.CadastrarAplicacaoRendaFixaAsync(1, request);

        // Assert
        Assert.Equal(7, resposta.Id);
        Assert.Equal("CDB Banco Exemplo 110% CDI", resposta.NomeTitulo);
        Assert.Equal("PercentualCdi", resposta.TipoIndexador);
        Assert.True(resposta.Ativa);
        _repoMock.Verify(r => r.CriarAplicacaoRendaFixaAsync(It.IsAny<AplicacaoRendaFixa>()), Times.Once);
    }

    [Fact]
    public async Task CadastrarAplicacaoRendaFixaAsync_DevePermitirDataVencimentoOpcional()
    {
        // Arrange: CDB pós-fixado sem data de vencimento
        _repoMock.Setup(r => r.CriarAplicacaoRendaFixaAsync(It.IsAny<AplicacaoRendaFixa>())).ReturnsAsync(12);
        var sut = CriarSut();

        var request = new AplicacaoRendaFixaRequest
        {
            NomeTitulo = "CDB Liquidez Diária 100% CDI",
            TipoAplicacao = "Cdb",
            TipoIndexador = "PercentualCdi",
            TaxaContratada = 100m,
            ValorAplicado = 2500m,
            DataAplicacao = new DateTime(2026, 10, 1),
            DataVencimento = null
        };

        // Act
        var resposta = await sut.CadastrarAplicacaoRendaFixaAsync(1, request);

        // Assert
        Assert.Equal(12, resposta.Id);
        Assert.Null(resposta.DataVencimento);
        Assert.True(resposta.Ativa);
    }

    [Fact]
    public async Task CadastrarAplicacaoRendaFixaAsync_DeveRejeitarDadosInvalidosComArgumentException()
    {
        // Arrange (CA-11)
        var sut = CriarSut();
        var requestInvalido = new AplicacaoRendaFixaRequest
        {
            NomeTitulo = "CDB Inválido",
            TipoAplicacao = "Cdb",
            TipoIndexador = "IndexadorInexistente",
            TaxaContratada = 100m,
            ValorAplicado = 1000m,
            DataAplicacao = new DateTime(2026, 12, 1),
            DataVencimento = new DateTime(2027, 12, 1)
        };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => sut.CadastrarAplicacaoRendaFixaAsync(1, requestInvalido));
    }

    [Fact]
    public async Task ExcluirAplicacaoRendaFixaAsync_DeveLancarKeyNotFoundException_QuandoNaoPertencerAoUsuario()
    {
        // Arrange (CA-02, CA-10)
        _repoMock.Setup(r => r.ExcluirAplicacaoRendaFixaAsync(55, 1)).ReturnsAsync(false);
        var sut = CriarSut();

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(() => sut.ExcluirAplicacaoRendaFixaAsync(1, 55));
    }

    [Fact]
    public async Task CadastrarTransacaoAsync_DeveRejeitarQuantidadeInvalidaAntesDeChamarBrapi_MesmoComBrapiIndisponivel()
    {
        // Arrange (Achado 2 do Debugger): Brapi fora do ar não deve mascarar erro 400 de payload inválido
        _brapiMock.Setup(b => b.ObterCotacaoAsync(It.IsAny<string>())).ThrowsAsync(new HttpRequestException("Brapi offline"));
        var sut = CriarSut();

        var requestInvalido = new TransacaoRendaVariavelRequest
        {
            Ticker = "PETR4",
            Categoria = "Acao",
            TipoOperacao = "Compra",
            DataOperacao = new DateTime(2026, 12, 10),
            Quantidade = 0m,
            PrecoUnitario = 35m
        };

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => sut.CadastrarTransacaoAsync(1, requestInvalido));
        _brapiMock.Verify(b => b.ObterCotacaoAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CadastrarTransacaoAsync_DeveTruncarNomeAtivoEm120Caracteres_QuandoBrapiRetornarNomeMuitoLongo()
    {
        // Arrange (Achado 3 do Debugger): nome vindo da Brapi acima de 120 chars não deve quebrar cadastro válido
        var nomeGigante = new string('A', 150);
        _brapiMock.Setup(b => b.ObterCotacaoAsync("BOVA11")).ReturnsAsync(new BrapiQuoteItemResponse
        {
            Symbol = "BOVA11",
            ShortName = "",
            LongName = nomeGigante,
            RegularMarketPrice = 125m
        });
        _repoMock.Setup(r => r.ListarTransacoesPorTickerAsync(1, "BOVA11")).ReturnsAsync(new List<TransacaoRendaVariavel>());
        _repoMock.Setup(r => r.CriarTransacaoAsync(It.IsAny<TransacaoRendaVariavel>())).ReturnsAsync(88);

        var sut = CriarSut();
        var request = new TransacaoRendaVariavelRequest
        {
            Ticker = "BOVA11",
            Categoria = "Etf",
            TipoOperacao = "Compra",
            DataOperacao = new DateTime(2026, 12, 10),
            Quantidade = 5m,
            PrecoUnitario = 120m
        };

        // Act
        var resposta = await sut.CadastrarTransacaoAsync(1, request);

        // Assert
        Assert.Equal(88, resposta.Id);
        Assert.Equal(120, resposta.NomeAtivo.Length);
    }

    private static TransacaoRendaVariavel CriarTransacaoComId(
        int id,
        int usuarioId,
        string ticker,
        TipoOperacao tipo,
        DateTime data,
        decimal qtd,
        decimal preco)
    {
        var entidade = new TransacaoRendaVariavel(
            usuarioId, ticker, $"{ticker} Nome", CategoriaAtivo.Acao, tipo, data, qtd, preco, HojeBrasilia);

        // Define Id via reflexão somente no helper de teste para simular registro carregado do banco
        typeof(TransacaoRendaVariavel).GetProperty("Id")!.SetValue(entidade, id);
        return entidade;
    }
}
