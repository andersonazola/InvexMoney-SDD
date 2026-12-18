using System.Globalization;
using Invex.Application.Dtos.Request;
using Invex.Application.Dtos.Response;
using Invex.Application.Interfaces;
using Invex.Domain.Entidades;
using Invex.Domain.Enums;
using Invex.Domain.Servicos;
using Invex.Repository.Interfaces;
using Invex.Services.Dtos.Response;
using Invex.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Invex.Application;

public class PortifolioApplication : IPortifolioApplication
{
    private const int CodigoSerieCdiDiario = 12;
    private const int CodigoSerieSelicDiaria = 11;
    private const int CodigoSerieIpcaMensal = 433;
    private const int LimitePadraoPorGrupo = 10;

    private const string MensagemPadraoCarteiraVazia =
        "Você ainda não possui ativos cadastrados. Comece a registrar seus investimentos para acompanhar seu patrimônio.";

    private static readonly TimeSpan TempoCacheCotacao = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan TempoCacheHistorico = TimeSpan.FromHours(6);

    private readonly IPortifolioRepository _portifolioRepository;
    private readonly IBrapiService _brapiService;
    private readonly IBancoCentralService _bancoCentralService;
    private readonly IMemoryCache _cache;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PortifolioApplication> _logger;

    public PortifolioApplication(
        IPortifolioRepository portifolioRepository,
        IBrapiService brapiService,
        IBancoCentralService bancoCentralService,
        IMemoryCache cache,
        TimeProvider timeProvider,
        ILogger<PortifolioApplication> logger)
    {
        _portifolioRepository = portifolioRepository;
        _brapiService = brapiService;
        _bancoCentralService = bancoCentralService;
        _cache = cache;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    // =========================================================================
    // Consultas da tela de Portfólio
    // =========================================================================

    public async Task<ResumoPortifolioResponse> ObterResumoAsync(int usuarioId)
    {
        ValidarUsuarioId(usuarioId);

        var carteira = await CarregarCarteiraConsolidadaAsync(usuarioId);
        var agoraUtc = _timeProvider.GetUtcNow().UtcDateTime;

        if (carteira.CarteiraVazia)
        {
            return new ResumoPortifolioResponse
            {
                CarteiraVazia = true,
                MensagemCarteiraVazia = MensagemPadraoCarteiraVazia,
                PatrimonioAtual = 0m,
                QuantidadeAtivos = 0,
                TotalInvestido = 0m,
                ResultadoValor = 0m,
                ResultadoPercentual = 0m,
                PossuiAvisoParcial = false,
                Avisos = new List<string>(),
                AtualizadoEm = agoraUtc
            };
        }

        decimal patrimonioAtual = 0m;
        decimal totalInvestido = 0m;

        foreach (var item in carteira.Itens)
        {
            patrimonioAtual += item.SaldoAtual;
            totalInvestido += item.ValorInvestido;
        }

        patrimonioAtual = decimal.Round(patrimonioAtual, 2);
        totalInvestido = decimal.Round(totalInvestido, 2);

        var resultadoValor = decimal.Round(patrimonioAtual - totalInvestido, 2);
        var resultadoPercentual = totalInvestido > 0m
            ? decimal.Round((resultadoValor / totalInvestido) * 100m, 2)
            : 0m;

        return new ResumoPortifolioResponse
        {
            CarteiraVazia = false,
            MensagemCarteiraVazia = null,
            PatrimonioAtual = patrimonioAtual,
            QuantidadeAtivos = carteira.Itens.Count,
            TotalInvestido = totalInvestido,
            ResultadoValor = resultadoValor,
            ResultadoPercentual = resultadoPercentual,
            PossuiAvisoParcial = carteira.Avisos.Count > 0,
            Avisos = carteira.Avisos,
            AtualizadoEm = agoraUtc
        };
    }

    public async Task<DistribuicaoPortifolioResponse> ObterDistribuicaoAsync(int usuarioId)
    {
        ValidarUsuarioId(usuarioId);

        var carteira = await CarregarCarteiraConsolidadaAsync(usuarioId);

        if (carteira.CarteiraVazia)
        {
            return new DistribuicaoPortifolioResponse
            {
                CarteiraVazia = true,
                PatrimonioAtual = 0m,
                Itens = new List<ItemDistribuicaoResponse>(),
                PossuiAvisoParcial = false,
                Avisos = new List<string>()
            };
        }

        var ordenados = new List<ItemConsolidado>(carteira.Itens);
        ordenados.Sort((a, b) => b.SaldoAtual.CompareTo(a.SaldoAtual));

        decimal patrimonioAtual = 0m;
        foreach (var item in ordenados)
        {
            patrimonioAtual += item.SaldoAtual;
        }
        patrimonioAtual = decimal.Round(patrimonioAtual, 2);

        var itensResposta = new List<ItemDistribuicaoResponse>();
        decimal somaPercentuais = 0m;

        foreach (var item in ordenados)
        {
            var percentual = patrimonioAtual > 0m
                ? decimal.Round((item.SaldoAtual / patrimonioAtual) * 100m, 2)
                : 0m;

            somaPercentuais += percentual;

            itensResposta.Add(new ItemDistribuicaoResponse
            {
                Identificador = item.Identificador,
                Nome = item.Nome,
                Categoria = ObterCodigoGrupo(item.Categoria),
                SaldoAtual = item.SaldoAtual,
                Percentual = percentual,
                CotacaoDisponivel = item.CotacaoDisponivel
            });
        }

        // Ajusta eventual diferença de arredondamento (ex.: 99,99% -> 100,00%) no ativo de maior saldo.
        if (patrimonioAtual > 0m && itensResposta.Count > 0 && somaPercentuais != 100m)
        {
            var diferenca = decimal.Round(100m - somaPercentuais, 2);
            itensResposta[0].Percentual = decimal.Round(itensResposta[0].Percentual + diferenca, 2);
        }

        return new DistribuicaoPortifolioResponse
        {
            CarteiraVazia = false,
            PatrimonioAtual = patrimonioAtual,
            Itens = itensResposta,
            PossuiAvisoParcial = carteira.Avisos.Count > 0,
            Avisos = carteira.Avisos
        };
    }

    public async Task<MeusAtivosPortifolioResponse> ObterMeusAtivosAsync(int usuarioId, bool verTodos = false, string categoria = null)
    {
        ValidarUsuarioId(usuarioId);

        CategoriaAtivo? categoriaFiltro = null;
        if (!string.IsNullOrWhiteSpace(categoria))
        {
            categoriaFiltro = ConverterCategoriaFiltro(categoria);
        }

        var carteira = await CarregarCarteiraConsolidadaAsync(usuarioId);

        // Ordem fixa obrigatória (RN-11): 1) Ações (inclui BDRs), 2) FIIs, 3) ETFs, 4) Renda Fixa.
        var ordemGrupos = new[]
        {
            CategoriaAtivo.Acao,
            CategoriaAtivo.Fii,
            CategoriaAtivo.Etf,
            CategoriaAtivo.RendaFixa
        };

        var gruposResposta = new List<GrupoAtivosResponse>();

        foreach (var cat in ordemGrupos)
        {
            var itensDaCategoria = new List<ItemConsolidado>();
            foreach (var item in carteira.Itens)
            {
                if (item.Categoria == cat)
                    itensDaCategoria.Add(item);
            }

            itensDaCategoria.Sort((a, b) => b.SaldoAtual.CompareTo(a.SaldoAtual));

            var expandirEsteGrupo = verTodos && (!categoriaFiltro.HasValue || categoriaFiltro.Value == cat);
            var totalItens = itensDaCategoria.Count;
            var quantidadeRetornar = expandirEsteGrupo
                ? totalItens
                : Math.Min(totalItens, LimitePadraoPorGrupo);

            var itensGrupo = new List<ItemAtivoPortifolioResponse>();
            for (int i = 0; i < quantidadeRetornar; i++)
            {
                var item = itensDaCategoria[i];
                var resultadoValor = decimal.Round(item.SaldoAtual - item.ValorInvestido, 2);
                var resultadoPercentual = item.ValorInvestido > 0m
                    ? decimal.Round((resultadoValor / item.ValorInvestido) * 100m, 2)
                    : 0m;

                itensGrupo.Add(new ItemAtivoPortifolioResponse
                {
                    Identificador = item.Identificador,
                    Nome = item.Nome,
                    Quantidade = item.Quantidade,
                    PrecoMedio = item.PrecoMedio,
                    CotacaoAtual = item.CotacaoAtual,
                    SaldoAtual = item.SaldoAtual,
                    ResultadoValor = resultadoValor,
                    ResultadoPercentual = resultadoPercentual,
                    CotacaoDisponivel = item.CotacaoDisponivel,
                    AvisoItem = item.AvisoItem
                });
            }

            gruposResposta.Add(new GrupoAtivosResponse
            {
                CodigoGrupo = ObterCodigoGrupo(cat),
                TituloGrupo = ObterTituloGrupo(cat),
                TotalItens = totalItens,
                PossuiMais = !expandirEsteGrupo && totalItens > LimitePadraoPorGrupo,
                Itens = itensGrupo
            });
        }

        return new MeusAtivosPortifolioResponse
        {
            CarteiraVazia = carteira.CarteiraVazia,
            Grupos = gruposResposta,
            PossuiAvisoParcial = carteira.Avisos.Count > 0,
            Avisos = carteira.Avisos
        };
    }

    public async Task<DesempenhoPortifolioResponse> ObterDesempenhoAsync(int usuarioId, string periodo)
    {
        ValidarUsuarioId(usuarioId);

        var periodoNormalizado = NormalizarPeriodo(periodo);
        var transacoesRv = await _portifolioRepository.ListarTransacoesPorUsuarioAsync(usuarioId);
        var aplicacoesRf = await _portifolioRepository.ListarAplicacoesRendaFixaPorUsuarioAsync(usuarioId);

        if (transacoesRv.Count == 0 && aplicacoesRf.Count == 0)
        {
            return new DesempenhoPortifolioResponse
            {
                CarteiraVazia = true,
                Periodo = periodoNormalizado,
                MaiorAltaPercentual = 0m,
                MaiorQuedaPercentual = 0m,
                VolatilidadePercentual = 0m,
                Serie = new List<PontoDesempenhoResponse>(),
                PossuiAvisoParcial = false,
                Avisos = new List<string>()
            };
        }

        var hoje = ObterHojeBrasilia();
        var menorDataCarteira = ObterMenorDataDaCarteira(transacoesRv, aplicacoesRf, hoje);
        var dataInicioJanela = CalcularDataInicioJanela(periodoNormalizado, hoje, menorDataCarteira);
        var rangeBrapi = ObterRangeBrapi(periodoNormalizado);

        var avisos = new List<string>();

        // 1. Agrupa transações de RV por ticker e carrega históricos de fechamento na Brapi.
        var transacoesPorTicker = AgruparTransacoesPorTicker(transacoesRv);
        var historicosPorTicker = new Dictionary<string, List<PrecoHistoricoDia>>(StringComparer.OrdinalIgnoreCase);

        foreach (var ticker in transacoesPorTicker.Keys)
        {
            var serieTicker = await ObterHistoricoTickerComCacheAsync(ticker, rangeBrapi, avisos);
            historicosPorTicker[ticker] = serieTicker;
        }

        // 2. Carrega séries do Banco Central necessárias para os títulos de Renda Fixa.
        var seriesBcb = await CarregarSeriesBcbAsync(aplicacoesRf, hoje, avisos);

        // 3. Constrói os pontos diários de valor da carteira e fluxo líquido (aportes - resgates).
        var datasUteis = GerarDatasUteisDaJanela(dataInicioJanela, hoje);
        var pontosDiarios = new List<PontoValorDiario>();

        DateTime? dataAnterior = null;

        foreach (var dataAtual in datasUteis)
        {
            decimal valorCarteiraNoDia = 0m;

            // Soma Renda Variável aberta no dia
            foreach (var par in transacoesPorTicker)
            {
                var ticker = par.Key;
                var listaTicker = par.Value;
                var qtdNoDia = CalculadoraPosicaoRendaVariavel.CalcularQuantidadeNaData(listaTicker, dataAtual);
                if (qtdNoDia <= 0m)
                    continue;

                var precoNoDia = ObterPrecoNoDia(historicosPorTicker[ticker], listaTicker, dataAtual);
                valorCarteiraNoDia += qtdNoDia * precoNoDia;
            }

            // Soma Renda Fixa ativa no dia
            foreach (var rf in aplicacoesRf)
            {
                if (rf.DataAplicacao.Date > dataAtual)
                    continue;

                if (rf.DataResgate.HasValue && rf.DataResgate.Value.Date <= dataAtual)
                    continue;

                var saldoRf = CalcularSaldoRendaFixaNoDia(rf, dataAtual, seriesBcb, out _);
                valorCarteiraNoDia += saldoRf;
            }

            // Fluxo líquido entre o último dia da série (exclusivo) e o dia atual (inclusivo).
            decimal fluxoLiquido = 0m;
            if (dataAnterior.HasValue)
            {
                fluxoLiquido = CalcularFluxoLiquidoNoIntervalo(transacoesRv, aplicacoesRf, dataAnterior.Value, dataAtual, seriesBcb);
            }

            pontosDiarios.Add(new PontoValorDiario
            {
                Data = dataAtual,
                ValorCarteira = decimal.Round(valorCarteiraNoDia, 2),
                FluxoLiquido = decimal.Round(fluxoLiquido, 2)
            });

            dataAnterior = dataAtual;
        }

        var calculo = CalculadoraDesempenhoCarteira.Calcular(pontosDiarios);
        var serieResposta = new List<PontoDesempenhoResponse>();

        foreach (var ponto in calculo.Serie)
        {
            serieResposta.Add(new PontoDesempenhoResponse
            {
                Data = ponto.Data,
                ValorCarteira = ponto.ValorCarteira,
                RetornoAcumuladoPercentual = ponto.RetornoAcumuladoPercentual
            });
        }

        return new DesempenhoPortifolioResponse
        {
            CarteiraVazia = false,
            Periodo = periodoNormalizado,
            MaiorAltaPercentual = calculo.MaiorAltaPercentual,
            MaiorQuedaPercentual = calculo.MaiorQuedaPercentual,
            VolatilidadePercentual = calculo.VolatilidadePercentual,
            Serie = serieResposta,
            PossuiAvisoParcial = avisos.Count > 0,
            Avisos = avisos
        };
    }

    // =========================================================================
    // CRUD de Transações de Renda Variável (B3)
    // =========================================================================

    public async Task<List<TransacaoRendaVariavelResponse>> ListarTransacoesAsync(
        int usuarioId,
        string ticker = null,
        DateTime? dataInicio = null,
        DateTime? dataFim = null)
    {
        ValidarUsuarioId(usuarioId);

        if (dataInicio.HasValue && dataFim.HasValue && dataFim.Value.Date < dataInicio.Value.Date)
            throw new ArgumentException("Data final não pode ser anterior à data inicial.");

        var transacoes = string.IsNullOrWhiteSpace(ticker)
            ? await _portifolioRepository.ListarTransacoesPorUsuarioAsync(usuarioId)
            : await _portifolioRepository.ListarTransacoesPorTickerAsync(usuarioId, ticker);

        var resposta = new List<TransacaoRendaVariavelResponse>();

        foreach (var transacao in transacoes)
        {
            if (dataInicio.HasValue && transacao.DataOperacao.Date < dataInicio.Value.Date)
                continue;

            if (dataFim.HasValue && transacao.DataOperacao.Date > dataFim.Value.Date)
                continue;

            resposta.Add(MapearTransacaoResponse(transacao, transacao.Id));
        }

        return resposta;
    }

    public async Task<TransacaoRendaVariavelResponse> CadastrarTransacaoAsync(int usuarioId, TransacaoRendaVariavelRequest request)
    {
        ValidarUsuarioId(usuarioId);
        if (request == null)
            throw new ArgumentException("Dados da transação são obrigatórios.");

        var categoria = ConverterCategoriaRendaVariavel(request.Categoria);
        var tipoOperacao = ConverterTipoOperacao(request.TipoOperacao);

        if (string.IsNullOrWhiteSpace(request.Ticker))
            throw new ArgumentException("Ticker é obrigatório.");

        var tickerLimpo = request.Ticker.Trim().ToUpperInvariant();
        var hojeBrasilia = ObterHojeBrasilia();
        ValidarDadosBasicosTransacao(tickerLimpo, request, hojeBrasilia);

        var nomeAtivo = await ValidarEObterNomeAtivoB3Async(tickerLimpo);
        var agoraUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var novaTransacao = new TransacaoRendaVariavel(
            usuarioId,
            tickerLimpo,
            nomeAtivo,
            categoria,
            tipoOperacao,
            request.DataOperacao,
            request.Quantidade,
            request.PrecoUnitario,
            hojeBrasilia,
            agoraUtc);

        // Simula o histórico completo do ticker para impedir venda acima do saldo disponível (RN-04 / CA-06).
        var historicoAtual = await _portifolioRepository.ListarTransacoesPorTickerAsync(usuarioId, tickerLimpo);
        historicoAtual.Add(novaTransacao);
        CalculadoraPosicaoRendaVariavel.ValidarECalcularPosicaoDoTicker(historicoAtual);

        var idCriado = await _portifolioRepository.CriarTransacaoAsync(novaTransacao);
        return MapearTransacaoResponse(novaTransacao, idCriado);
    }

    public async Task<TransacaoRendaVariavelResponse> AtualizarTransacaoAsync(int usuarioId, int id, TransacaoRendaVariavelRequest request)
    {
        ValidarUsuarioId(usuarioId);
        if (id <= 0)
            throw new ArgumentException("Identificador da transação inválido.");

        if (request == null)
            throw new ArgumentException("Dados da transação são obrigatórios.");

        var existente = await _portifolioRepository.ObterTransacaoPorIdAsync(id, usuarioId);
        if (existente == null)
            throw new KeyNotFoundException("Transação não encontrada.");

        var categoria = ConverterCategoriaRendaVariavel(request.Categoria);
        var tipoOperacao = ConverterTipoOperacao(request.TipoOperacao);

        if (string.IsNullOrWhiteSpace(request.Ticker))
            throw new ArgumentException("Ticker é obrigatório.");

        var tickerAnterior = existente.Ticker;
        var tickerNovo = request.Ticker.Trim().ToUpperInvariant();
        var hojeBrasilia = ObterHojeBrasilia();
        ValidarDadosBasicosTransacao(tickerNovo, request, hojeBrasilia);

        var nomeAtivo = string.Equals(tickerAnterior, tickerNovo, StringComparison.OrdinalIgnoreCase)
            ? existente.NomeAtivo
            : await ValidarEObterNomeAtivoB3Async(tickerNovo);

        // Atualiza a cópia em memória e valida a consistência cronológica antes de gravar no banco (CA-07).
        existente.Atualizar(
            tickerNovo,
            nomeAtivo,
            categoria,
            tipoOperacao,
            request.DataOperacao,
            request.Quantidade,
            request.PrecoUnitario,
            hojeBrasilia);

        if (string.Equals(tickerAnterior, tickerNovo, StringComparison.OrdinalIgnoreCase))
        {
            var listaTicker = await _portifolioRepository.ListarTransacoesPorTickerAsync(usuarioId, tickerNovo);
            var simulacao = SubstituirNaLista(listaTicker, id, existente);
            CalculadoraPosicaoRendaVariavel.ValidarECalcularPosicaoDoTicker(simulacao);
        }
        else
        {
            // Se mudou o ticker, valida tanto o ticker antigo (sem esta transação) quanto o novo (com ela).
            var listaAntiga = await _portifolioRepository.ListarTransacoesPorTickerAsync(usuarioId, tickerAnterior);
            var simulacaoAntiga = RemoverDaLista(listaAntiga, id);
            CalculadoraPosicaoRendaVariavel.ValidarECalcularPosicaoDoTicker(simulacaoAntiga);

            var listaNova = await _portifolioRepository.ListarTransacoesPorTickerAsync(usuarioId, tickerNovo);
            listaNova.Add(existente);
            CalculadoraPosicaoRendaVariavel.ValidarECalcularPosicaoDoTicker(listaNova);
        }

        var atualizado = await _portifolioRepository.AtualizarTransacaoAsync(existente);
        if (!atualizado)
            throw new KeyNotFoundException("Transação não encontrada.");

        return MapearTransacaoResponse(existente, existente.Id);
    }

    public async Task ExcluirTransacaoAsync(int usuarioId, int id)
    {
        ValidarUsuarioId(usuarioId);
        if (id <= 0)
            throw new ArgumentException("Identificador da transação inválido.");

        var existente = await _portifolioRepository.ObterTransacaoPorIdAsync(id, usuarioId);
        if (existente == null)
            throw new KeyNotFoundException("Transação não encontrada.");

        // Valida se remover esta transação não deixa alguma venda posterior com saldo negativo (CA-07).
        var listaTicker = await _portifolioRepository.ListarTransacoesPorTickerAsync(usuarioId, existente.Ticker);
        var restantes = RemoverDaLista(listaTicker, id);
        CalculadoraPosicaoRendaVariavel.ValidarECalcularPosicaoDoTicker(restantes);

        var excluido = await _portifolioRepository.ExcluirTransacaoAsync(id, usuarioId);
        if (!excluido)
            throw new KeyNotFoundException("Transação não encontrada.");
    }

    // =========================================================================
    // CRUD de Aplicações de Renda Fixa
    // =========================================================================

    public async Task<List<AplicacaoRendaFixaResponse>> ListarAplicacoesRendaFixaAsync(int usuarioId)
    {
        ValidarUsuarioId(usuarioId);

        var aplicacoes = await _portifolioRepository.ListarAplicacoesRendaFixaPorUsuarioAsync(usuarioId);
        var resposta = new List<AplicacaoRendaFixaResponse>();

        foreach (var aplicacao in aplicacoes)
        {
            resposta.Add(MapearRendaFixaResponse(aplicacao, aplicacao.Id));
        }

        return resposta;
    }

    public async Task<AplicacaoRendaFixaResponse> CadastrarAplicacaoRendaFixaAsync(int usuarioId, AplicacaoRendaFixaRequest request)
    {
        ValidarUsuarioId(usuarioId);
        if (request == null)
            throw new ArgumentException("Dados da aplicação de Renda Fixa são obrigatórios.");

        var tipoAplicacao = ConverterTipoAplicacaoRendaFixa(request.TipoAplicacao);
        var tipoIndexador = ConverterTipoIndexadorRendaFixa(request.TipoIndexador);
        var hojeBrasilia = ObterHojeBrasilia();
        var agoraUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var aplicacao = new AplicacaoRendaFixa(
            usuarioId,
            request.NomeTitulo,
            tipoAplicacao,
            tipoIndexador,
            request.TaxaContratada,
            request.ValorAplicado,
            request.DataAplicacao,
            request.DataVencimento,
            request.DataResgate,
            request.ValorResgatado,
            hojeBrasilia,
            agoraUtc);

        var idCriado = await _portifolioRepository.CriarAplicacaoRendaFixaAsync(aplicacao);
        return MapearRendaFixaResponse(aplicacao, idCriado);
    }

    public async Task<AplicacaoRendaFixaResponse> AtualizarAplicacaoRendaFixaAsync(int usuarioId, int id, AplicacaoRendaFixaRequest request)
    {
        ValidarUsuarioId(usuarioId);
        if (id <= 0)
            throw new ArgumentException("Identificador da aplicação inválido.");

        if (request == null)
            throw new ArgumentException("Dados da aplicação de Renda Fixa são obrigatórios.");

        var existente = await _portifolioRepository.ObterAplicacaoRendaFixaPorIdAsync(id, usuarioId);
        if (existente == null)
            throw new KeyNotFoundException("Aplicação de Renda Fixa não encontrada.");

        var tipoAplicacao = ConverterTipoAplicacaoRendaFixa(request.TipoAplicacao);
        var tipoIndexador = ConverterTipoIndexadorRendaFixa(request.TipoIndexador);
        var hojeBrasilia = ObterHojeBrasilia();

        existente.Atualizar(
            request.NomeTitulo,
            tipoAplicacao,
            tipoIndexador,
            request.TaxaContratada,
            request.ValorAplicado,
            request.DataAplicacao,
            request.DataVencimento,
            request.DataResgate,
            request.ValorResgatado,
            hojeBrasilia);

        var atualizado = await _portifolioRepository.AtualizarAplicacaoRendaFixaAsync(existente);
        if (!atualizado)
            throw new KeyNotFoundException("Aplicação de Renda Fixa não encontrada.");

        return MapearRendaFixaResponse(existente, existente.Id);
    }

    public async Task ExcluirAplicacaoRendaFixaAsync(int usuarioId, int id)
    {
        ValidarUsuarioId(usuarioId);
        if (id <= 0)
            throw new ArgumentException("Identificador da aplicação inválido.");

        var excluido = await _portifolioRepository.ExcluirAplicacaoRendaFixaAsync(id, usuarioId);
        if (!excluido)
            throw new KeyNotFoundException("Aplicação de Renda Fixa não encontrada.");
    }

    // =========================================================================
    // Consolidação da carteira e integração resiliente (Brapi + Banco Central)
    // =========================================================================

    private async Task<CarteiraConsolidada> CarregarCarteiraConsolidadaAsync(int usuarioId)
    {
        var transacoesRv = await _portifolioRepository.ListarTransacoesPorUsuarioAsync(usuarioId);
        var aplicacoesRf = await _portifolioRepository.ListarAplicacoesRendaFixaPorUsuarioAsync(usuarioId);

        var posicoesRv = CalculadoraPosicaoRendaVariavel.CalcularPosicoesAbertas(transacoesRv);
        var aplicacoesRfAbertas = new List<AplicacaoRendaFixa>();

        foreach (var aplicacao in aplicacoesRf)
        {
            if (aplicacao.EstaAberta())
                aplicacoesRfAbertas.Add(aplicacao);
        }

        if (posicoesRv.Count == 0 && aplicacoesRfAbertas.Count == 0)
        {
            return new CarteiraConsolidada { CarteiraVazia = true };
        }

        var consolidada = new CarteiraConsolidada { CarteiraVazia = false };
        var hojeBrasilia = ObterHojeBrasilia();

        // 1. Valoriza posições abertas de Renda Variável usando cotações da Brapi (com fallback).
        if (posicoesRv.Count > 0)
        {
            var tickers = new List<string>();
            foreach (var pos in posicoesRv)
            {
                tickers.Add(pos.Ticker);
            }

            var cotacoes = await ObterCotacoesComCacheAsync(tickers, consolidada.Avisos);

            foreach (var pos in posicoesRv)
            {
                cotacoes.TryGetValue(pos.Ticker, out var cotacaoBrapi);

                if (cotacaoBrapi != null && cotacaoBrapi.RegularMarketPrice.HasValue && cotacaoBrapi.RegularMarketPrice.Value > 0m)
                {
                    var precoAtual = decimal.Round(cotacaoBrapi.RegularMarketPrice.Value, 2);
                    var saldoAtual = decimal.Round(pos.Quantidade * precoAtual, 2);
                    var nomeExibicao = !string.IsNullOrWhiteSpace(cotacaoBrapi.ShortName)
                        ? cotacaoBrapi.ShortName
                        : pos.NomeAtivo;

                    consolidada.Itens.Add(new ItemConsolidado
                    {
                        Identificador = pos.Ticker,
                        Nome = nomeExibicao,
                        Categoria = pos.Categoria,
                        Quantidade = pos.Quantidade,
                        PrecoMedio = pos.PrecoMedio,
                        ValorInvestido = pos.ValorInvestido,
                        CotacaoAtual = precoAtual,
                        SaldoAtual = saldoAtual,
                        CotacaoDisponivel = true,
                        AvisoItem = null
                    });
                }
                else
                {
                    var avisoAtivo = $"Cotação atual indisponível para {pos.Ticker}. Exibindo valor com base no preço médio salvo.";
                    AdicionarAvisoUnico(consolidada.Avisos, avisoAtivo);

                    consolidada.Itens.Add(new ItemConsolidado
                    {
                        Identificador = pos.Ticker,
                        Nome = pos.NomeAtivo,
                        Categoria = pos.Categoria,
                        Quantidade = pos.Quantidade,
                        PrecoMedio = pos.PrecoMedio,
                        ValorInvestido = pos.ValorInvestido,
                        CotacaoAtual = null,
                        SaldoAtual = pos.ValorInvestido,
                        CotacaoDisponivel = false,
                        AvisoItem = avisoAtivo
                    });
                }
            }
        }

        // 2. Valoriza aplicações abertas de Renda Fixa usando indicadores do Banco Central (com fallback).
        if (aplicacoesRfAbertas.Count > 0)
        {
            var seriesBcb = await CarregarSeriesBcbAsync(aplicacoesRfAbertas, hojeBrasilia, consolidada.Avisos);

            foreach (var rf in aplicacoesRfAbertas)
            {
                var saldoAtual = CalcularSaldoRendaFixaNoDia(rf, hojeBrasilia, seriesBcb, out var indiceDisponivel);
                string avisoItem = null;

                if (!indiceDisponivel)
                {
                    avisoItem = $"Indicador do Banco Central indisponível para {rf.NomeTitulo}. Exibindo valor aplicado salvo.";
                    AdicionarAvisoUnico(consolidada.Avisos, avisoItem);
                }

                consolidada.Itens.Add(new ItemConsolidado
                {
                    Identificador = $"RF-{rf.Id}",
                    Nome = rf.NomeTitulo,
                    Categoria = CategoriaAtivo.RendaFixa,
                    Quantidade = 1m,
                    PrecoMedio = rf.ValorAplicado,
                    ValorInvestido = rf.ValorAplicado,
                    CotacaoAtual = indiceDisponivel ? saldoAtual : null,
                    SaldoAtual = saldoAtual,
                    CotacaoDisponivel = indiceDisponivel,
                    AvisoItem = avisoItem
                });
            }
        }

        return consolidada;
    }

    private async Task<string> ValidarEObterNomeAtivoB3Async(string tickerLimpo)
    {
        var chaveCache = $"portifolio_cotacao_{tickerLimpo}";
        if (_cache.TryGetValue(chaveCache, out BrapiQuoteItemResponse emCache) && emCache != null)
        {
            return ExtrairNomeAtivo(emCache, tickerLimpo);
        }

        BrapiQuoteItemResponse cotacao;
        try
        {
            cotacao = await _brapiService.ObterCotacaoAsync(tickerLimpo);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao validar ticker {Ticker} na Brapi.", tickerLimpo);
            throw new InvalidOperationException("Não foi possível validar o ativo na B3 no momento. Tente novamente em instantes.");
        }

        if (cotacao == null)
            throw new ArgumentException($"Ativo '{tickerLimpo}' não encontrado na B3.");

        _cache.Set(chaveCache, cotacao, TempoCacheCotacao);
        return ExtrairNomeAtivo(cotacao, tickerLimpo);
    }

    private async Task<Dictionary<string, BrapiQuoteItemResponse>> ObterCotacoesComCacheAsync(
        List<string> tickers,
        List<string> avisos)
    {
        var resultado = new Dictionary<string, BrapiQuoteItemResponse>(StringComparer.OrdinalIgnoreCase);
        var pendentes = new List<string>();

        foreach (var ticker in tickers)
        {
            var chaveCache = $"portifolio_cotacao_{ticker}";
            if (_cache.TryGetValue(chaveCache, out BrapiQuoteItemResponse emCache) && emCache != null)
            {
                resultado[ticker] = emCache;
            }
            else
            {
                pendentes.Add(ticker);
            }
        }

        if (pendentes.Count == 0)
            return resultado;

        try
        {
            var obtidas = await _brapiService.ObterCotacoesAsync(pendentes);
            foreach (var par in obtidas)
            {
                resultado[par.Key] = par.Value;
                _cache.Set($"portifolio_cotacao_{par.Key}", par.Value, TempoCacheCotacao);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao consultar cotações na Brapi.");
            AdicionarAvisoUnico(avisos, "Serviço externo de cotações (Brapi) indisponível no momento. Exibindo dados salvos.");
        }

        return resultado;
    }

    private async Task<List<PrecoHistoricoDia>> ObterHistoricoTickerComCacheAsync(
        string ticker,
        string rangeBrapi,
        List<string> avisos)
    {
        var chaveCache = $"portifolio_hist_{ticker}_{rangeBrapi}";
        if (_cache.TryGetValue(chaveCache, out List<PrecoHistoricoDia> emCache) && emCache != null)
            return emCache;

        var lista = new List<PrecoHistoricoDia>();

        try
        {
            var bruto = await _brapiService.ObterHistoricoCotacaoAsync(ticker, rangeBrapi);

            foreach (var item in bruto)
            {
                if (item.Date <= 0)
                    continue;

                var preco = item.Close ?? item.AdjustedClose;
                if (!preco.HasValue || preco.Value <= 0m)
                    continue;

                var data = DateTimeOffset.FromUnixTimeSeconds(item.Date).UtcDateTime.Date;
                lista.Add(new PrecoHistoricoDia
                {
                    Data = data,
                    PrecoFechamento = preco.Value
                });
            }

            lista.Sort((a, b) => a.Data.CompareTo(b.Data));

            if (lista.Count > 0)
            {
                _cache.Set(chaveCache, lista, TempoCacheHistorico);
            }
            else
            {
                AdicionarAvisoUnico(avisos, $"Histórico de cotações indisponível para {ticker} no período solicitado. Usando preço de referência salvo.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao consultar histórico de {Ticker} ({Range}) na Brapi.", ticker, rangeBrapi);
            AdicionarAvisoUnico(avisos, $"Histórico de cotações indisponível para {ticker} no período solicitado. Usando preço de referência salvo.");
        }

        return lista;
    }

    private async Task<SeriesBancoCentralCarregadas> CarregarSeriesBcbAsync(
        List<AplicacaoRendaFixa> aplicacoes,
        DateTime hojeBrasilia,
        List<string> avisos)
    {
        var series = new SeriesBancoCentralCarregadas();

        DateTime? menorDataCdi = null;
        DateTime? menorDataSelic = null;
        DateTime? menorDataIpca = null;

        foreach (var rf in aplicacoes)
        {
            if (rf.TipoIndexador == TipoIndexadorRendaFixa.PercentualCdi)
                menorDataCdi = MenorData(menorDataCdi, rf.DataAplicacao.Date);
            else if (rf.TipoIndexador == TipoIndexadorRendaFixa.PercentualSelic)
                menorDataSelic = MenorData(menorDataSelic, rf.DataAplicacao.Date);
            else if (rf.TipoIndexador == TipoIndexadorRendaFixa.IpcaMaisTaxa)
                menorDataIpca = MenorData(menorDataIpca, new DateTime(rf.DataAplicacao.Year, rf.DataAplicacao.Month, 1));
        }

        if (menorDataCdi.HasValue)
        {
            var resultadoCdi = await ObterSerieDiariaBcbComCacheAsync(CodigoSerieCdiDiario, "CDI", menorDataCdi.Value, hojeBrasilia, avisos);
            series.CdiDiario = resultadoCdi.Registros;
            series.CdiDisponivel = resultadoCdi.Disponivel;
        }

        if (menorDataSelic.HasValue)
        {
            var resultadoSelic = await ObterSerieDiariaBcbComCacheAsync(CodigoSerieSelicDiaria, "Selic", menorDataSelic.Value, hojeBrasilia, avisos);
            series.SelicDiaria = resultadoSelic.Registros;
            series.SelicDisponivel = resultadoSelic.Disponivel;
        }

        if (menorDataIpca.HasValue)
        {
            var resultadoIpca = await ObterSerieMensalBcbComCacheAsync(CodigoSerieIpcaMensal, "IPCA", menorDataIpca.Value, hojeBrasilia, avisos);
            series.IpcaMensal = resultadoIpca.Registros;
            series.IpcaDisponivel = resultadoIpca.Disponivel;
        }

        return series;
    }

    private async Task<ResultadoSerieDiaria> ObterSerieDiariaBcbComCacheAsync(
        int codigoSerie,
        string nomeSerie,
        DateTime dataInicial,
        DateTime dataFinal,
        List<string> avisos)
    {
        var chaveCache = $"portifolio_bcb_diaria_{codigoSerie}_{dataInicial:yyyyMMdd}_{dataFinal:yyyyMMdd}";
        if (_cache.TryGetValue(chaveCache, out List<RegistroTaxaDiaria> emCache) && emCache != null)
        {
            return new ResultadoSerieDiaria { Registros = emCache, Disponivel = true };
        }

        try
        {
            var registros = await _bancoCentralService.ObterRegistrosPorPeriodoAsync(codigoSerie, dataInicial, dataFinal);
            var convertidos = new List<RegistroTaxaDiaria>();

            foreach (var reg in registros)
            {
                if (DateTime.TryParseExact(reg.Data, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var data))
                {
                    convertidos.Add(new RegistroTaxaDiaria
                    {
                        Data = data.Date,
                        TaxaPercentual = reg.Valor
                    });
                }
            }

            if (convertidos.Count > 0)
            {
                _cache.Set(chaveCache, convertidos, TempoCacheHistorico);
            }

            return new ResultadoSerieDiaria { Registros = convertidos, Disponivel = true };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao consultar série {CodigoSerie} ({NomeSerie}) no Banco Central.", codigoSerie, nomeSerie);
            AdicionarAvisoUnico(avisos, $"Série {nomeSerie} do Banco Central indisponível no momento. Títulos vinculados exibem o valor aplicado salvo.");
            return new ResultadoSerieDiaria { Registros = new List<RegistroTaxaDiaria>(), Disponivel = false };
        }
    }

    private async Task<ResultadoSerieMensal> ObterSerieMensalBcbComCacheAsync(
        int codigoSerie,
        string nomeSerie,
        DateTime dataInicial,
        DateTime dataFinal,
        List<string> avisos)
    {
        var chaveCache = $"portifolio_bcb_mensal_{codigoSerie}_{dataInicial:yyyyMM}_{dataFinal:yyyyMM}";
        if (_cache.TryGetValue(chaveCache, out List<RegistroTaxaMensal> emCache) && emCache != null)
        {
            return new ResultadoSerieMensal { Registros = emCache, Disponivel = true };
        }

        try
        {
            var registros = await _bancoCentralService.ObterRegistrosPorPeriodoAsync(codigoSerie, dataInicial, dataFinal);
            var convertidos = new List<RegistroTaxaMensal>();

            foreach (var reg in registros)
            {
                if (DateTime.TryParseExact(reg.Data, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var data))
                {
                    convertidos.Add(new RegistroTaxaMensal
                    {
                        Ano = data.Year,
                        Mes = data.Month,
                        TaxaPercentual = reg.Valor
                    });
                }
            }

            if (convertidos.Count > 0)
            {
                _cache.Set(chaveCache, convertidos, TempoCacheHistorico);
            }

            return new ResultadoSerieMensal { Registros = convertidos, Disponivel = true };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao consultar série mensal {CodigoSerie} ({NomeSerie}) no Banco Central.", codigoSerie, nomeSerie);
            AdicionarAvisoUnico(avisos, $"Série {nomeSerie} do Banco Central indisponível no momento. Títulos vinculados exibem o valor aplicado salvo.");
            return new ResultadoSerieMensal { Registros = new List<RegistroTaxaMensal>(), Disponivel = false };
        }
    }

    private static decimal CalcularSaldoRendaFixaNoDia(
        AplicacaoRendaFixa aplicacao,
        DateTime dataReferencia,
        SeriesBancoCentralCarregadas seriesBcb,
        out bool indiceDisponivel)
    {
        switch (aplicacao.TipoIndexador)
        {
            case TipoIndexadorRendaFixa.Prefixado:
                indiceDisponivel = true;
                return CalculadoraRendaFixa.CalcularSaldoNaData(aplicacao, dataReferencia, null, null);

            case TipoIndexadorRendaFixa.PercentualCdi:
                indiceDisponivel = seriesBcb.CdiDisponivel;
                if (!indiceDisponivel)
                    return aplicacao.ValorAplicado;
                return CalculadoraRendaFixa.CalcularSaldoNaData(aplicacao, dataReferencia, seriesBcb.CdiDiario, null);

            case TipoIndexadorRendaFixa.PercentualSelic:
                indiceDisponivel = seriesBcb.SelicDisponivel;
                if (!indiceDisponivel)
                    return aplicacao.ValorAplicado;
                return CalculadoraRendaFixa.CalcularSaldoNaData(aplicacao, dataReferencia, seriesBcb.SelicDiaria, null);

            case TipoIndexadorRendaFixa.IpcaMaisTaxa:
                indiceDisponivel = seriesBcb.IpcaDisponivel;
                if (!indiceDisponivel)
                    return aplicacao.ValorAplicado;
                return CalculadoraRendaFixa.CalcularSaldoNaData(aplicacao, dataReferencia, null, seriesBcb.IpcaMensal);

            default:
                indiceDisponivel = false;
                return aplicacao.ValorAplicado;
        }
    }

    // =========================================================================
    // Auxiliares de desempenho, conversões e mapeamentos
    // =========================================================================

    private static string NormalizarPeriodo(string periodo)
    {
        if (string.IsNullOrWhiteSpace(periodo))
            return "DesdeInicio";

        var limpo = periodo.Trim().ToUpperInvariant();

        switch (limpo)
        {
            case "DESDEINICIO":
            case "DESDE O INICIO":
            case "DESDE O INÍCIO":
                return "DesdeInicio";
            case "1M":
                return "1M";
            case "3M":
                return "3M";
            case "6M":
                return "6M";
            case "12M":
                return "12M";
            default:
                throw new ArgumentException("Período inválido. Use: DesdeInicio, 1M, 3M, 6M ou 12M.");
        }
    }

    private static string ObterRangeBrapi(string periodoNormalizado)
    {
        switch (periodoNormalizado)
        {
            case "1M":
                return "1mo";
            case "3M":
                return "3mo";
            case "6M":
                return "6mo";
            case "12M":
                return "1y";
            default:
                return "max";
        }
    }

    private static DateTime ObterMenorDataDaCarteira(
        List<TransacaoRendaVariavel> transacoesRv,
        List<AplicacaoRendaFixa> aplicacoesRf,
        DateTime hoje)
    {
        DateTime menor = hoje;

        foreach (var t in transacoesRv)
        {
            if (t.DataOperacao.Date < menor)
                menor = t.DataOperacao.Date;
        }

        foreach (var rf in aplicacoesRf)
        {
            if (rf.DataAplicacao.Date < menor)
                menor = rf.DataAplicacao.Date;
        }

        return menor;
    }

    private static DateTime CalcularDataInicioJanela(string periodoNormalizado, DateTime hoje, DateTime menorDataCarteira)
    {
        DateTime inicio;

        switch (periodoNormalizado)
        {
            case "1M":
                inicio = hoje.AddDays(-30);
                break;
            case "3M":
                inicio = hoje.AddDays(-90);
                break;
            case "6M":
                inicio = hoje.AddDays(-180);
                break;
            case "12M":
                inicio = hoje.AddDays(-365);
                break;
            default:
                inicio = menorDataCarteira;
                break;
        }

        if (inicio < menorDataCarteira)
            return menorDataCarteira;

        return inicio;
    }

    private static List<DateTime> GerarDatasUteisDaJanela(DateTime inicio, DateTime fim)
    {
        var datas = new List<DateTime>();
        var atual = inicio.Date;
        var limite = fim.Date;

        while (atual <= limite)
        {
            if (atual.DayOfWeek != DayOfWeek.Saturday && atual.DayOfWeek != DayOfWeek.Sunday)
                datas.Add(atual);

            atual = atual.AddDays(1);
        }

        // Se o período caiu inteiro num fim de semana, inclui a data final para não retornar série vazia.
        if (datas.Count == 0)
            datas.Add(limite);

        return datas;
    }

    private static Dictionary<string, List<TransacaoRendaVariavel>> AgruparTransacoesPorTicker(List<TransacaoRendaVariavel> transacoes)
    {
        var mapa = new Dictionary<string, List<TransacaoRendaVariavel>>(StringComparer.OrdinalIgnoreCase);

        foreach (var transacao in transacoes)
        {
            if (!mapa.ContainsKey(transacao.Ticker))
                mapa[transacao.Ticker] = new List<TransacaoRendaVariavel>();

            mapa[transacao.Ticker].Add(transacao);
        }

        return mapa;
    }

    private static decimal ObterPrecoNoDia(
        List<PrecoHistoricoDia> historicoTicker,
        List<TransacaoRendaVariavel> transacoesTicker,
        DateTime dataAlvo)
    {
        decimal? ultimoFechamento = null;

        if (historicoTicker != null)
        {
            foreach (var ponto in historicoTicker)
            {
                if (ponto.Data <= dataAlvo)
                    ultimoFechamento = ponto.PrecoFechamento;
                else
                    break;
            }
        }

        if (ultimoFechamento.HasValue && ultimoFechamento.Value > 0m)
            return ultimoFechamento.Value;

        // Fallback: usa o preço da última transação do ticker até aquela data.
        decimal precoReferencia = 0m;
        foreach (var transacao in transacoesTicker)
        {
            if (transacao.DataOperacao.Date <= dataAlvo)
                precoReferencia = transacao.PrecoUnitario;
        }

        return precoReferencia;
    }

    private static decimal CalcularFluxoLiquidoNoIntervalo(
        List<TransacaoRendaVariavel> transacoesRv,
        List<AplicacaoRendaFixa> aplicacoesRf,
        DateTime dataAnteriorExclusiva,
        DateTime dataAtualInclusiva,
        SeriesBancoCentralCarregadas seriesBcb)
    {
        decimal fluxo = 0m;

        foreach (var t in transacoesRv)
        {
            var dataOp = t.DataOperacao.Date;
            if (dataOp <= dataAnteriorExclusiva || dataOp > dataAtualInclusiva)
                continue;

            var valorOperacao = t.Quantidade * t.PrecoUnitario;
            if (t.TipoOperacao == TipoOperacao.Compra)
                fluxo += valorOperacao;
            else
                fluxo -= valorOperacao;
        }

        foreach (var rf in aplicacoesRf)
        {
            var dataAp = rf.DataAplicacao.Date;
            if (dataAp > dataAnteriorExclusiva && dataAp <= dataAtualInclusiva)
                fluxo += rf.ValorAplicado;

            if (rf.DataResgate.HasValue)
            {
                var dataResg = rf.DataResgate.Value.Date;
                if (dataResg > dataAnteriorExclusiva && dataResg <= dataAtualInclusiva)
                {
                    // Se ValorResgatado não foi informado, usa o saldo calculado até a data do resgate
                    // para não gerar queda falsa no desempenho da carteira.
                    var valorResgate = rf.ValorResgatado ?? CalcularSaldoRendaFixaNoDia(rf, dataResg, seriesBcb, out _);
                    fluxo -= valorResgate;
                }
            }
        }

        return fluxo;
    }

    private static void ValidarDadosBasicosTransacao(string tickerLimpo, TransacaoRendaVariavelRequest request, DateTime hojeBrasilia)
    {
        if (tickerLimpo.Length > 12)
            throw new ArgumentException("Ticker deve ter no máximo 12 caracteres.");

        if (request.DataOperacao == default || request.DataOperacao.Date > hojeBrasilia.Date)
            throw new ArgumentException("Data da operação é inválida ou está no futuro.");

        if (request.Quantidade <= 0m)
            throw new ArgumentException("Quantidade deve ser maior que zero.");

        if (request.PrecoUnitario <= 0m)
            throw new ArgumentException("Preço unitário deve ser maior que zero.");
    }

    private static CategoriaAtivo ConverterCategoriaRendaVariavel(string categoria)
    {
        if (string.IsNullOrWhiteSpace(categoria))
            throw new ArgumentException("Categoria é obrigatória. Use: Acao, Fii ou Etf.");

        switch (categoria.Trim().ToUpperInvariant())
        {
            case "ACAO":
            case "AÇÃO":
            case "ACOES":
            case "AÇÕES":
            case "BDR":
            case "BDRS":
                return CategoriaAtivo.Acao;
            case "FII":
            case "FIIS":
                return CategoriaAtivo.Fii;
            case "ETF":
            case "ETFS":
                return CategoriaAtivo.Etf;
            default:
                throw new ArgumentException("Categoria inválida para Renda Variável. Use: Acao, Fii ou Etf.");
        }
    }

    private static CategoriaAtivo ConverterCategoriaFiltro(string categoria)
    {
        switch (categoria.Trim().ToUpperInvariant())
        {
            case "ACAO":
            case "AÇÃO":
            case "ACOES":
            case "AÇÕES":
                return CategoriaAtivo.Acao;
            case "FII":
            case "FIIS":
                return CategoriaAtivo.Fii;
            case "ETF":
            case "ETFS":
                return CategoriaAtivo.Etf;
            case "RENDAFIXA":
            case "RENDA FIXA":
                return CategoriaAtivo.RendaFixa;
            default:
                throw new ArgumentException("Categoria inválida. Use: Acoes, Fiis, Etfs ou RendaFixa.");
        }
    }

    private static TipoOperacao ConverterTipoOperacao(string tipoOperacao)
    {
        if (string.IsNullOrWhiteSpace(tipoOperacao))
            throw new ArgumentException("Tipo de operação é obrigatório. Use: Compra ou Venda.");

        switch (tipoOperacao.Trim().ToUpperInvariant())
        {
            case "COMPRA":
                return TipoOperacao.Compra;
            case "VENDA":
                return TipoOperacao.Venda;
            default:
                throw new ArgumentException("Tipo de operação inválido. Use: Compra ou Venda.");
        }
    }

    private static TipoAplicacaoRendaFixa ConverterTipoAplicacaoRendaFixa(string tipoAplicacao)
    {
        if (string.IsNullOrWhiteSpace(tipoAplicacao))
            throw new ArgumentException("Tipo de aplicação é obrigatório. Use: Cdb, TesouroDireto, Lci, Lca ou Outro.");

        switch (tipoAplicacao.Trim().ToUpperInvariant())
        {
            case "CDB":
                return TipoAplicacaoRendaFixa.Cdb;
            case "TESOURODIRETO":
            case "TESOURO DIRETO":
            case "TESOURO":
                return TipoAplicacaoRendaFixa.TesouroDireto;
            case "LCI":
                return TipoAplicacaoRendaFixa.Lci;
            case "LCA":
                return TipoAplicacaoRendaFixa.Lca;
            case "OUTRO":
                return TipoAplicacaoRendaFixa.Outro;
            default:
                throw new ArgumentException("Tipo de aplicação inválido. Use: Cdb, TesouroDireto, Lci, Lca ou Outro.");
        }
    }

    private static TipoIndexadorRendaFixa ConverterTipoIndexadorRendaFixa(string tipoIndexador)
    {
        if (string.IsNullOrWhiteSpace(tipoIndexador))
            throw new ArgumentException("Tipo de indexador é obrigatório. Use: Prefixado, PercentualCdi, PercentualSelic ou IpcaMaisTaxa.");

        switch (tipoIndexador.Trim().ToUpperInvariant())
        {
            case "PREFIXADO":
                return TipoIndexadorRendaFixa.Prefixado;
            case "PERCENTUALCDI":
            case "CDI":
                return TipoIndexadorRendaFixa.PercentualCdi;
            case "PERCENTUALSELIC":
            case "SELIC":
                return TipoIndexadorRendaFixa.PercentualSelic;
            case "IPCAMAISTAXA":
            case "IPCA":
                return TipoIndexadorRendaFixa.IpcaMaisTaxa;
            default:
                throw new ArgumentException("Tipo de indexador inválido. Use: Prefixado, PercentualCdi, PercentualSelic ou IpcaMaisTaxa.");
        }
    }

    private static string ObterCodigoGrupo(CategoriaAtivo categoria)
    {
        switch (categoria)
        {
            case CategoriaAtivo.Acao:
                return "Acoes";
            case CategoriaAtivo.Fii:
                return "Fiis";
            case CategoriaAtivo.Etf:
                return "Etfs";
            case CategoriaAtivo.RendaFixa:
                return "RendaFixa";
            default:
                return categoria.ToString();
        }
    }

    private static string ObterTituloGrupo(CategoriaAtivo categoria)
    {
        switch (categoria)
        {
            case CategoriaAtivo.Acao:
                return "Ações";
            case CategoriaAtivo.Fii:
                return "FIIs";
            case CategoriaAtivo.Etf:
                return "ETFs";
            case CategoriaAtivo.RendaFixa:
                return "Renda Fixa";
            default:
                return categoria.ToString();
        }
    }

    private static TransacaoRendaVariavelResponse MapearTransacaoResponse(TransacaoRendaVariavel entidade, int id)
    {
        return new TransacaoRendaVariavelResponse
        {
            Id = id,
            Ticker = entidade.Ticker,
            NomeAtivo = entidade.NomeAtivo,
            Categoria = ObterCodigoGrupo(entidade.Categoria),
            TipoOperacao = entidade.TipoOperacao.ToString(),
            DataOperacao = entidade.DataOperacao.Date,
            Quantidade = entidade.Quantidade,
            PrecoUnitario = entidade.PrecoUnitario,
            ValorTotal = decimal.Round(entidade.Quantidade * entidade.PrecoUnitario, 2),
            DataCriacao = entidade.DataCriacao
        };
    }

    private static AplicacaoRendaFixaResponse MapearRendaFixaResponse(AplicacaoRendaFixa entidade, int id)
    {
        return new AplicacaoRendaFixaResponse
        {
            Id = id,
            NomeTitulo = entidade.NomeTitulo,
            TipoAplicacao = entidade.TipoAplicacao.ToString(),
            TipoIndexador = entidade.TipoIndexador.ToString(),
            TaxaContratada = entidade.TaxaContratada,
            ValorAplicado = entidade.ValorAplicado,
            DataAplicacao = entidade.DataAplicacao.Date,
            DataVencimento = entidade.DataVencimento?.Date,
            DataResgate = entidade.DataResgate?.Date,
            ValorResgatado = entidade.ValorResgatado,
            Ativa = entidade.EstaAberta(),
            DataCriacao = entidade.DataCriacao
        };
    }

    private static List<TransacaoRendaVariavel> SubstituirNaLista(
        List<TransacaoRendaVariavel> original,
        int idSubstituir,
        TransacaoRendaVariavel atualizada)
    {
        var novaLista = new List<TransacaoRendaVariavel>();
        foreach (var item in original)
        {
            novaLista.Add(item.Id == idSubstituir ? atualizada : item);
        }
        return novaLista;
    }

    private static List<TransacaoRendaVariavel> RemoverDaLista(List<TransacaoRendaVariavel> original, int idRemover)
    {
        var novaLista = new List<TransacaoRendaVariavel>();
        foreach (var item in original)
        {
            if (item.Id != idRemover)
                novaLista.Add(item);
        }
        return novaLista;
    }

    private static string ExtrairNomeAtivo(BrapiQuoteItemResponse cotacao, string tickerFallback)
    {
        string nome;

        if (!string.IsNullOrWhiteSpace(cotacao.ShortName))
            nome = cotacao.ShortName.Trim();
        else if (!string.IsNullOrWhiteSpace(cotacao.LongName))
            nome = cotacao.LongName.Trim();
        else
            nome = tickerFallback;

        // Garante aderência ao limite NVARCHAR(120) da entidade e da coluna no SQL Server.
        if (nome.Length > 120)
            return nome.Substring(0, 120);

        return nome;
    }

    private static DateTime MenorData(DateTime? atual, DateTime candidata)
    {
        if (!atual.HasValue || candidata < atual.Value)
            return candidata;

        return atual.Value;
    }

    private static void AdicionarAvisoUnico(List<string> avisos, string mensagem)
    {
        if (!avisos.Contains(mensagem))
            avisos.Add(mensagem);
    }

    private static void ValidarUsuarioId(int usuarioId)
    {
        if (usuarioId <= 0)
            throw new UnauthorizedAccessException("Usuário autenticado inválido.");
    }

    private DateTime ObterHojeBrasilia()
    {
        var utc = _timeProvider.GetUtcNow();
        var fuso = ObterFusoBrasilia();
        return TimeZoneInfo.ConvertTime(utc, fuso).Date;
    }

    private static TimeZoneInfo ObterFusoBrasilia()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        }
    }

    // =========================================================================
    // Tipos internos auxiliares
    // =========================================================================

    private class CarteiraConsolidada
    {
        public bool CarteiraVazia { get; set; }
        public List<ItemConsolidado> Itens { get; set; } = new();
        public List<string> Avisos { get; set; } = new();
    }

    private class ItemConsolidado
    {
        public string Identificador { get; set; }
        public string Nome { get; set; }
        public CategoriaAtivo Categoria { get; set; }
        public decimal Quantidade { get; set; }
        public decimal PrecoMedio { get; set; }
        public decimal ValorInvestido { get; set; }
        public decimal? CotacaoAtual { get; set; }
        public decimal SaldoAtual { get; set; }
        public bool CotacaoDisponivel { get; set; }
        public string AvisoItem { get; set; }
    }

    private class PrecoHistoricoDia
    {
        public DateTime Data { get; set; }
        public decimal PrecoFechamento { get; set; }
    }

    private class SeriesBancoCentralCarregadas
    {
        public bool CdiDisponivel { get; set; } = true;
        public bool SelicDisponivel { get; set; } = true;
        public bool IpcaDisponivel { get; set; } = true;
        public List<RegistroTaxaDiaria> CdiDiario { get; set; } = new();
        public List<RegistroTaxaDiaria> SelicDiaria { get; set; } = new();
        public List<RegistroTaxaMensal> IpcaMensal { get; set; } = new();
    }

    private class ResultadoSerieDiaria
    {
        public List<RegistroTaxaDiaria> Registros { get; set; } = new();
        public bool Disponivel { get; set; }
    }

    private class ResultadoSerieMensal
    {
        public List<RegistroTaxaMensal> Registros { get; set; } = new();
        public bool Disponivel { get; set; }
    }
}
