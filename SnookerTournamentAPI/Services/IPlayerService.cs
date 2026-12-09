using SnookerTournamentAPI.Models;
using SnookerTournamentAPI.Services.Results;

namespace SnookerTournamentAPI.Services
{
    public interface IPlayerService
    {
        Task<List<Player>> GetAllAsync();
        Task<Player?> GetByIdAsync(int id);
        Task<CreatePlayerResult> CreateAsync(Player player);
    }
}
