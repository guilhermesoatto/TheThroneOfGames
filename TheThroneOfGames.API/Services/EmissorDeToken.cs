using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TheThroneOfGames.Domain.Identidade;

namespace TheThroneOfGames.API.Services;

/// <summary>
/// Emite o JWT de quem já foi autenticado pela aplicação. O token vale por duas horas, mesmo que
/// a conta mude nesse intervalo (R12).
/// </summary>
public class EmissorDeToken(IConfiguration configuration, TimeProvider relogio)
{
    private static readonly TimeSpan Validade = TimeSpan.FromHours(2);

    public string Emitir(Usuario usuario)
    {
        var jwt = configuration.GetSection("Jwt");
        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            jwt["Key"] ?? throw new InvalidOperationException("JWT 'Key' is not configured.")));
        var papel = usuario.Perfil.NomeDoPapel();

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(ClaimTypes.Email, usuario.Email.Valor),
            new(ClaimTypes.Role, papel),
            new("email", usuario.Email.Valor),
            new("name", usuario.Nome),
            new("role", papel)
        ];

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: relogio.GetUtcNow().Add(Validade).UtcDateTime,
            signingCredentials: new SigningCredentials(chave, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
