namespace TheThroneOfGames.Domain.Identidade;

public enum PerfilDeAcesso
{
    Usuario,
    Administrador
}

public enum SituacaoDaConta
{
    Pendente,
    Ativa,
    Desativada
}

/// <summary>Nome de cada perfil como é gravado no banco e levado no JWT.</summary>
public static class PerfisDeAcesso
{
    public const string PapelUsuario = "User";
    public const string PapelAdministrador = "Admin";

    public static string NomeDoPapel(this PerfilDeAcesso perfil) =>
        perfil == PerfilDeAcesso.Administrador ? PapelAdministrador : PapelUsuario;

    public static bool TentarLer(string? papel, out PerfilDeAcesso perfil)
    {
        perfil = papel == PapelAdministrador ? PerfilDeAcesso.Administrador : PerfilDeAcesso.Usuario;
        return papel is PapelAdministrador or PapelUsuario;
    }

    /// <summary>Lê o valor gravado. Qualquer valor desconhecido fica com o menor privilégio.</summary>
    public static PerfilDeAcesso Restaurar(string valor) =>
        valor == PapelAdministrador ? PerfilDeAcesso.Administrador : PerfilDeAcesso.Usuario;
}
