using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Catalogo;

public sealed record JogoCadastradoEvent(Guid JogoId, DateTimeOffset Quando)
    : DomainEvent("JogoCadastrado", nameof(Jogo), JogoId, Quando);

public sealed record JogoAtualizadoEvent(Guid JogoId, DateTimeOffset Quando)
    : DomainEvent("JogoAtualizado", nameof(Jogo), JogoId, Quando);

public sealed record JogoIndisponibilizadoEvent(Guid JogoId, DateTimeOffset Quando)
    : DomainEvent("JogoIndisponibilizado", nameof(Jogo), JogoId, Quando);

public sealed record JogoDisponibilizadoEvent(Guid JogoId, DateTimeOffset Quando)
    : DomainEvent("JogoDisponibilizado", nameof(Jogo), JogoId, Quando);

public sealed record PromocaoCriadaEvent(Guid PromocaoId, DateTimeOffset Quando)
    : DomainEvent("PromocaoCriada", nameof(Promocao), PromocaoId, Quando);

public sealed record PromocaoAlteradaEvent(Guid PromocaoId, DateTimeOffset Quando)
    : DomainEvent("PromocaoAlterada", nameof(Promocao), PromocaoId, Quando);

public sealed record PromocaoEncerradaEvent(Guid PromocaoId, DateTimeOffset Quando)
    : DomainEvent("PromocaoEncerrada", nameof(Promocao), PromocaoId, Quando);
