using TheThroneOfGames.Application.Abstractions;
using TheThroneOfGames.Domain.Identidade;
using TheThroneOfGames.Domain.Shared;

namespace TheThroneOfGames.Application.Identidade;

/// <summary>Casos de uso de cadastro, acesso e administração de usuários.</summary>
public class UsuarioService(
    IUsuarioRepository usuarios,
    ISenhaHasher hasher,
    IPublicadorDeEventos eventos,
    TimeProvider relogio)
{
    private static readonly ValidationError PerfilInvalido = new("usuario.perfil_invalido",
        $"O perfil deve ser '{PerfisDeAcesso.PapelAdministrador}' ou '{PerfisDeAcesso.PapelUsuario}'.");

    /// <summary>Cadastro público. Devolve o token de ativação.</summary>
    public async Task<Result<string>> PreCadastrarAsync(string? nome, string? email, string? senha,
        CancellationToken ct = default)
    {
        var emailValido = Email.Criar(email);
        if (emailValido.IsFailure) return emailValido.Error;

        var senhaValida = Senha.Criar(senha);
        if (senhaValida.IsFailure) return senhaValida.Error;

        if (await usuarios.ObterPorEmailAsync(emailValido.Value, ct) is not null) return Usuario.EmailEmUso;

        var token = Guid.NewGuid().ToString();
        var criado = Usuario.PreCadastrar(nome, emailValido.Value, hasher.Gerar(senhaValida.Value), token, Agora);
        if (criado.IsFailure) return criado.Error;

        await usuarios.AdicionarAsync(criado.Value, ct);
        await eventos.PublicarEventosDeAsync(criado.Value, ct);
        return token;
    }

    /// <summary>Cadastro pelo painel: a conta nasce ativa, com o perfil escolhido (R13).</summary>
    public async Task<Result<Usuario>> CadastrarPorAdminAsync(string? nome, string? email, string? senha,
        string? papel, CancellationToken ct = default)
    {
        if (!PerfisDeAcesso.TentarLer(papel, out var perfil)) return PerfilInvalido;

        var emailValido = Email.Criar(email);
        if (emailValido.IsFailure) return emailValido.Error;

        var senhaValida = Senha.Criar(senha);
        if (senhaValida.IsFailure) return senhaValida.Error;

        if (await usuarios.ObterPorEmailAsync(emailValido.Value, ct) is not null) return Usuario.EmailEmUso;

        var criado = Usuario.CadastrarPorAdmin(nome, emailValido.Value, hasher.Gerar(senhaValida.Value), perfil, Agora);
        if (criado.IsFailure) return criado.Error;

        await usuarios.AdicionarAsync(criado.Value, ct);
        await eventos.PublicarEventosDeAsync(criado.Value, ct);
        return criado.Value;
    }

    public async Task<Result<Unit>> AtivarAsync(string? token, CancellationToken ct = default)
    {
        // Um token vazio não pode casar com contas que já consumiram o delas.
        if (string.IsNullOrWhiteSpace(token)) return Usuario.TokenInvalido;

        var usuario = await usuarios.ObterPorTokenDeAtivacaoAsync(token, ct);
        if (usuario is null) return Usuario.TokenInvalido;

        return await GravarSeDerCertoAsync(usuario, usuario.Ativar(token, Agora), ct);
    }

    public async Task<Result<Usuario>> AutenticarAsync(string? email, string? senha, CancellationToken ct = default)
    {
        var emailValido = Email.Criar(email);
        if (emailValido.IsFailure) return Usuario.AcessoNegado;

        var usuario = await usuarios.ObterPorEmailAsync(emailValido.Value, ct);
        if (usuario is null) return Usuario.AcessoNegado;

        var acesso = usuario.Autenticar(senha ?? string.Empty, hasher, Agora);
        if (acesso.IsFailure) return acesso.Error;

        await eventos.PublicarEventosDeAsync(usuario, ct);
        return usuario;
    }

    public async Task<Result<Unit>> AtualizarPerfilAsync(Guid usuarioId, string? nome, string? email,
        CancellationToken ct = default)
    {
        var usuario = await usuarios.ObterPorIdAsync(usuarioId, ct);
        if (usuario is null) return Usuario.NaoEncontrado;

        var emailValido = Email.Criar(email);
        if (emailValido.IsFailure) return emailValido.Error;

        var donoDoEmail = await usuarios.ObterPorEmailAsync(emailValido.Value, ct);
        if (donoDoEmail is not null && donoDoEmail.Id != usuario.Id) return Usuario.EmailEmUso;

        return await GravarSeDerCertoAsync(usuario, usuario.AtualizarPerfil(nome, emailValido.Value, Agora), ct);
    }

    public Task<IReadOnlyList<Usuario>> ListarAsync(CancellationToken ct = default) => usuarios.ListarAsync(ct);

    public async Task<Result<Usuario>> ObterAsync(Guid id, CancellationToken ct = default) =>
        await usuarios.ObterPorIdAsync(id, ct) is { } usuario ? usuario : Usuario.NaoEncontrado;

    public async Task<Result<Unit>> AlterarPerfilDeAcessoAsync(Guid solicitanteId, Guid usuarioId, string? papel,
        CancellationToken ct = default)
    {
        if (!PerfisDeAcesso.TentarLer(papel, out var perfil)) return PerfilInvalido;

        var usuario = await usuarios.ObterPorIdAsync(usuarioId, ct);
        if (usuario is null) return Usuario.NaoEncontrado;

        return await GravarSeDerCertoAsync(usuario, usuario.AlterarPerfilDeAcesso(perfil, solicitanteId, Agora), ct);
    }

    public async Task<Result<Unit>> DesativarAsync(Guid solicitanteId, Guid usuarioId, CancellationToken ct = default)
    {
        var usuario = await usuarios.ObterPorIdAsync(usuarioId, ct);
        if (usuario is null) return Usuario.NaoEncontrado;

        return await GravarSeDerCertoAsync(usuario, usuario.Desativar(solicitanteId, Agora), ct);
    }

    public async Task<Result<Unit>> ReativarAsync(Guid usuarioId, CancellationToken ct = default)
    {
        var usuario = await usuarios.ObterPorIdAsync(usuarioId, ct);
        if (usuario is null) return Usuario.NaoEncontrado;

        return await GravarSeDerCertoAsync(usuario, usuario.Reativar(Agora), ct);
    }

    private DateTimeOffset Agora => relogio.GetUtcNow();

    private async Task<Result<Unit>> GravarSeDerCertoAsync(Usuario usuario, Result<Unit> operacao, CancellationToken ct)
    {
        if (operacao.IsFailure) return operacao;

        await usuarios.AtualizarAsync(usuario, ct);
        await eventos.PublicarEventosDeAsync(usuario, ct);
        return operacao;
    }
}
