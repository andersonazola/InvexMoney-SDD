namespace Invex.Domain.Servicos;

public class PontoValorDiario
{
    public DateTime Data { get; set; }
    public decimal ValorCarteira { get; set; }
    public decimal FluxoLiquido { get; set; }
}

public class PontoSerieDesempenho
{
    public DateTime Data { get; set; }
    public decimal ValorCarteira { get; set; }
    public decimal RetornoAcumuladoPercentual { get; set; }
}

public class ResultadoDesempenhoCarteira
{
    public decimal MaiorAltaPercentual { get; set; }
    public decimal MaiorQuedaPercentual { get; set; }
    public decimal VolatilidadePercentual { get; set; }
    public List<PontoSerieDesempenho> Serie { get; set; } = new();
}

public static class CalculadoraDesempenhoCarteira
{
    private const double DiasUteisNoAno = 252.0;

    public static ResultadoDesempenhoCarteira Calcular(List<PontoValorDiario> pontos)
    {
        var resultado = new ResultadoDesempenhoCarteira();
        if (pontos == null || pontos.Count == 0)
            return resultado;

        var ordenados = new List<PontoValorDiario>(pontos);
        ordenados.Sort((a, b) => a.Data.Date.CompareTo(b.Data.Date));

        var primeiro = ordenados[0];
        resultado.Serie.Add(new PontoSerieDesempenho
        {
            Data = primeiro.Data.Date,
            ValorCarteira = decimal.Round(primeiro.ValorCarteira, 2),
            RetornoAcumuladoPercentual = 0m
        });

        if (ordenados.Count == 1)
            return resultado;

        var retornosDiarios = new List<decimal>();
        decimal indiceAtual = 1m;
        decimal picoIndice = 1m;
        decimal maiorAlta = 0m;
        decimal maiorQueda = 0m;

        for (int i = 1; i < ordenados.Count; i++)
        {
            var anterior = ordenados[i - 1];
            var atual = ordenados[i];

            decimal retornoDiario = 0m;
            if (anterior.ValorCarteira > 0m)
            {
                // Subtrai aportes/resgates do dia para que novos depósitos não apareçam como lucro.
                retornoDiario = (atual.ValorCarteira - anterior.ValorCarteira - atual.FluxoLiquido) / anterior.ValorCarteira;
            }

            retornosDiarios.Add(retornoDiario);

            var novoIndice = indiceAtual * (1m + retornoDiario);
            indiceAtual = novoIndice > 0.000001m ? novoIndice : 0.000001m;

            var retornoAcumulado = (indiceAtual - 1m) * 100m;
            if (retornoAcumulado > maiorAlta)
                maiorAlta = retornoAcumulado;

            if (indiceAtual > picoIndice)
                picoIndice = indiceAtual;

            var drawdown = picoIndice > 0m ? ((indiceAtual - picoIndice) / picoIndice) * 100m : 0m;
            if (drawdown < maiorQueda)
                maiorQueda = drawdown;

            resultado.Serie.Add(new PontoSerieDesempenho
            {
                Data = atual.Data.Date,
                ValorCarteira = decimal.Round(atual.ValorCarteira, 2),
                RetornoAcumuladoPercentual = decimal.Round(retornoAcumulado, 2)
            });
        }

        resultado.MaiorAltaPercentual = decimal.Round(maiorAlta, 2);
        resultado.MaiorQuedaPercentual = decimal.Round(maiorQueda, 2);
        resultado.VolatilidadePercentual = CalcularVolatilidadeAnualizada(retornosDiarios);

        return resultado;
    }

    private static decimal CalcularVolatilidadeAnualizada(List<decimal> retornosDiarios)
    {
        // Precisa de pelo menos 2 retornos para calcular desvio padrão amostral sem divisão por zero.
        if (retornosDiarios == null || retornosDiarios.Count < 2)
            return 0m;

        double soma = 0.0;
        foreach (var retorno in retornosDiarios)
        {
            soma += (double)retorno;
        }

        var media = soma / retornosDiarios.Count;

        double somaQuadrados = 0.0;
        foreach (var retorno in retornosDiarios)
        {
            var diferenca = (double)retorno - media;
            somaQuadrados += diferenca * diferenca;
        }

        var varianciaAmostral = somaQuadrados / (retornosDiarios.Count - 1);
        if (varianciaAmostral <= 0.0 || double.IsNaN(varianciaAmostral) || double.IsInfinity(varianciaAmostral))
            return 0m;

        var desvioDiario = Math.Sqrt(varianciaAmostral);
        var volatilidadeAnualizadaPercentual = desvioDiario * Math.Sqrt(DiasUteisNoAno) * 100.0;

        if (double.IsNaN(volatilidadeAnualizadaPercentual) || double.IsInfinity(volatilidadeAnualizadaPercentual))
            return 0m;

        return decimal.Round((decimal)volatilidadeAnualizadaPercentual, 2);
    }
}
