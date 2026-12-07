using SnookerTournamentAPI.Models;

namespace SnookerTournamentAPI.Repositories
{
    public interface ITournamentRepository
    {
        Task<List<Tournament>> GetAllAsync();// ? = här ställs frågorna till databasen
        Task<Tournament?> GetByIdAsync(int id);

        Task<bool> IsPlayerRegisteredAsync(int tournamentId, int playerId);

        Task<int> GetRegistrationCountAsync(int tournamentId);

        Task AddRegistrationAsync(TournamentRegistration registration);

        Task<List<Player>> GetPlayersAsync(int tournamentId);

        Task AddMatchesAsync(List<Match> matches);
    }
}
