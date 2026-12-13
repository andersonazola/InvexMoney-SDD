namespace Invex.Application.Tests.Helpers;

// Controla o relógio nos testes unitários sem depender da hora real da máquina
public class TempoFixoProvider : TimeProvider
{
    private readonly DateTimeOffset _agoraUtc;

    public TempoFixoProvider(DateTimeOffset agoraUtc)
    {
        _agoraUtc = agoraUtc;
    }

    public override DateTimeOffset GetUtcNow() => _agoraUtc;
}
