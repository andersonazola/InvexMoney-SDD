using Invex.Application.Tests.Helpers;
using Invex.Domain.Entidades;
using Invex.Services.Dtos.Response;
using Invex.Services.Interfaces;
using Moq;
using Xunit;

namespace Invex.Application.Tests;

public class RelatorioApplicationTests
{
    private readonly Mock<IRelatorioReposirory> _repositorioMock = new();
    private readonly Mock<IBrapiService> _brapiMock = new();
    private readonly Mock<IAIService> _iaMock = new();

    [Fact]
    public async Task GerarRelatorio_DeveReaproveitarUltimoRelatorioSemChamarIa_QuandoGeradoHaMenosDe5Minutos()
    {
        // Arrange
        var agora = new DateTimeOffset(2026, 12, 12, 19, 20, 0, TimeSpan.Zero);
        var ultimoSalvo = new Relatorio
        {
            DataReferencia = agora.UtcDateTime.Date,
            GeradoEm = agora.UtcDateTime.AddMinutes(-3),
            Conteudo = "Análise recente do mercado."
        };
        _repositorioMock.Setup(r => r.ObterUltimoRelatorio()).ReturnsAsync(ultimoSalvo);

        var sut = new RelatorioApplication(_repositorioMock.Object, _brapiMock.Object, _iaMock.Object, new TempoFixoProvider(agora));

        // Act
        var resultado = await sut.GerarRelatorio();

        // Assert
        Assert.True(resultado.Reaproveitado);
        Assert.Equal("Análise recente do mercado.", resultado.Conteudo);
        _iaMock.Verify(i => i.GetAiResponse(It.IsAny<string>()), Times.Never);
        _repositorioMock.Verify(r => r.SalvarRelatorio(It.IsAny<Relatorio>()), Times.Never);
    }

    [Fact]
    public async Task GerarRelatorio_DeveGerarESalvarNovoRelatorio_QuandoUltimoRelatorioTiverMaisDe5Minutos()
    {
        // Arrange
        var agora = new DateTimeOffset(2026, 12, 12, 19, 20, 0, TimeSpan.Zero);
        var ultimoAntigo = new Relatorio
        {
            DataReferencia = agora.UtcDateTime.Date,
            GeradoEm = agora.UtcDateTime.AddMinutes(-10),
            Conteudo = "Análise antiga."
        };
        _repositorioMock.Setup(r => r.ObterUltimoRelatorio()).ReturnsAsync(ultimoAntigo);
        _brapiMock.Setup(b => b.ObterAtivosAsync(100)).ReturnsAsync(new List<TickerResponse>
        {
            new() { Symbol = "PETR4", Name = "Petrobras" }
        });
        _iaMock.Setup(i => i.GetAiResponse(It.IsAny<string>())).ReturnsAsync("Nova análise gerada pela IA.");

        var sut = new RelatorioApplication(_repositorioMock.Object, _brapiMock.Object, _iaMock.Object, new TempoFixoProvider(agora));

        // Act
        var resultado = await sut.GerarRelatorio();

        // Assert
        Assert.False(resultado.Reaproveitado);
        Assert.Equal("Nova análise gerada pela IA.", resultado.Conteudo);
        _iaMock.Verify(i => i.GetAiResponse(It.IsAny<string>()), Times.Once);
        _repositorioMock.Verify(r => r.SalvarRelatorio(It.IsAny<Relatorio>()), Times.Once);
    }

    [Fact]
    public async Task ObterUltimoRelatorio_DeveRetornarNull_QuandoNaoExistirRelatorioSalvo()
    {
        // Arrange
        _repositorioMock.Setup(r => r.ObterUltimoRelatorio()).ReturnsAsync((Relatorio?)null);
        var agora = new DateTimeOffset(2026, 12, 12, 19, 20, 0, TimeSpan.Zero);
        var sut = new RelatorioApplication(_repositorioMock.Object, _brapiMock.Object, _iaMock.Object, new TempoFixoProvider(agora));

        // Act
        var resultado = await sut.ObterUltimoRelatorio();

        // Assert
        Assert.Null(resultado);
    }
}
