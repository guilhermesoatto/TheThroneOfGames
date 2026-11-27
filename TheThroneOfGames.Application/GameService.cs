using TheThroneOfGames.Application.Interface;
using TheThroneOfGames.Domain.Entities;
using TheThroneOfGames.Domain.Events;
using TheThroneOfGames.Domain.Interfaces;

namespace TheThroneOfGames.Application
{
    public class GameService : IGameService
    {
        private readonly IBaseRepository<GameEntity> _gameRepository;
        private readonly IBaseRepository<TheThroneOfGames.Domain.Entities.PurchaseEntity> _purchaseRepository;
        private readonly IEventBus _eventBus;

        public GameService(IBaseRepository<GameEntity> gameRepository, IBaseRepository<TheThroneOfGames.Domain.Entities.PurchaseEntity> purchaseRepository, IEventBus eventBus)
        {
            _gameRepository = gameRepository;
            _purchaseRepository = purchaseRepository;
            _eventBus = eventBus;
        }

        public async Task AddAsync(GameEntity entity)
        {
            await _gameRepository.AddAsync(entity);
        }

        /// <summary>
        /// "Excluir" torna o jogo indisponível (regra R5): quem já o adquiriu continua com ele.
        /// </summary>
        public async Task DeleteAsync(Guid id)
        {
            var game = await _gameRepository.GetByIdAsync(id);
            if (game == null) return;

            game.IsAvailable = false;
            game.UpdatedAt = DateTime.UtcNow;
            await _gameRepository.UpdateAsync(game);
        }

        public async Task<IEnumerable<GameEntity>> GetAllAsync()
        {
            return await _gameRepository.GetAllAsync();
        }

        public async Task<GameEntity?> GetByIdAsync(Guid id)
        {
            return await _gameRepository.GetByIdAsync(id);
        }

        public async Task UpdateAsync(GameEntity entity)
        {
            await _gameRepository.UpdateAsync(entity);
        }

        public async Task BuyGame(Guid gameId, Guid userId)
        {
            var game = await _gameRepository.GetByIdAsync(gameId);
            if (game == null)
                throw new ArgumentException($"Game with ID {gameId} not found.");

            var purchase = new TheThroneOfGames.Domain.Entities.PurchaseEntity
            {
                GameId = gameId,
                UserId = userId,
                PurchaseDate = DateTime.UtcNow,
                TotalPrice = game.Price
            };

            await _purchaseRepository.AddAsync(purchase);

            // Publish domain event
            var gameCompradoEvent = new GameCompradoEvent(
                GameId: gameId,
                UserId: userId,
                Preco: game.Price,
                NomeJogo: game.Name
            );
            await _eventBus.PublishAsync(gameCompradoEvent);
        }

        /// <summary>Catálogo visto pelo usuário: somente jogos disponíveis.</summary>
        public async Task<List<GameEntity>> GetAllGames()
        {
            var games = await _gameRepository.GetAllAsync();
            return games.Where(g => g.IsAvailable).ToList();
        }

        public async Task<List<GameEntity>> GetAvailableGames(Guid userId)
        {
            var allGames = await _gameRepository.GetAllAsync();
            var ownedGameIds = (await GetOwnedGames(userId)).Select(g => g.Id);

            return allGames.Where(g => g.IsAvailable && !ownedGameIds.Contains(g.Id)).ToList();
        }

        public async Task<List<GameEntity>> GetOwnedGames(Guid userId)
        {
            var purchases = await _purchaseRepository.GetAllAsync();
            var userPurchases = purchases.Where(p => p.UserId == userId);
            var gameIds = userPurchases.Select(p => p.GameId);

            var games = await _gameRepository.GetAllAsync();
            return games.Where(g => gameIds.Contains(g.Id)).ToList();
        }
    }
}
