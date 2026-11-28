using TheThroneOfGames.Domain.Identidade;

namespace TheThroneOfGames.API.Models.DTO;

// Contrato HTTP. As regras de validação ficam no domínio.

/// <summary>Cadastro público. Não há perfil: a conta é sempre de usuário comum.</summary>
public record PreRegisterRequest(string? Name, string? Email, string? Password);

public record LoginRequest(string? Email, string? Password);

public record ProfileUpdateRequest(string? Name, string? Email);

/// <param name="Role">"Admin" ou "User".</param>
public record UserRoleRequest(string? Role);

/// <summary>Cadastro feito pelo Admin: a conta nasce ativa.</summary>
/// <param name="Name">Nome.</param>
/// <param name="Email">E-mail.</param>
/// <param name="Password">Senha inicial, na mesma política do cadastro público.</param>
/// <param name="Role">"Admin" ou "User".</param>
public record AdminCreateUserRequest(string? Name, string? Email, string? Password, string? Role);

/// <summary>Um usuário, sem a senha. Status: "Pending", "Active" ou "Disabled".</summary>
public record UserResponse(Guid Id, string Name, string Email, string Role, bool IsActive, string Status)
{
    public static UserResponse De(Usuario usuario) => new(
        usuario.Id, usuario.Nome, usuario.Email.Valor, usuario.Perfil.NomeDoPapel(), usuario.Ativo,
        usuario.Situacao switch
        {
            SituacaoDaConta.Pendente => "Pending",
            SituacaoDaConta.Ativa => "Active",
            _ => "Disabled"
        });
}
