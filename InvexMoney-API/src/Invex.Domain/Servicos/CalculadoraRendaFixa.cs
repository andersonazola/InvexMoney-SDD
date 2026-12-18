using Invex.Domain.Entidades;
using Invex.Domain.Enums;

namespace Invex.Domain.Servicos;

public class RegistroTaxaDiaria
{
    public DateTime Data { get; set; }
    public decimal TaxaPercentual { get; set; }
}

public class RegistroTaxaMensal
{
    public int Ano { get; set; }
    public int Mes { get; set; }
    public decimal TaxaPercentual { get; set; }
}

public static class CalculadoraRendaFixa
{
    private const double DiasUteisNoAno = 252.0;

    public static decimal CalcularSaldoNaData(
        AplicacaoRendaFixa aplicacao,
        DateTime dataReferencia,
        List<RegistroTaxaDiaria> taxasDiarias,
        List<RegistroTaxaMensal> taxasMensais)
    {
        if (aplicacao == null)
            throw new ArgumentNullException(nameof(aplicacao));

        var dataAplicacao = aplicacao.DataAplicacao.Date;
        var dataLimite = ObterDataLimiteCalculo(aplicacao, dataReferencia.Date);

        if (dataLimite <= dataAplicacao)
            return aplicacao.ValorAplicado;

        decimal saldo;

        switch (aplicacao.TipoIndexador)
        {
            case TipoIndexadorRendaFixa.Prefixado:
                var diasUteisPrefixado = ContarDiasUteis(dataAplicacao, dataLimite);
                saldo = CalcularPrefixado(aplicacao.ValorAplicado, aplicacao.TaxaContratada, diasUteisPrefixado);
                break;

            case TipoIndexadorRendaFixa.PercentualCdi:
            case TipoIndexadorRendaFixa.PercentualSelic:
                saldo = CalcularPercentualTaxaDiaria(
                    aplicacao.ValorAplicado,
                    aplicacao.TaxaContratada,
                    dataAplicacao,
                    dataLimite,
                    taxasDiarias);
                break;

            case TipoIndexadorRendaFixa.IpcaMaisTaxa:
                var diasUteisIpca = ContarDiasUteis(dataAplicacao, dataLimite);
                saldo = CalcularIpcaMaisTaxa(
                    aplicacao.ValorAplicado,
                    aplicacao.TaxaContratada,
                    dataAplicacao,
                    dataLimite,
                    diasUteisIpca,
                    taxasMensais);
                break;

            default:
                saldo = aplicacao.ValorAplicado;
                break;
        }

        return decimal.Round(saldo, 2);
    }

    public static int ContarDiasUteis(DateTime dataInicioExclusiva, DateTime dataFimInclusiva)
    {
        var inicio = dataInicioExclusiva.Date;
        var fim = dataFimInclusiva.Date;

        if (fim <= inicio)
            return 0;

        int diasUteis = 0;
        var dataAtual = inicio.AddDays(1);

        while (dataAtual <= fim)
        {
            if (dataAtual.DayOfWeek != DayOfWeek.Saturday && dataAtual.DayOfWeek != DayOfWeek.Sunday)
                diasUteis++;

            dataAtual = dataAtual.AddDays(1);
        }

        return diasUteis;
    }

    private static DateTime ObterDataLimiteCalculo(AplicacaoRendaFixa aplicacao, DateTime dataReferencia)
    {
        // O rendimento nunca ultrapassa o vencimento nem a data de resgate.
        var limite = dataReferencia;

        if (aplicacao.DataVencimento.HasValue && aplicacao.DataVencimento.Value.Date < limite)
            limite = aplicacao.DataVencimento.Value.Date;

        if (aplicacao.DataResgate.HasValue && aplicacao.DataResgate.Value.Date < limite)
            limite = aplicacao.DataResgate.Value.Date;

        return limite;
    }

    private static decimal CalcularPrefixado(decimal valorAplicado, decimal taxaAnualPercentual, int diasUteis)
    {
        if (diasUteis <= 0)
            return valorAplicado;

        var taxaDecimal = (double)(taxaAnualPercentual / 100m);
        var expoente = diasUteis / DiasUteisNoAno;
        var fator = Math.Pow(1.0 + taxaDecimal, expoente);

        if (double.IsNaN(fator) || double.IsInfinity(fator))
            return valorAplicado;

        return valorAplicado * (decimal)fator;
    }

    private static decimal CalcularPercentualTaxaDiaria(
        decimal valorAplicado,
        decimal percentualIndice,
        DateTime dataInicioExclusiva,
        DateTime dataFimInclusiva,
        List<RegistroTaxaDiaria> taxasDiarias)
    {
        if (taxasDiarias == null || taxasDiarias.Count == 0)
            return valorAplicado;

        decimal fatorAcumulado = 1m;
        var multiplicador = percentualIndice / 100m;

        foreach (var registro in taxasDiarias)
        {
            var dataTaxa = registro.Data.Date;
            if (dataTaxa <= dataInicioExclusiva || dataTaxa > dataFimInclusiva)
                continue;

            var taxaDia = (registro.TaxaPercentual / 100m) * multiplicador;
            fatorAcumulado *= 1m + taxaDia;
        }

        return valorAplicado * fatorAcumulado;
    }

    private static decimal CalcularIpcaMaisTaxa(
        decimal valorAplicado,
        decimal taxaFixaAnualPercentual,
        DateTime dataInicio,
        DateTime dataFim,
        int diasUteis,
        List<RegistroTaxaMensal> taxasMensais)
    {
        decimal fatorIpca = 1m;

        if (taxasMensais != null && taxasMensais.Count > 0)
        {
            var mesInicial = new DateTime(dataInicio.Year, dataInicio.Month, 1);
            var mesFinal = new DateTime(dataFim.Year, dataFim.Month, 1);

            foreach (var registro in taxasMensais)
            {
                if (registro.Mes < 1 || registro.Mes > 12)
                    continue;

                var competencia = new DateTime(registro.Ano, registro.Mes, 1);
                if (competencia < mesInicial || competencia > mesFinal)
                    continue;

                fatorIpca *= 1m + (registro.TaxaPercentual / 100m);
            }
        }

        var valorCorrigidoPeloIpca = valorAplicado * fatorIpca;
        return CalcularPrefixado(valorCorrigidoPeloIpca, taxaFixaAnualPercentual, diasUteis);
    }
}
