using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Domain.Identidade;

// Nenhum evento leva nome, e-mail, senha ou token: eles vão para o log.

public sealed record AdministradorInicialCriadoEvent(Guid UsuarioId, DateTimeOffset Quando)
    : DomainEvent("AdministradorInicialCriado", nameof(Usuario), UsuarioId, Quando);

public sealed record UsuarioPreCadastradoEvent(Guid UsuarioId, DateTimeOffset Quando)
    : DomainEvent("UsuarioPreCadastrado", nameof(Usuario), UsuarioId, Quando);

public sealed record UsuarioCadastradoPeloAdminEvent(Guid UsuarioId, PerfilDeAcesso Perfil, DateTimeOffset Quando)
    : DomainEvent("UsuarioCadastradoPeloAdmin", nameof(Usuario), UsuarioId, Quando,
        new Dictionary<string, object> { ["perfil"] = Perfil.NomeDoPapel() });

public sealed record UsuarioAtivadoEvent(Guid UsuarioId, DateTimeOffset Quando)
    : DomainEvent("UsuarioAtivado", nameof(Usuario), UsuarioId, Quando);

public sealed record AcessoConcedidoEvent(Guid UsuarioId, DateTimeOffset Quando)
    : DomainEvent("AcessoConcedido", nameof(Usuario), UsuarioId, Quando);

public sealed record PerfilAtualizadoEvent(Guid UsuarioId, DateTimeOffset Quando)
    : DomainEvent("PerfilAtualizado", nameof(Usuario), UsuarioId, Quando);

public sealed record PerfilDeAcessoAlteradoEvent(Guid UsuarioId, PerfilDeAcesso Perfil, DateTimeOffset Quando)
    : DomainEvent("PerfilDeAcessoAlterado", nameof(Usuario), UsuarioId, Quando,
        new Dictionary<string, object> { ["perfil"] = Perfil.NomeDoPapel() });

public sealed record UsuarioDesativadoEvent(Guid UsuarioId, DateTimeOffset Quando)
    : DomainEvent("UsuarioDesativado", nameof(Usuario), UsuarioId, Quando);

public sealed record UsuarioReativadoEvent(Guid UsuarioId, DateTimeOffset Quando)
    : DomainEvent("UsuarioReativado", nameof(Usuario), UsuarioId, Quando);
