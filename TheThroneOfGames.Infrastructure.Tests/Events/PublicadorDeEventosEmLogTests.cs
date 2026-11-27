using Microsoft.Extensions.Logging;
using TheThroneOfGames.Application.Abstractions;
using TheThroneOfGames.Domain.Catalogo;
using TheThroneOfGames.Infrastructure.Events;

namespace TheThroneOfGames.Infrastructure.Tests.Events;

[TestClass]
public class PublicadorDeEventosEmLogTests
{
    [TestMethod]
    public async Task Publicar_DeveRegistrarOEventoComOCorrelationIdDaRequisicao()
    {
        var logger = new LoggerEmMemoria();
        var publicador = new PublicadorDeEventosEmLog(logger, new CorrelacaoFixa("corr-123"));
        var jogoId = Guid.NewGuid();

        await publicador.PublicarAsync([new JogoCadastradoEvent(jogoId, DateTimeOffset.UtcNow)]);

        var linha = logger.Mensagens.Single();
        StringAssert.Contains(linha, "JogoCadastrado");
        StringAssert.Contains(linha, "corr-123");
        StringAssert.Contains(linha, jogoId.ToString());
    }

    private sealed record CorrelacaoFixa(string CorrelationId) : IContextoDeCorrelacao;

    private sealed class LoggerEmMemoria : ILogger<PublicadorDeEventosEmLog>
    {
        public List<string> Mensagens { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Mensagens.Add(formatter(state, exception));
    }
}
