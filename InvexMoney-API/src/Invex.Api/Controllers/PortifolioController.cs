using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Invex.Application.Dtos.Request;
using Invex.Application.Dtos.Response;
using Invex.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Invex.Api.Controllers;

[ApiController]
[Route("[controller]")]
[Authorize]
public class PortifolioController : ControllerBase
{
    private readonly IPortifolioApplication _portifolioApplication;

    public PortifolioController(IPortifolioApplication portifolioApplication)
    {
        _portifolioApplication = portifolioApplication;
    }

    // =========================================================================
    // Consultas da tela de Portfólio
    // =========================================================================

    [HttpGet("Resumo")]
    public async Task<ActionResult<ResumoPortifolioResponse>> ObterResumo()
    {
        if (!TentarObterUsuarioId(out var usuarioId))
            return Unauthorized(new { mensagem = "Usuário autenticado inválido." });

        try
        {
            var resposta = await _portifolioApplication.ObterResumoAsync(usuarioId);
            return Ok(resposta);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
    }

    [HttpGet("Distribuicao")]
    public async Task<ActionResult<DistribuicaoPortifolioResponse>> ObterDistribuicao()
    {
        if (!TentarObterUsuarioId(out var usuarioId))
            return Unauthorized(new { mensagem = "Usuário autenticado inválido." });

        try
        {
            var resposta = await _portifolioApplication.ObterDistribuicaoAsync(usuarioId);
            return Ok(resposta);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
    }

    [HttpGet("Desempenho")]
    public async Task<ActionResult<DesempenhoPortifolioResponse>> ObterDesempenho([FromQuery] string? periodo = null)
    {
        if (!TentarObterUsuarioId(out var usuarioId))
            return Unauthorized(new { mensagem = "Usuário autenticado inválido." });

        try
        {
            var resposta = await _portifolioApplication.ObterDesempenhoAsync(usuarioId, periodo ?? string.Empty);
            return Ok(resposta);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
    }

    [HttpGet("MeusAtivos")]
    public async Task<ActionResult<MeusAtivosPortifolioResponse>> ObterMeusAtivos(
        [FromQuery] bool verTodos = false,
        [FromQuery] string? categoria = null)
    {
        if (!TentarObterUsuarioId(out var usuarioId))
            return Unauthorized(new { mensagem = "Usuário autenticado inválido." });

        try
        {
            var resposta = await _portifolioApplication.ObterMeusAtivosAsync(usuarioId, verTodos, categoria);
            return Ok(resposta);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
    }

    // =========================================================================
    // Transações de Renda Variável (B3)
    // =========================================================================

    [HttpGet("Transacoes")]
    public async Task<ActionResult<List<TransacaoRendaVariavelResponse>>> ListarTransacoes(
        [FromQuery] string? ticker = null,
        [FromQuery] DateTime? dataInicio = null,
        [FromQuery] DateTime? dataFim = null)
    {
        if (!TentarObterUsuarioId(out var usuarioId))
            return Unauthorized(new { mensagem = "Usuário autenticado inválido." });

        try
        {
            var resposta = await _portifolioApplication.ListarTransacoesAsync(usuarioId, ticker, dataInicio, dataFim);
            return Ok(resposta);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
    }

    [HttpPost("Transacoes")]
    public async Task<ActionResult<TransacaoRendaVariavelResponse>> CadastrarTransacao([FromBody] TransacaoRendaVariavelRequest request)
    {
        if (!TentarObterUsuarioId(out var usuarioId))
            return Unauthorized(new { mensagem = "Usuário autenticado inválido." });

        try
        {
            var criada = await _portifolioApplication.CadastrarTransacaoAsync(usuarioId, request);
            return StatusCode(StatusCodes.Status201Created, criada);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { mensagem = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
    }

    [HttpPut("Transacoes/{id:int}")]
    public async Task<ActionResult<TransacaoRendaVariavelResponse>> AtualizarTransacao(
        int id,
        [FromBody] TransacaoRendaVariavelRequest request)
    {
        if (!TentarObterUsuarioId(out var usuarioId))
            return Unauthorized(new { mensagem = "Usuário autenticado inválido." });

        try
        {
            var atualizada = await _portifolioApplication.AtualizarTransacaoAsync(usuarioId, id, request);
            return Ok(atualizada);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { mensagem = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { mensagem = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
    }

    [HttpDelete("Transacoes/{id:int}")]
    public async Task<IActionResult> ExcluirTransacao(int id)
    {
        if (!TentarObterUsuarioId(out var usuarioId))
            return Unauthorized(new { mensagem = "Usuário autenticado inválido." });

        try
        {
            await _portifolioApplication.ExcluirTransacaoAsync(usuarioId, id);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { mensagem = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
    }

    // =========================================================================
    // Aplicações de Renda Fixa
    // =========================================================================

    [HttpGet("RendaFixa")]
    public async Task<ActionResult<List<AplicacaoRendaFixaResponse>>> ListarAplicacoesRendaFixa()
    {
        if (!TentarObterUsuarioId(out var usuarioId))
            return Unauthorized(new { mensagem = "Usuário autenticado inválido." });

        try
        {
            var resposta = await _portifolioApplication.ListarAplicacoesRendaFixaAsync(usuarioId);
            return Ok(resposta);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
    }

    [HttpPost("RendaFixa")]
    public async Task<ActionResult<AplicacaoRendaFixaResponse>> CadastrarAplicacaoRendaFixa([FromBody] AplicacaoRendaFixaRequest request)
    {
        if (!TentarObterUsuarioId(out var usuarioId))
            return Unauthorized(new { mensagem = "Usuário autenticado inválido." });

        try
        {
            var criada = await _portifolioApplication.CadastrarAplicacaoRendaFixaAsync(usuarioId, request);
            return StatusCode(StatusCodes.Status201Created, criada);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
    }

    [HttpPut("RendaFixa/{id:int}")]
    public async Task<ActionResult<AplicacaoRendaFixaResponse>> AtualizarAplicacaoRendaFixa(
        int id,
        [FromBody] AplicacaoRendaFixaRequest request)
    {
        if (!TentarObterUsuarioId(out var usuarioId))
            return Unauthorized(new { mensagem = "Usuário autenticado inválido." });

        try
        {
            var atualizada = await _portifolioApplication.AtualizarAplicacaoRendaFixaAsync(usuarioId, id, request);
            return Ok(atualizada);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { mensagem = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
    }

    [HttpDelete("RendaFixa/{id:int}")]
    public async Task<IActionResult> ExcluirAplicacaoRendaFixa(int id)
    {
        if (!TentarObterUsuarioId(out var usuarioId))
            return Unauthorized(new { mensagem = "Usuário autenticado inválido." });

        try
        {
            await _portifolioApplication.ExcluirAplicacaoRendaFixaAsync(usuarioId, id);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensagem = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { mensagem = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { mensagem = ex.Message });
        }
    }

    private bool TentarObterUsuarioId(out int usuarioId)
    {
        usuarioId = 0;

        // Program.cs configura MapInboundClaims = false, então o ID permanece na claim "sub".
        var claimSub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        return int.TryParse(claimSub, out usuarioId) && usuarioId > 0;
    }
}
