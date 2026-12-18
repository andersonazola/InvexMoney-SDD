using System.Data;
using Dapper;
using Invex.Domain.Entidades;
using Invex.Repository.Context;
using Invex.Repository.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Invex.Repository;

public class PortifolioRepository : BaseRepository, IPortifolioRepository
{
    public PortifolioRepository(InvexContext context) : base(context) { }

    // -------------------------------------------------------------------------
    // Transações de Renda Variável (B3)
    // -------------------------------------------------------------------------

    public async Task<int> CriarTransacaoAsync(TransacaoRendaVariavel transacao)
    {
        const string sql = "sp_CriarTransacaoRendaVariavel";

        var parametros = new
        {
            transacao.UsuarioId,
            transacao.Ticker,
            transacao.NomeAtivo,
            Categoria = (int)transacao.Categoria,
            TipoOperacao = (int)transacao.TipoOperacao,
            DataOperacao = transacao.DataOperacao.Date,
            transacao.Quantidade,
            transacao.PrecoUnitario,
            transacao.DataCriacao
        };

        using var connection = CriarConexao();
        return await connection.QuerySingleAsync<int>(sql, parametros, commandType: CommandType.StoredProcedure);
    }

    public async Task<bool> AtualizarTransacaoAsync(TransacaoRendaVariavel transacao)
    {
        // A procedure filtra por Id e UsuarioId e retorna @@ROWCOUNT para evitar problemas com SET NOCOUNT ON.
        const string sql = "sp_AtualizarTransacaoRendaVariavel";

        var parametros = new
        {
            transacao.Id,
            transacao.UsuarioId,
            transacao.Ticker,
            transacao.NomeAtivo,
            Categoria = (int)transacao.Categoria,
            TipoOperacao = (int)transacao.TipoOperacao,
            DataOperacao = transacao.DataOperacao.Date,
            transacao.Quantidade,
            transacao.PrecoUnitario
        };

        using var connection = CriarConexao();
        var linhasAfetadas = await connection.QuerySingleAsync<int>(sql, parametros, commandType: CommandType.StoredProcedure);
        return linhasAfetadas > 0;
    }

    public async Task<bool> ExcluirTransacaoAsync(int id, int usuarioId)
    {
        const string sql = "sp_ExcluirTransacaoRendaVariavel";
        var parametros = new { Id = id, UsuarioId = usuarioId };

        using var connection = CriarConexao();
        var linhasAfetadas = await connection.QuerySingleAsync<int>(sql, parametros, commandType: CommandType.StoredProcedure);
        return linhasAfetadas > 0;
    }

    public async Task<TransacaoRendaVariavel?> ObterTransacaoPorIdAsync(int id, int usuarioId)
    {
        const string sql = "sp_ObterTransacaoRendaVariavelPorId";
        var parametros = new { Id = id, UsuarioId = usuarioId };

        using var connection = CriarConexao();
        return await connection.QuerySingleOrDefaultAsync<TransacaoRendaVariavel>(sql, parametros, commandType: CommandType.StoredProcedure);
    }

    public async Task<List<TransacaoRendaVariavel>> ListarTransacoesPorUsuarioAsync(int usuarioId)
    {
        const string sql = "sp_ListarTransacoesRendaVariavelPorUsuario";
        var parametros = new { UsuarioId = usuarioId };

        using var connection = CriarConexao();
        var resultado = await connection.QueryAsync<TransacaoRendaVariavel>(sql, parametros, commandType: CommandType.StoredProcedure);
        return resultado.ToList();
    }

    public async Task<List<TransacaoRendaVariavel>> ListarTransacoesPorTickerAsync(int usuarioId, string ticker)
    {
        const string sql = "sp_ListarTransacoesRendaVariavelPorTicker";
        var parametros = new
        {
            UsuarioId = usuarioId,
            Ticker = ticker.Trim().ToUpperInvariant()
        };

        using var connection = CriarConexao();
        var resultado = await connection.QueryAsync<TransacaoRendaVariavel>(sql, parametros, commandType: CommandType.StoredProcedure);
        return resultado.ToList();
    }

