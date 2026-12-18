using SnookerTournamentAPI.Models;
using SnookerTournamentAPI.Repositories;
using SnookerTournamentAPI.Services.Results;

namespace SnookerTournamentAPI.Services
{
    public class TournamentService : ITournamentService
    {
        private const int MinPlayersForDraw = 8;

        private readonly ITournamentRepository _tournamentRepository;
        private readonly IPlayerRepository _playerRepository;

        private const int MaxParticipants = 16;

        public TournamentService(ITournamentRepository tournamentRepository,
        IPlayerRepository playerRepository)
        {
            _tournamentRepository = tournamentRepository;
            _playerRepository = playerRepository;
        }

        public async Task<List<Tournament>> GetAllAsync()
        {
            return await _tournamentRepository.GetAllAsync();
        }

        public async Task<Tournament?> GetByIdAsync(int id)
        {
            return await _tournamentRepository.GetByIdAsync(id);
        }

        public async Task<RegistrationResult> RegisterPlayerAsync(
            int tournamentId, int playerId)
        {
            var tournament =
                await _tournamentRepository.GetByIdAsync(tournamentId);

            if (tournament is null)
            {
                return RegistrationResult.TournamentNotFound;
            }

            var player =
                await _playerRepository.GetByIdAsync(playerId);

            if (player is null)
            {
                return RegistrationResult.PlayerNotFound;
            }

            // KRAV-04: Förhindra dubbelanmälan.
            if (await _tournamentRepository.IsPlayerRegisteredAsync(tournamentId, playerId))
            {
                return RegistrationResult.AlreadyRegistered;
            }

            // KRAV-05: Maximalt 16 deltagare.
            var registrationCount = await _tournamentRepository.GetRegistrationCountAsync(tournamentId);

            if (registrationCount >= MaxParticipants)
            {
                return RegistrationResult.TournamentFull;
            }

            var registration = new TournamentRegistration
            {
                TournamentId = tournamentId,
                PlayerId = playerId
            };

            await _tournamentRepository.AddRegistrationAsync(registration);

            return RegistrationResult.Success;
        }

        public async Task<List<Player>> GetPlayersAsync(int tournamentId)
        {
            return await _tournamentRepository.GetPlayersAsync(tournamentId);
        }

        public async Task<DrawResult> DrawMatchesAsync(int tournamentId)
        {
            var players = await _tournamentRepository.GetPlayersAsync(tournamentId);

            // KRAV-07: minst 8 spelare
            if (players.Count < MinPlayersForDraw)
            {
                return new DrawResult { Status = DrawStatus.NotEnoughPlayers };
            }

            // KRAV-07: jämnt antal, så att alla får en motståndare.
            if (players.Count % 2 != 0)
            {
                return new DrawResult { Status = DrawStatus.OddNumberOfPlayers };
            }

            var matches = CreateDraw(tournamentId, players);

            await _tournamentRepository.AddMatchesAsync(matches);

            return new DrawResult { Status = DrawStatus.Success, Matches = matches };
        }

        private List<Match> CreateDraw(int tournamentId, List<Player> players)
        {
            var shuffledPlayers = players
                .OrderBy(player => Random.Shared.Next())
                .ToList();

            var matches = new List<Match>();

            for (int i = 0; i < shuffledPlayers.Count; i += 2)
            {

                matches.Add(new Match
                {
                    TournamentId = tournamentId,
                    Player1Id = shuffledPlayers[i].Id,
                    Player2Id = shuffledPlayers[i + 1].Id
                });


            }

            return matches;
        }
    }
}
