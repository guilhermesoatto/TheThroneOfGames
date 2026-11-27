using TheThroneOfGames.Application.Abstractions;
using TheThroneOfGames.Domain.Identidade;

namespace TheThroneOfGames.Application.Identidade;

public enum AdminSeedResult
{
    NotConfigured,
    Created,
    AlreadyExists,
    EmailBelongsToRegularUser
}

/// <summary>
/// Cria o primeiro administrador a partir da configuração (R1). Além deste seed, só um Admin
/// autenticado consegue promover alguém.
/// </summary>
public class AdminSeeder(
    IUsuarioRepository usuarios,
    ISenhaHasher hasher,
    IPublicadorDeEventos eventos,
    TimeProvider relogio)
{
    private const string NomePadrao = "Administrador";

    public async Task<AdminSeedResult> SeedAsync(string? nome, string? email, string? senha,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
            return AdminSeedResult.NotConfigured;

        // Configuração inválida é erro de implantação: impede o startup.
        var emailValido = Email.Criar(email);
        if (emailValido.IsFailure)
            throw new InvalidOperationException($"Seed:Admin:Email inválido. {emailValido.Error.Message}");

        var existente = await usuarios.ObterPorEmailAsync(emailValido.Value, ct);
        if (existente is not null)
        {
            // Uma conta comum que já usa o e-mail nunca é promovida automaticamente:
            // quem a cadastrou pode não ser o dono do e-mail configurado.
            return existente.Perfil == PerfilDeAcesso.Administrador
                ? AdminSeedResult.AlreadyExists
                : AdminSeedResult.EmailBelongsToRegularUser;
        }

        var senhaValida = Senha.Criar(senha);
        if (senhaValida.IsFailure)
            throw new InvalidOperationException($"Seed:Admin:Password inválida. {senhaValida.Error.Message}");

        var criado = Usuario.CriarAdministradorInicial(
            string.IsNullOrWhiteSpace(nome) ? NomePadrao : nome,
            emailValido.Value, hasher.Gerar(senhaValida.Value), relogio.GetUtcNow());
        if (criado.IsFailure)
            throw new InvalidOperationException($"Seed:Admin inválido. {criado.Error.Message}");

        await usuarios.AdicionarAsync(criado.Value, ct);
        await eventos.PublicarEventosDeAsync(criado.Value, ct);
        return AdminSeedResult.Created;
    }
}
