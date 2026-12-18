using Invex.Domain.Enums;

namespace Invex.Domain.Entidades;

public class TransacaoRendaVariavel
{
    public int Id { get; private set; }
    public int UsuarioId { get; private set; }
    public string Ticker { get; private set; }
    public string NomeAtivo { get; private set; }
    public CategoriaAtivo Categoria { get; private set; }
    public TipoOperacao TipoOperacao { get; private set; }
    public DateTime DataOperacao { get; private set; }
    public decimal Quantidade { get; private set; }
    public decimal PrecoUnitario { get; private set; }
    public DateTime DataCriacao { get; private set; }

    public TransacaoRendaVariavel() { }

    public TransacaoRendaVariavel(
        int usuarioId,
        string ticker,
        string nomeAtivo,
        CategoriaAtivo categoria,
        TipoOperacao tipoOperacao,
        DateTime dataOperacao,
        decimal quantidade,
        decimal precoUnitario,
        DateTime dataReferenciaHoje,
        DateTime? dataCriacaoUtc = null)
    {
        if (usuarioId <= 0)
            throw new ArgumentException("Usuário inválido.");

        UsuarioId = usuarioId;
        ValidarEAtribuir(ticker, nomeAtivo, categoria, tipoOperacao, dataOperacao, quantidade, precoUnitario, dataReferenciaHoje);
        DataCriacao = dataCriacaoUtc ?? DateTime.UtcNow;
    }

    public void Atualizar(
        string ticker,
        string nomeAtivo,
        CategoriaAtivo categoria,
        TipoOperacao tipoOperacao,
        DateTime dataOperacao,
        decimal quantidade,
        decimal precoUnitario,
        DateTime dataReferenciaHoje)
    {
        ValidarEAtribuir(ticker, nomeAtivo, categoria, tipoOperacao, dataOperacao, quantidade, precoUnitario, dataReferenciaHoje);
    }

    private void ValidarEAtribuir(
        string ticker,
        string nomeAtivo,
        CategoriaAtivo categoria,
        TipoOperacao tipoOperacao,
        DateTime dataOperacao,
        decimal quantidade,
        decimal precoUnitario,
        DateTime dataReferenciaHoje)
    {
        if (string.IsNullOrWhiteSpace(ticker))
            throw new ArgumentException("Ticker é obrigatório.");

        var tickerLimpo = ticker.Trim().ToUpperInvariant();
        if (tickerLimpo.Length > 12)
            throw new ArgumentException("Ticker deve ter no máximo 12 caracteres.");

        if (string.IsNullOrWhiteSpace(nomeAtivo))
            throw new ArgumentException("Nome do ativo é obrigatório.");

        var nomeLimpo = nomeAtivo.Trim();
        if (nomeLimpo.Length > 120)
            throw new ArgumentException("Nome do ativo deve ter no máximo 120 caracteres.");

        // Renda Variável aceita apenas Ação (incluindo BDRs), FII ou ETF.
        if (categoria != CategoriaAtivo.Acao && categoria != CategoriaAtivo.Fii && categoria != CategoriaAtivo.Etf)
            throw new ArgumentException("Categoria inválida para Renda Variável. Use Acao, Fii ou Etf.");

        if (tipoOperacao != TipoOperacao.Compra && tipoOperacao != TipoOperacao.Venda)
            throw new ArgumentException("Tipo de operação inválido. Use Compra ou Venda.");

        var dataLimpa = dataOperacao.Date;
        var hojeLimpo = dataReferenciaHoje.Date;
        if (dataOperacao == default || dataLimpa > hojeLimpo)
            throw new ArgumentException("Data da operação é inválida ou está no futuro.");

        if (quantidade <= 0m)
            throw new ArgumentException("Quantidade deve ser maior que zero.");

        if (precoUnitario <= 0m)
            throw new ArgumentException("Preço unitário deve ser maior que zero.");

        Ticker = tickerLimpo;
        NomeAtivo = nomeLimpo;
        Categoria = categoria;
        TipoOperacao = tipoOperacao;
        DataOperacao = dataLimpa;
        Quantidade = decimal.Round(quantidade, 6);
        PrecoUnitario = decimal.Round(precoUnitario, 4);
    }
}
