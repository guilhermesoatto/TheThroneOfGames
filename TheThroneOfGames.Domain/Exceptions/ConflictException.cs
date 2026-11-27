namespace TheThroneOfGames.Domain.Exceptions
{
    /// <summary>A operação conflita com o estado atual (ex.: e-mail já cadastrado).</summary>
    public class ConflictException : Exception
    {
        public ConflictException(string message) : base(message) { }

        public ConflictException(string message, Exception innerException) : base(message, innerException) { }
    }
}
