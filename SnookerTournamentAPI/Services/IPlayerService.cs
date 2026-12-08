using SnookerTournamentAPI.Models;

namespace SnookerTournamentAPI.Services
{
    public interface IPlayerService
    {
        Task<List<Player>> GetAllAsync();
        Task<Player?> GetByIdAsync(int id);
        Task<CreatePlayerResult> CreateAsync(Player player);
    }
}
