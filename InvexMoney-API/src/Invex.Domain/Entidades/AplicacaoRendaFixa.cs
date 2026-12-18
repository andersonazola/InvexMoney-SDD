using Invex.Domain.Enums;

namespace Invex.Domain.Entidades;

public class AplicacaoRendaFixa
{
    public int Id { get; private set; }
    public int UsuarioId { get; private set; }
    public string NomeTitulo { get; private set; }
    public TipoAplicacaoRendaFixa TipoAplicacao { get; private set; }
    public TipoIndexadorRendaFixa TipoIndexador { get; private set; }
    public decimal TaxaContratada { get; private set; }
    public decimal ValorAplicado { get; private set; }
    public DateTime DataAplicacao { get; private set; }
    public DateTime? DataVencimento { get; private set; }
    public DateTime? DataResgate { get; private set; }
    public decimal? ValorResgatado { get; private set; }
    public DateTime DataCriacao { get; private set; }

    public AplicacaoRendaFixa() { }

    public AplicacaoRendaFixa(
        int usuarioId,
        string nomeTitulo,
        TipoAplicacaoRendaFixa tipoAplicacao,
        TipoIndexadorRendaFixa tipoIndexador,
        decimal taxaContratada,
        decimal valorAplicado,
        DateTime dataAplicacao,
        DateTime? dataVencimento,
        DateTime? dataResgate,
        decimal? valorResgatado,
        DateTime dataReferenciaHoje,
        DateTime? dataCriacaoUtc = null)
    {
        if (usuarioId <= 0)
            throw new ArgumentException("Usuário inválido.");

        UsuarioId = usuarioId;
        ValidarEAtribuir(
            nomeTitulo,
            tipoAplicacao,
            tipoIndexador,
            taxaContratada,
            valorAplicado,
            dataAplicacao,
            dataVencimento,
            dataResgate,
            valorResgatado,
            dataReferenciaHoje);
        DataCriacao = dataCriacaoUtc ?? DateTime.UtcNow;
    }

    public void Atualizar(
        string nomeTitulo,
        TipoAplicacaoRendaFixa tipoAplicacao,
        TipoIndexadorRendaFixa tipoIndexador,
        decimal taxaContratada,
        decimal valorAplicado,
        DateTime dataAplicacao,
        DateTime? dataVencimento,
        DateTime? dataResgate,
        decimal? valorResgatado,
        DateTime dataReferenciaHoje)
    {
        ValidarEAtribuir(
            nomeTitulo,
            tipoAplicacao,
            tipoIndexador,
            taxaContratada,
            valorAplicado,
            dataAplicacao,
            dataVencimento,
            dataResgate,
            valorResgatado,
            dataReferenciaHoje);
    }

    public bool EstaAberta()
    {
        return !DataResgate.HasValue;
    }

    private void ValidarEAtribuir(
        string nomeTitulo,
        TipoAplicacaoRendaFixa tipoAplicacao,
        TipoIndexadorRendaFixa tipoIndexador,
        decimal taxaContratada,
        decimal valorAplicado,
        DateTime dataAplicacao,
        DateTime? dataVencimento,
        DateTime? dataResgate,
        decimal? valorResgatado,
        DateTime dataReferenciaHoje)
    {
        if (string.IsNullOrWhiteSpace(nomeTitulo))
            throw new ArgumentException("Nome do título é obrigatório.");

        var nomeLimpo = nomeTitulo.Trim();
        if (nomeLimpo.Length > 120)
            throw new ArgumentException("Nome do título deve ter no máximo 120 caracteres.");

        if (!Enum.IsDefined(typeof(TipoAplicacaoRendaFixa), tipoAplicacao))
            throw new ArgumentException("Tipo de aplicação de Renda Fixa inválido.");

        if (!Enum.IsDefined(typeof(TipoIndexadorRendaFixa), tipoIndexador))
            throw new ArgumentException("Tipo de indexador de Renda Fixa inválido.");

        // Em IPCA + taxa é possível contratar IPCA + 0%, nos demais a taxa precisa ser positiva.
        if (tipoIndexador == TipoIndexadorRendaFixa.IpcaMaisTaxa)
        {
            if (taxaContratada < 0m)
                throw new ArgumentException("Taxa contratada para IPCA + taxa não pode ser negativa.");
        }
        else if (taxaContratada <= 0m)
        {
            throw new ArgumentException("Taxa contratada deve ser maior que zero.");
        }

        if (valorAplicado <= 0m)
            throw new ArgumentException("Valor aplicado deve ser maior que zero.");

        var aplicacaoLimpa = dataAplicacao.Date;
        var hojeLimpo = dataReferenciaHoje.Date;

        if (dataAplicacao == default || aplicacaoLimpa > hojeLimpo)
            throw new ArgumentException("Data da aplicação é inválida ou está no futuro.");

        DateTime? vencimentoLimpo = null;
        if (dataVencimento.HasValue)
        {
            if (dataVencimento.Value == default || dataVencimento.Value.Date <= aplicacaoLimpa)
                throw new ArgumentException("Data de vencimento deve ser posterior à data da aplicação.");

            vencimentoLimpo = dataVencimento.Value.Date;
        }

        DateTime? resgateLimpo = null;
        decimal? valorResgateLimpo = null;

        if (dataResgate.HasValue)
        {
            var dataResgateData = dataResgate.Value.Date;
            if (dataResgateData < aplicacaoLimpa || dataResgateData > hojeLimpo)
                throw new ArgumentException("Data de resgate deve estar entre a data da aplicação e hoje.");

            resgateLimpo = dataResgateData;

            if (valorResgatado.HasValue)
            {
                if (valorResgatado.Value <= 0m)
                    throw new ArgumentException("Valor resgatado deve ser maior que zero.");

                valorResgateLimpo = decimal.Round(valorResgatado.Value, 2);
            }
        }
        else if (valorResgatado.HasValue)
        {
            throw new ArgumentException("Informe a data de resgate ao preencher o valor resgatado.");
        }

        NomeTitulo = nomeLimpo;
        TipoAplicacao = tipoAplicacao;
        TipoIndexador = tipoIndexador;
        TaxaContratada = decimal.Round(taxaContratada, 4);
        ValorAplicado = decimal.Round(valorAplicado, 2);
        DataAplicacao = aplicacaoLimpa;
        DataVencimento = vencimentoLimpo;
        DataResgate = resgateLimpo;
        ValorResgatado = valorResgateLimpo;
    }
}
