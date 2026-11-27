using TheThroneOfGames.Domain.Entities;
using TheThroneOfGames.Domain.Interfaces;

namespace TheThroneOfGames.Application;

public enum AdminSeedResult
{
    NotConfigured,
    Created,
    AlreadyExists,
    EmailBelongsToRegularUser
}

/// <summary>
/// Cria o primeiro administrador a partir da configuração (regra R1). Além deste seed,
/// só um Admin autenticado consegue promover alguém.
/// </summary>
public class AdminSeeder(IUsuarioRepository userRepository)
{
    private const string DefaultName = "Administrador";

    public async Task<AdminSeedResult> SeedAsync(string? name, string? email, string? password)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return AdminSeedResult.NotConfigured;

        var existing = await userRepository.GetByEmailAsync(email);
        if (existing != null)
        {
            // Uma conta comum que já usa o e-mail nunca é promovida automaticamente:
            // quem a cadastrou pode não ser o dono do e-mail configurado.
            return existing.Role == Roles.Admin
                ? AdminSeedResult.AlreadyExists
                : AdminSeedResult.EmailBelongsToRegularUser;
        }

        // Senha fraca é erro de configuração e impede o startup.
        var (isStrong, passwordError) = UsuarioService.ValidatePassword(password);
        if (!isStrong)
            throw new ArgumentException($"Seed:Admin:Password inválida. {passwordError}", nameof(password));

        var admin = new Usuario(
            Guid.NewGuid(),
            string.IsNullOrWhiteSpace(name) ? DefaultName : name,
            email,
            UsuarioService.HashPassword(password),
            Roles.Admin,
            isActive: true,
            activeToken: string.Empty);

        await userRepository.AddAsync(admin);
        return AdminSeedResult.Created;
    }
}
