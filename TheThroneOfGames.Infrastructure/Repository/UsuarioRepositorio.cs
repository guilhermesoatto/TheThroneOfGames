using Microsoft.Data.SqlClient;
using TheThroneOfGames.Domain.Entities;
using TheThroneOfGames.Domain.Exceptions;
using TheThroneOfGames.Domain.Interfaces;
using TheThroneOfGames.Infrastructure.Persistence;

namespace TheThroneOfGames.Infrastructure.Repository
{
    using Microsoft.EntityFrameworkCore;

    public class UsuarioRepository : BaseRepository<Usuario>, IUsuarioRepository
    {
        private readonly MainDbContext _context;

        public UsuarioRepository(MainDbContext context) : base(context)
        {
            _context = context;
        }

        public async Task<Usuario?> GetByActivationTokenAsync(string activationToken)
        {
            // Um token vazio não pode casar com contas que já consumiram o delas.
            if (string.IsNullOrWhiteSpace(activationToken)) return null;

            return await _context.Users.FirstOrDefaultAsync(u => u.ActiveToken == activationToken);
        }

        public async Task<Usuario?> GetByEmailAsync(string email)
        {
            var normalized = EmailAddresses.Normalize(email);
            return await _context.Users.FirstOrDefaultAsync(u => u.Email == normalized);
        }

        public override Task AddAsync(Usuario entity) => TranslateDuplicateEmailAsync(() => base.AddAsync(entity));

        public override Task UpdateAsync(Usuario entity) => TranslateDuplicateEmailAsync(() => base.UpdateAsync(entity));

        // Duas requisições simultâneas passam pela checagem da aplicação; o índice único
        // decide, e a violação vira o mesmo conflito.
        private static async Task TranslateDuplicateEmailAsync(Func<Task> save)
        {
            try
            {
                await save();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                throw new ConflictException(Usuario.DuplicateEmailMessage, ex);
            }
        }
    }
}
