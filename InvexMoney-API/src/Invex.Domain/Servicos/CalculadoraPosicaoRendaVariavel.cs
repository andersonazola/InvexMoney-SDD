using Invex.Domain.Entidades;
using Invex.Domain.Enums;

namespace Invex.Domain.Servicos;

public static class CalculadoraPosicaoRendaVariavel
{
    private const decimal ToleranciaZero = 0.000001m;

    // Percorre o histórico cronológico de um único ticker, validando que o saldo
    // nunca fica negativo e retornando a posição aberta (ou null se zerada).
    public static Posicao ValidarECalcularPosicaoDoTicker(List<TransacaoRendaVariavel> transacoesDoTicker)
    {
        if (transacoesDoTicker == null || transacoesDoTicker.Count == 0)
            return null;

        var ordenadas = OrdenarCronologicamente(transacoesDoTicker);

        decimal quantidadeAtual = 0m;
        decimal precoMedioAtual = 0m;
        TransacaoRendaVariavel ultimaTransacao = null;

        foreach (var transacao in ordenadas)
        {
            ultimaTransacao = transacao;

            if (transacao.TipoOperacao == TipoOperacao.Compra)
            {
                var custoAnterior = quantidadeAtual * precoMedioAtual;
                var custoCompra = transacao.Quantidade * transacao.PrecoUnitario;
                var novaQuantidade = quantidadeAtual + transacao.Quantidade;

                precoMedioAtual = (custoAnterior + custoCompra) / novaQuantidade;
                quantidadeAtual = novaQuantidade;
            }
            else
            {
                if (transacao.Quantidade > quantidadeAtual + ToleranciaZero)
                {
                    throw new ArgumentException(
                        $"Saldo insuficiente para venda de {transacao.Ticker} em {transacao.DataOperacao:dd/MM/yyyy}. " +
                        $"Disponível: {decimal.Round(quantidadeAtual, 6)}, informado na venda: {transacao.Quantidade}.");
                }

                quantidadeAtual -= transacao.Quantidade;

                // Se zerou a posição, o preço médio reinicia na próxima compra (RN-05).
                if (quantidadeAtual <= ToleranciaZero)
                {
                    quantidadeAtual = 0m;
                    precoMedioAtual = 0m;
                }
            }
        }

        if (quantidadeAtual <= ToleranciaZero || ultimaTransacao == null)
            return null;

        return new Posicao(
            ultimaTransacao.Ticker,
            ultimaTransacao.NomeAtivo,
            ultimaTransacao.Categoria,
            quantidadeAtual,
            precoMedioAtual);
    }

    public static List<Posicao> CalcularPosicoesAbertas(List<TransacaoRendaVariavel> todasTransacoes)
    {
        var resultado = new List<Posicao>();
        if (todasTransacoes == null || todasTransacoes.Count == 0)
            return resultado;

        var porTicker = new Dictionary<string, List<TransacaoRendaVariavel>>(StringComparer.OrdinalIgnoreCase);

        foreach (var transacao in todasTransacoes)
        {
            if (!porTicker.ContainsKey(transacao.Ticker))
                porTicker[transacao.Ticker] = new List<TransacaoRendaVariavel>();

            porTicker[transacao.Ticker].Add(transacao);
        }

        foreach (var grupo in porTicker.Values)
        {
            var posicao = ValidarECalcularPosicaoDoTicker(grupo);
            if (posicao != null)
                resultado.Add(posicao);
        }

        return resultado;
    }

    public static decimal CalcularQuantidadeNaData(List<TransacaoRendaVariavel> transacoesDoTicker, DateTime dataLimite)
    {
        if (transacoesDoTicker == null || transacoesDoTicker.Count == 0)
            return 0m;

        var limite = dataLimite.Date;
        decimal quantidade = 0m;

        foreach (var transacao in transacoesDoTicker)
        {
            if (transacao.DataOperacao.Date > limite)
                continue;

            if (transacao.TipoOperacao == TipoOperacao.Compra)
                quantidade += transacao.Quantidade;
            else
                quantidade -= transacao.Quantidade;
        }

        if (quantidade <= ToleranciaZero)
            return 0m;

        return decimal.Round(quantidade, 6);
    }

    private static List<TransacaoRendaVariavel> OrdenarCronologicamente(List<TransacaoRendaVariavel> transacoes)
    {
        var copia = new List<TransacaoRendaVariavel>(transacoes);

        // No mesmo pregão (mesma data), compras vêm antes de vendas para permitir
        // compra e venda no mesmo dia sem erro falso de saldo insuficiente.
        copia.Sort((a, b) =>
        {
            var comparacaoData = a.DataOperacao.Date.CompareTo(b.DataOperacao.Date);
            if (comparacaoData != 0)
                return comparacaoData;

            var comparacaoTipo = ((int)a.TipoOperacao).CompareTo((int)b.TipoOperacao);
            if (comparacaoTipo != 0)
                return comparacaoTipo;

            var idA = a.Id == 0 ? int.MaxValue : a.Id;
            var idB = b.Id == 0 ? int.MaxValue : b.Id;
            return idA.CompareTo(idB);
        });

        return copia;
    }
}
