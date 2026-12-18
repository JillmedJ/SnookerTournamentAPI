using SnookerTournamentAPI.Models;
using SnookerTournamentAPI.Repositories;
using SnookerTournamentAPI.Services.Results;

namespace SnookerTournamentAPI.Services
{
    public class PlayerService : IPlayerService
    {
        private readonly IPlayerRepository _repository;

        public PlayerService(IPlayerRepository repository)
        {
            _repository = repository;
        }

        public async Task<List<Player>> GetAllAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<Player?> GetByIdAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<CreatePlayerResult> CreateAsync(Player player)
        {
            player.Email = player.Email.ToLowerInvariant();

            if (await _repository.EmailExistsAsync(player.Email))
            {
                return CreatePlayerResult.EmailAlreadyExists;

            }

            await _repository.AddAsync(player);

            return CreatePlayerResult.Success;
        }
    }
    
}
