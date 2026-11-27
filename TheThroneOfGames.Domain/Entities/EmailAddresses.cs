namespace TheThroneOfGames.Domain.Entities
{
    /// <summary>
    /// Forma canônica do e-mail (regra R2): é a que se grava e a que se consulta.
    /// </summary>
    public static class EmailAddresses
    {
        public static string Normalize(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();
    }
}
