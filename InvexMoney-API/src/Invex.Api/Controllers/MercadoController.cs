using Invex.Application.Dtos.Response;
using Invex.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Invex.Api.Controllers;

[ApiController]
[Route("[controller]")]
[Authorize]
public class MercadoController : ControllerBase
{
    private readonly IMercadoApplication _mercadoApplication;

    public MercadoController(IMercadoApplication mercadoApplication)
    {
        _mercadoApplication = mercadoApplication;
    }

    [HttpGet("Indicadores")]
    public async Task<ActionResult<IndicadoresMercadoResponse>> ObterIndicadores()
    {
        var resposta = await _mercadoApplication.ObterIndicadoresAsync();
        return Ok(resposta);
    }

    [HttpGet("Destaques")]
    public async Task<ActionResult<MercadoDestaquesResponse>> ObterDestaques()
    {
        var resposta = await _mercadoApplication.ObterDestaquesAsync();
        return Ok(resposta);
    }

    [HttpGet("Buscar")]
    public async Task<ActionResult<List<AtivoResponse>>> BuscarAtivos([FromQuery] string? termo)
    {
        var resposta = await _mercadoApplication.BuscarAtivosAsync(termo ?? string.Empty);
        return Ok(resposta);
    }
}
