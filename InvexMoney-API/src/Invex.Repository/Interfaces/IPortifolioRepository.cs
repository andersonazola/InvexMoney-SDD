using Invex.Domain.Entidades;

namespace Invex.Repository.Interfaces;

public interface IPortifolioRepository
{
    // Transações de Renda Variável (B3)
    Task<int> CriarTransacaoAsync(TransacaoRendaVariavel transacao);
    Task<bool> AtualizarTransacaoAsync(TransacaoRendaVariavel transacao);
    Task<bool> ExcluirTransacaoAsync(int id, int usuarioId);
    Task<TransacaoRendaVariavel?> ObterTransacaoPorIdAsync(int id, int usuarioId);
    Task<List<TransacaoRendaVariavel>> ListarTransacoesPorUsuarioAsync(int usuarioId);
    Task<List<TransacaoRendaVariavel>> ListarTransacoesPorTickerAsync(int usuarioId, string ticker);

    // Aplicações de Renda Fixa
    Task<int> CriarAplicacaoRendaFixaAsync(AplicacaoRendaFixa aplicacao);
    Task<bool> AtualizarAplicacaoRendaFixaAsync(AplicacaoRendaFixa aplicacao);
    Task<bool> ExcluirAplicacaoRendaFixaAsync(int id, int usuarioId);
    Task<AplicacaoRendaFixa?> ObterAplicacaoRendaFixaPorIdAsync(int id, int usuarioId);
    Task<List<AplicacaoRendaFixa>> ListarAplicacoesRendaFixaPorUsuarioAsync(int usuarioId);
}
