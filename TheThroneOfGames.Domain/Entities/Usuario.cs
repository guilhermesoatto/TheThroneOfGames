namespace TheThroneOfGames.Domain.Entities
{
    public class Usuario
    {
        public const string DuplicateEmailMessage = "E-mail já cadastrado.";

        // Parameterless constructor required by EF Core for materialization
        protected Usuario() { }

        public Guid Id { get; private set; }
        public string Name { get; private set; } = null!;
        public string Email { get; private set; } = null!;
        public string PasswordHash { get; private set; } = null!;
        public string Role { get; private set; } = null!;
        public bool IsActive { get; private set; }
        /// <summary>Token de ativação de uso único (regra R9). Nulo depois de consumido ou invalidado.</summary>
        public string? ActiveToken { get; private set; }

        public Usuario(string name, string email, string passwordHash, string role, string? activeToken)
        {
            Id = Guid.NewGuid();
            Name = name;
            Email = EmailAddresses.Normalize(email);
            PasswordHash = passwordHash;
            Role = role;
            IsActive = false;
            ActiveToken = activeToken;
        }

        public Usuario(Guid id, string name, string email, string passwordHash, string role, bool isActive, string? activeToken)
        {
            Id = id;
            Name = name;
            Email = EmailAddresses.Normalize(email);
            PasswordHash = passwordHash;
            Role = role;
            IsActive = isActive;
            ActiveToken = activeToken;
        }

        public void Activate()
        {
            IsActive = true;
            ActiveToken = null;
        }

        public void UpdateRole(string newRole)
        {
            if (string.IsNullOrWhiteSpace(newRole))
                throw new ArgumentException("Role cannot be empty", nameof(newRole));
            Role = newRole;
        }

        public void ChangeRole(string newRole)
        {
            if (string.IsNullOrWhiteSpace(newRole))
                throw new ArgumentException("Role cannot be empty", nameof(newRole));
            Role = newRole;
        }

        public void UpdateProfile(string newName, string newEmail)
        {
            if (string.IsNullOrWhiteSpace(newName))
                throw new ArgumentException("Name is required", nameof(newName));

            if (string.IsNullOrWhiteSpace(newEmail))
                throw new ArgumentException("Email is required", nameof(newEmail));

            Name = newName;
            Email = EmailAddresses.Normalize(newEmail);
        }

        /// <summary>Desativa a conta e invalida um token pendente: só um Admin a reativa.</summary>
        public void Disable()
        {
            IsActive = false;
            ActiveToken = null;
        }

        public void Enable()
        {
            IsActive = true;
        }
    }
}
