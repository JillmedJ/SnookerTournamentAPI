using SnookerTournamentAPI.Models;
using SnookerTournamentAPI.Repositories;
using SnookerTournamentAPI.Services.Results;

namespace SnookerTournamentAPI.Services
{
    public class TournamentService : ITournamentService
    {
        // LÄR: KRAV-07: minsta antal spelare för lottning.
        private const int MinPlayersForDraw = 8;

        private readonly ITournamentRepository _tournamentRepository;
        private readonly IPlayerRepository _playerRepository;

        // LÄR: gränsen på ett ställe, i stället för ett "magiskt tal" 16 mitt i koden.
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
            // LÄR: count = antal som REDAN är anmälda, innan den nya. Vid 16 är alla platser tagna.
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
            // LÄR: "minst 8" → neka om FÄRRE än 8 (< inte <=).
            if (players.Count < MinPlayersForDraw)
            {
                // LÄR: Matches behöver inte anges, = new() i DrawResult ger en tom lista.
                return new DrawResult { Status = DrawStatus.NotEnoughPlayers };
            }

            // KRAV-07: jämnt antal, så att alla får en motståndare.
            // LÄR: % (modulo) = resten vid division. Udda tal har resten 1 vid delning med 2.
            if (players.Count % 2 != 0)
            {
                return new DrawResult { Status = DrawStatus.OddNumberOfPlayers };
            }


            var matches = CreateDraw(tournamentId, players);

            await _tournamentRepository.AddMatchesAsync(matches);

            // LÄR: status och matcher i ett paket, som controllern packar upp.
            // LÄR: new är objektinitierare skapar och fyller objektet
            return new DrawResult { Status = DrawStatus.Success, Matches = matches };

            // Skapa lottningen
        }

        private List<Match> CreateDraw(int tournamentId, List<Player> players)
        {
            // TODO KRAV-07:
            // LÄR: steg 1, blanda. Varje spelare får ett slumptal och sorteras efter det.
            var shuffledPlayers = players
                .OrderBy(players => Random.Shared.Next())
                .ToList();

            var matches = new List<Match>();

            // LÄR: steg 2, ta två i taget. i går 0, 2, 4, 6 …
            for (int i = 0; i < shuffledPlayers.Count; i += 2)
            {
                matches.Add(new Match
                {
                    TournamentId = tournamentId,
                    Player1Id = shuffledPlayers[i].Id,
                    // LÄR: i + 1 = spelaren direkt efter, alltså motståndaren.
                    Player2Id = shuffledPlayers[i + 1].Id
                });

                return matches;
            }

            // Kontrollera minst 8 deltagare och jämnt antal.
            // Slumpa och para ihop spelarna.
            // Varje spelare får förekomma en gång.
            // Hantera även försök till otillåten lottning.

        }
    }
}
