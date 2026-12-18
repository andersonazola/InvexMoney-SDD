using Invex.Domain.Entidades;
using Invex.Domain.Enums;
using Invex.Domain.Servicos;
using Xunit;

namespace Invex.Application.Tests;

public class PortifolioCalculosTests
{
    private static readonly DateTime Hoje = new(2026, 12, 16);

    [Fact]
    public void ValidarECalcularPosicaoDoTicker_DeveCalcularPrecoMedioPonderadoComQuantidadeDecimal_QuandoHouverMultiplasCompras()
    {
        // Arrange (CA-03, CA-04)
        var transacoes = new List<TransacaoRendaVariavel>
        {
            new(1, "PETR4", "Petrobras PN", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 10, 1), 10.5m, 30.00m, Hoje),
            new(1, "PETR4", "Petrobras PN", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 10, 10), 4.5m, 40.00m, Hoje)
        };

        // Act
        var posicao = CalculadoraPosicaoRendaVariavel.ValidarECalcularPosicaoDoTicker(transacoes);

        // Assert: (10.5 * 30 + 4.5 * 40) / 15 = (315 + 180) / 15 = 33.00
        Assert.NotNull(posicao);
        Assert.Equal("PETR4", posicao.Ticker);
        Assert.Equal(15.0m, posicao.Quantidade);
        Assert.Equal(33.00m, posicao.PrecoMedio);
        Assert.Equal(495.00m, posicao.ValorInvestido);
    }

    [Fact]
    public void ValidarECalcularPosicaoDoTicker_DeveManterPrecoMedio_QuandoHouverVendaParcial()
    {
        // Arrange (CA-05)
        var transacoes = new List<TransacaoRendaVariavel>
        {
            new(1, "VALE3", "Vale ON", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 10, 1), 100m, 60.00m, Hoje),
            new(1, "VALE3", "Vale ON", CategoriaAtivo.Acao, TipoOperacao.Venda, new DateTime(2026, 10, 15), 40m, 70.00m, Hoje)
        };

        // Act
        var posicao = CalculadoraPosicaoRendaVariavel.ValidarECalcularPosicaoDoTicker(transacoes);

        // Assert: venda reduz quantidade mantendo o preço médio de 60,00
        Assert.NotNull(posicao);
        Assert.Equal(60m, posicao.Quantidade);
        Assert.Equal(60.00m, posicao.PrecoMedio);
    }

    [Fact]
    public void ValidarECalcularPosicaoDoTicker_DeveRetornarNull_QuandoVendaTotalZerarPosicao()
    {
        // Arrange (CA-05)
        var transacoes = new List<TransacaoRendaVariavel>
        {
            new(1, "ITUB4", "Itau PN", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 10, 1), 50m, 30.00m, Hoje),
            new(1, "ITUB4", "Itau PN", CategoriaAtivo.Acao, TipoOperacao.Venda, new DateTime(2026, 10, 20), 50m, 35.00m, Hoje)
        };

        // Act
        var posicao = CalculadoraPosicaoRendaVariavel.ValidarECalcularPosicaoDoTicker(transacoes);

        // Assert
        Assert.Null(posicao);
    }

    [Fact]
    public void ValidarECalcularPosicaoDoTicker_DeveReiniciarPrecoMedio_QuandoRecomprarAposZerarPosicao()
    {
        // Arrange (borda RN-05)
        var transacoes = new List<TransacaoRendaVariavel>
        {
            new(1, "WEGE3", "WEG ON", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 9, 1), 100m, 40.00m, Hoje),
            new(1, "WEGE3", "WEG ON", CategoriaAtivo.Acao, TipoOperacao.Venda, new DateTime(2026, 9, 15), 100m, 50.00m, Hoje),
            new(1, "WEGE3", "WEG ON", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 10, 1), 20m, 55.00m, Hoje)
        };

        // Act
        var posicao = CalculadoraPosicaoRendaVariavel.ValidarECalcularPosicaoDoTicker(transacoes);

        // Assert: não mistura o preço antigo de 40,00 após zerar
        Assert.NotNull(posicao);
        Assert.Equal(20m, posicao.Quantidade);
        Assert.Equal(55.00m, posicao.PrecoMedio);
    }

    [Fact]
    public void ValidarECalcularPosicaoDoTicker_DeveLancarArgumentException_QuandoVendaExcederSaldoDisponivel()
    {
        // Arrange (CA-06)
        var transacoes = new List<TransacaoRendaVariavel>
        {
            new(1, "BBAS3", "Banco do Brasil ON", CategoriaAtivo.Acao, TipoOperacao.Compra, new DateTime(2026, 10, 1), 10m, 25.00m, Hoje),
            new(1, "BBAS3", "Banco do Brasil ON", CategoriaAtivo.Acao, TipoOperacao.Venda, new DateTime(2026, 10, 5), 15m, 28.00m, Hoje)
        };

        // Act & Assert
        Assert.Throws<ArgumentException>(() => CalculadoraPosicaoRendaVariavel.ValidarECalcularPosicaoDoTicker(transacoes));
    }

    [Fact]
    public void ValidarECalcularPosicaoDoTicker_DevePermitirCompraEVendaNoMesmoDia()
    {
        // Arrange: mesma data com compra e venda no mesmo pregão
        var dataPregao = new DateTime(2026, 11, 10);
        var transacoes = new List<TransacaoRendaVariavel>
        {
            new(1, "PETR4", "Petrobras PN", CategoriaAtivo.Acao, TipoOperacao.Venda, dataPregao, 30m, 39.00m, Hoje),
            new(1, "PETR4", "Petrobras PN", CategoriaAtivo.Acao, TipoOperacao.Compra, dataPregao, 100m, 38.00m, Hoje)
        };

        // Act
        var posicao = CalculadoraPosicaoRendaVariavel.ValidarECalcularPosicaoDoTicker(transacoes);

        // Assert
        Assert.NotNull(posicao);
        Assert.Equal(70m, posicao.Quantidade);
        Assert.Equal(38.00m, posicao.PrecoMedio);
    }

    [Fact]
    public void CalcularSaldoNaData_DeveCalcularRendimentoPrefixadoEmDiasUteis()
    {
        // Arrange (CA-09): 252 dias úteis exatos a 10% a.a. sobre R$ 1.000,00 -> R$ 1.100,00
        var dataAplicacao = new DateTime(2025, 12, 16);
        var dataReferencia = dataAplicacao;
        int diasUteis = 0;
        while (diasUteis < 252)
        {
            dataReferencia = dataReferencia.AddDays(1);
            if (dataReferencia.DayOfWeek != DayOfWeek.Saturday && dataReferencia.DayOfWeek != DayOfWeek.Sunday)
                diasUteis++;
        }

        var aplicacao = new AplicacaoRendaFixa(
            1, "CDB Prefixado 10%", TipoAplicacaoRendaFixa.Cdb, TipoIndexadorRendaFixa.Prefixado,
            10.0m, 1000.00m, dataAplicacao, dataReferencia.AddYears(1), null, null, dataReferencia);

        // Act
        var saldo = CalculadoraRendaFixa.CalcularSaldoNaData(aplicacao, dataReferencia, new(), new());

        // Assert
        Assert.Equal(1100.00m, saldo);
    }

    [Fact]
    public void CalcularSaldoNaData_DeveCalcularRendimentoPercentualCdiComTaxasDiarias()
    {
        // Arrange (CA-09): 2 dias com CDI de 0,05% a.d. a 110% do CDI -> taxa dia = 0,055%
        var aplicacao = new AplicacaoRendaFixa(
            1, "CDB 110% CDI", TipoAplicacaoRendaFixa.Cdb, TipoIndexadorRendaFixa.PercentualCdi,
            110.0m, 10000.00m, new DateTime(2026, 12, 1), new DateTime(2027, 12, 1), null, null, Hoje);

        var taxas = new List<RegistroTaxaDiaria>
        {
            new() { Data = new DateTime(2026, 12, 1), TaxaPercentual = 0.05m }, // dia da aplicação (exclusivo)
            new() { Data = new DateTime(2026, 12, 2), TaxaPercentual = 0.05m },
            new() { Data = new DateTime(2026, 12, 3), TaxaPercentual = 0.05m }
        };

        // Act
        var saldo = CalculadoraRendaFixa.CalcularSaldoNaData(aplicacao, new DateTime(2026, 12, 3), taxas, new());

        // Assert: 10000 * 1.00055 * 1.00055 = 10011.003025 -> 10011.00
        Assert.Equal(10011.00m, saldo);
    }

    [Fact]
    public void CalcularSaldoNaData_DeveCalcularRendimentoCdiSemDataDeVencimento()
    {
        // Arrange: CDB liquidez diária sem data de vencimento informada (DataVencimento = null)
        var aplicacao = new AplicacaoRendaFixa(
            1, "CDB Liquidez Diária 110% CDI", TipoAplicacaoRendaFixa.Cdb, TipoIndexadorRendaFixa.PercentualCdi,
            110.0m, 10000.00m, new DateTime(2026, 12, 1), null, null, null, Hoje);

        var taxas = new List<RegistroTaxaDiaria>
        {
            new() { Data = new DateTime(2026, 12, 2), TaxaPercentual = 0.05m },
            new() { Data = new DateTime(2026, 12, 3), TaxaPercentual = 0.05m }
        };

        // Act
        var saldo = CalculadoraRendaFixa.CalcularSaldoNaData(aplicacao, new DateTime(2026, 12, 3), taxas, new());

        // Assert
        Assert.Null(aplicacao.DataVencimento);
        Assert.Equal(10011.00m, saldo);
    }

    [Fact]
    public void CalcularSaldoNaData_DeveCalcularRendimentoIpcaMaisTaxa()
    {
        // Arrange (CA-09): IPCA 1% no mês + taxa 0% sobre R$ 1.000,00 -> R$ 1.010,00
        var aplicacao = new AplicacaoRendaFixa(
            1, "Tesouro IPCA+", TipoAplicacaoRendaFixa.TesouroDireto, TipoIndexadorRendaFixa.IpcaMaisTaxa,
            0m, 1000.00m, new DateTime(2026, 11, 1), new DateTime(2030, 11, 1), null, null, Hoje);

        var taxasMensais = new List<RegistroTaxaMensal>
        {
            new() { Ano = 2026, Mes = 11, TaxaPercentual = 1.0m }
        };

        // Act
        var saldo = CalculadoraRendaFixa.CalcularSaldoNaData(aplicacao, new DateTime(2026, 11, 30), new(), taxasMensais);

        // Assert
        Assert.Equal(1010.00m, saldo);
    }

    [Fact]
    public void CalcularSaldoNaData_DeveTravarRendimentoNaDataDeVencimento_QuandoTituloEstiverVencido()
    {
        // Arrange (borda: título vencido não projeta rendimento após vencimento)
        var aplicacao = new AplicacaoRendaFixa(
            1, "CDB Vencido", TipoAplicacaoRendaFixa.Cdb, TipoIndexadorRendaFixa.PercentualSelic,
            100.0m, 1000.00m, new DateTime(2026, 11, 1), new DateTime(2026, 11, 3), null, null, Hoje);

        var taxas = new List<RegistroTaxaDiaria>
        {
            new() { Data = new DateTime(2026, 11, 2), TaxaPercentual = 1.0m },
            new() { Data = new DateTime(2026, 11, 3), TaxaPercentual = 1.0m },
            new() { Data = new DateTime(2026, 11, 4), TaxaPercentual = 10.0m } // após vencimento (deve ignorar)
        };

        // Act
        var saldo = CalculadoraRendaFixa.CalcularSaldoNaData(aplicacao, new DateTime(2026, 12, 16), taxas, new());

        // Assert: 1000 * 1.01 * 1.01 = 1020.10 (ignora taxa de 10% do dia 04/11)
        Assert.Equal(1020.10m, saldo);
    }

    [Fact]
    public void CalculadoraDesempenhoCarteira_DeveDescontarAportesECalcularAltaQuedaEVolatilidade()
    {
        // Arrange (CA-14): dia 1 = 1000; dia 2 = 1100 (+10%); dia 3 aporta 1000 e valor = 2100 (0% no dia); dia 4 cai para 1890 (-10%)
        var pontos = new List<PontoValorDiario>
        {
            new() { Data = new DateTime(2026, 12, 1), ValorCarteira = 1000m, FluxoLiquido = 0m },
            new() { Data = new DateTime(2026, 12, 2), ValorCarteira = 1100m, FluxoLiquido = 0m },
            new() { Data = new DateTime(2026, 12, 3), ValorCarteira = 2100m, FluxoLiquido = 1000m },
            new() { Data = new DateTime(2026, 12, 4), ValorCarteira = 1890m, FluxoLiquido = 0m }
        };

        // Act
        var resultado = CalculadoraDesempenhoCarteira.Calcular(pontos);

        // Assert: aporte de 1000 não virou lucro; maior alta foi +10%, maior queda (drawdown) foi -10%
        Assert.Equal(4, resultado.Serie.Count);
        Assert.Equal(10.00m, resultado.MaiorAltaPercentual);
        Assert.Equal(-10.00m, resultado.MaiorQuedaPercentual);
        Assert.True(resultado.VolatilidadePercentual > 0m);
    }

    [Fact]
    public void CalculadoraDesempenhoCarteira_DeveRetornarZerosSemNaN_QuandoHouverApenasUmDia()
    {
        // Arrange (borda: carteira com apenas 1 dia)
        var pontos = new List<PontoValorDiario>
        {
            new() { Data = new DateTime(2026, 12, 16), ValorCarteira = 5000m, FluxoLiquido = 0m }
        };

        // Act
        var resultado = CalculadoraDesempenhoCarteira.Calcular(pontos);

        // Assert
        Assert.Single(resultado.Serie);
        Assert.Equal(0m, resultado.MaiorAltaPercentual);
        Assert.Equal(0m, resultado.MaiorQuedaPercentual);
        Assert.Equal(0m, resultado.VolatilidadePercentual);
    }

    [Fact]
    public void Entidades_DeveRejeitarEntradasInvalidas_QuandoQuantidadePrecoOuDatasForemInvalidas()
    {
        // Assert Renda Variável (CA-06)
        Assert.Throws<ArgumentException>(() =>
            new TransacaoRendaVariavel(1, "PETR4", "Petrobras", CategoriaAtivo.Acao, TipoOperacao.Compra, Hoje, 0m, 35m, Hoje));
        Assert.Throws<ArgumentException>(() =>
            new TransacaoRendaVariavel(1, "PETR4", "Petrobras", CategoriaAtivo.Acao, TipoOperacao.Compra, Hoje, 10m, -1m, Hoje));
        Assert.Throws<ArgumentException>(() =>
            new TransacaoRendaVariavel(1, "PETR4", "Petrobras", CategoriaAtivo.Acao, TipoOperacao.Compra, Hoje.AddDays(1), 10m, 35m, Hoje));

        // Assert Renda Fixa (CA-11)
        Assert.Throws<ArgumentException>(() =>
            new AplicacaoRendaFixa(1, "CDB", TipoAplicacaoRendaFixa.Cdb, TipoIndexadorRendaFixa.Prefixado, 12m, 0m, Hoje, Hoje.AddYears(1), null, null, Hoje));
        Assert.Throws<ArgumentException>(() =>
            new AplicacaoRendaFixa(1, "CDB", TipoAplicacaoRendaFixa.Cdb, TipoIndexadorRendaFixa.Prefixado, 12m, 1000m, Hoje.AddDays(1), Hoje.AddYears(1), null, null, Hoje));
        Assert.Throws<ArgumentException>(() =>
            new AplicacaoRendaFixa(1, "CDB", TipoAplicacaoRendaFixa.Cdb, TipoIndexadorRendaFixa.Prefixado, 12m, 1000m, Hoje, Hoje.AddDays(-1), null, null, Hoje));
    }
}
