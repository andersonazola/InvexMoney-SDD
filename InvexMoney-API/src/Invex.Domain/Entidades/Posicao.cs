using Invex.Domain.Enums;

namespace Invex.Domain.Entidades;

// Representa a posição consolidada (em memória) de um ativo de Renda Variável
// calculada a partir do histórico de transações do investidor.
public class Posicao
{
    public string Ticker { get; private set; }
    public string NomeAtivo { get; private set; }
    public CategoriaAtivo Categoria { get; private set; }
    public decimal Quantidade { get; private set; }
    public decimal PrecoMedio { get; private set; }
    public decimal ValorInvestido => decimal.Round(Quantidade * PrecoMedio, 2);

    public Posicao(
        string ticker,
        string nomeAtivo,
        CategoriaAtivo categoria,
        decimal quantidade,
        decimal precoMedio)
    {
        if (string.IsNullOrWhiteSpace(ticker))
            throw new ArgumentException("Ticker é obrigatório.");

        if (quantidade <= 0m)
            throw new ArgumentException("Quantidade da posição deve ser maior que zero.");

        if (precoMedio <= 0m)
            throw new ArgumentException("Preço médio da posição deve ser maior que zero.");

        Ticker = ticker.Trim().ToUpperInvariant();
        NomeAtivo = string.IsNullOrWhiteSpace(nomeAtivo) ? Ticker : nomeAtivo.Trim();
        Categoria = categoria;
        Quantidade = decimal.Round(quantidade, 6);
        PrecoMedio = decimal.Round(precoMedio, 4);
    }
}