    // -------------------------------------------------------------------------
    // Aplicações de Renda Fixa
    // -------------------------------------------------------------------------

    public async Task<int> CriarAplicacaoRendaFixaAsync(AplicacaoRendaFixa aplicacao)
    {
        const string sql = "sp_CriarAplicacaoRendaFixa";

        var parametros = new
        {
            aplicacao.UsuarioId,
            aplicacao.NomeTitulo,
            TipoAplicacao = (int)aplicacao.TipoAplicacao,
            TipoIndexador = (int)aplicacao.TipoIndexador,
            aplicacao.TaxaContratada,
            aplicacao.ValorAplicado,
            DataAplicacao = aplicacao.DataAplicacao.Date,
            DataVencimento = aplicacao.DataVencimento?.Date,
            DataResgate = aplicacao.DataResgate?.Date,
            aplicacao.ValorResgatado,
            aplicacao.DataCriacao
        };

        using var connection = CriarConexao();
        return await connection.QuerySingleAsync<int>(sql, parametros, commandType: CommandType.StoredProcedure);
    }

    public async Task<bool> AtualizarAplicacaoRendaFixaAsync(AplicacaoRendaFixa aplicacao)
    {
        const string sql = "sp_AtualizarAplicacaoRendaFixa";

        var parametros = new
        {
            aplicacao.Id,
            aplicacao.UsuarioId,
            aplicacao.NomeTitulo,
            TipoAplicacao = (int)aplicacao.TipoAplicacao,
            TipoIndexador = (int)aplicacao.TipoIndexador,
            aplicacao.TaxaContratada,
            aplicacao.ValorAplicado,
            DataAplicacao = aplicacao.DataAplicacao.Date,
            DataVencimento = aplicacao.DataVencimento?.Date,
            DataResgate = aplicacao.DataResgate?.Date,
            aplicacao.ValorResgatado
        };

        using var connection = CriarConexao();
        var linhasAfetadas = await connection.QuerySingleAsync<int>(sql, parametros, commandType: CommandType.StoredProcedure);
        return linhasAfetadas > 0;
    }

    public async Task<bool> ExcluirAplicacaoRendaFixaAsync(int id, int usuarioId)
    {
        const string sql = "sp_ExcluirAplicacaoRendaFixa";
        var parametros = new { Id = id, UsuarioId = usuarioId };

        using var connection = CriarConexao();
        var linhasAfetadas = await connection.QuerySingleAsync<int>(sql, parametros, commandType: CommandType.StoredProcedure);
        return linhasAfetadas > 0;
    }

    public async Task<AplicacaoRendaFixa?> ObterAplicacaoRendaFixaPorIdAsync(int id, int usuarioId)
    {
        const string sql = "sp_ObterAplicacaoRendaFixaPorId";
        var parametros = new { Id = id, UsuarioId = usuarioId };

        using var connection = CriarConexao();
        return await connection.QuerySingleOrDefaultAsync<AplicacaoRendaFixa>(sql, parametros, commandType: CommandType.StoredProcedure);
    }

    public async Task<List<AplicacaoRendaFixa>> ListarAplicacoesRendaFixaPorUsuarioAsync(int usuarioId)
    {
        const string sql = "sp_ListarAplicacoesRendaFixaPorUsuario";
        var parametros = new { UsuarioId = usuarioId };

        using var connection = CriarConexao();
        var resultado = await connection.QueryAsync<AplicacaoRendaFixa>(sql, parametros, commandType: CommandType.StoredProcedure);
        return resultado.ToList();
    }

    private SqlConnection CriarConexao()
    {
        var stringConexao = _context.Database.GetDbConnection().ConnectionString;
        return new SqlConnection(stringConexao);
    }
}
