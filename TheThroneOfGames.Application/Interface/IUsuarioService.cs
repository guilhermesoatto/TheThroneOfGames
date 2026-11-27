using TheThroneOfGames.Domain.Entities;

namespace TheThroneOfGames.Application.Interface
{
    public interface IUsuarioService
    {
        // O cadastro público sempre cria o perfil User (regra R1).
        Task<string> PreRegisterUserAsync(string email, string name, string password);
        Task ActivateUserAsync(string activationToken);

        // Admin management methods
        Task<IEnumerable<Usuario>> GetAllUsersAsync();
        Task UpdateUserRoleAsync(Guid userId, string newRole);
        Task DisableUserAsync(Guid userId);
        Task EnableUserAsync(Guid userId);
        Task<Usuario> GetUserByIdAsync(Guid userId);

        // Atualização do próprio perfil pelo usuário autenticado.
        Task UpdateUserProfileAsync(Guid userId, string newName, string newEmail);
    }
}
