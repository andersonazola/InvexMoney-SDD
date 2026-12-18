using Invex.Application.Dtos.Request;
using Invex.Application.Dtos.Response;

namespace Invex.Application.Interfaces;

public interface IPortifolioApplication
{
    // Consultas da tela de Portfólio
    Task<ResumoPortifolioResponse> ObterResumoAsync(int usuarioId);
    Task<DistribuicaoPortifolioResponse> ObterDistribuicaoAsync(int usuarioId);
    Task<DesempenhoPortifolioResponse> ObterDesempenhoAsync(int usuarioId, string periodo);
    Task<MeusAtivosPortifolioResponse> ObterMeusAtivosAsync(int usuarioId, bool verTodos = false, string categoria = null);

    // Transações de Renda Variável (B3)
    Task<List<TransacaoRendaVariavelResponse>> ListarTransacoesAsync(int usuarioId, string ticker = null, DateTime? dataInicio = null, DateTime? dataFim = null);
    Task<TransacaoRendaVariavelResponse> CadastrarTransacaoAsync(int usuarioId, TransacaoRendaVariavelRequest request);
    Task<TransacaoRendaVariavelResponse> AtualizarTransacaoAsync(int usuarioId, int id, TransacaoRendaVariavelRequest request);
    Task ExcluirTransacaoAsync(int usuarioId, int id);

    // Aplicações de Renda Fixa
    Task<List<AplicacaoRendaFixaResponse>> ListarAplicacoesRendaFixaAsync(int usuarioId);
    Task<AplicacaoRendaFixaResponse> CadastrarAplicacaoRendaFixaAsync(int usuarioId, AplicacaoRendaFixaRequest request);
    Task<AplicacaoRendaFixaResponse> AtualizarAplicacaoRendaFixaAsync(int usuarioId, int id, AplicacaoRendaFixaRequest request);
    Task ExcluirAplicacaoRendaFixaAsync(int usuarioId, int id);
}
