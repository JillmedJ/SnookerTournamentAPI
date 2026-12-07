using Microsoft.EntityFrameworkCore;
using SnookerTournamentAPI.Data;
using SnookerTournamentAPI.Models;

namespace SnookerTournamentAPI.Repositories
{
    public class TournamentRepository : ITournamentRepository
    {
        private readonly ApplicationDbContext _context;

        public TournamentRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Tournament>> GetAllAsync() // ? = här ställs frågorna till databasen
        {
            return await _context.Tournaments.ToListAsync();
        }

        public async Task<Tournament?> GetByIdAsync(int id)
        {
            return await _context.Tournaments.FindAsync(id);
        }

        public async Task<bool> IsPlayerRegisteredAsync(int tournamentId, int playerId)
        {
            return await _context.TournamentRegistrations.AnyAsync(r =>
                    r.TournamentId == tournamentId &&
                    r.PlayerId == playerId);
        }

        public async Task<int> GetRegistrationCountAsync(int tournamentId)
        {
            return await _context.TournamentRegistrations.CountAsync(r => r.TournamentId == tournamentId);
        }

        public async Task AddRegistrationAsync(TournamentRegistration registration)
        {
            _context.TournamentRegistrations.Add(registration);
            await _context.SaveChangesAsync();
        }

        public async Task<List<Player>> GetPlayersAsync(int tournamentId)
        {
            return await _context.TournamentRegistrations
                .Where(r => r.TournamentId == tournamentId)
                .Select(r => r.Player)
                .ToListAsync();
        }

        public async Task AddMatchesAsync(List<Match> matches)
        {
            _context.Matches.AddRange(matches);
            await _context.SaveChangesAsync();
        }
    }
}
