using Microsoft.EntityFrameworkCore;
using SnookerTournamentAPI.Data;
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
            // KRAV-01: förhindra registrering av samma e-postadress.
            // Hantera även misslyckad registrering på lämpligt sätt.
            // LÄR: ToLowerInvariant = små bokstäver med samma regler oavsett datorns språk, så att Strong@ och strong@ blir samma e-post.
            player.Email = player.Email.ToLowerInvariant();

            // KRAV-01: fråga repositoryt om e-posten redan finns
            if (await _repository.EmailExistsAsync(player.Email))
            {
                return CreatePlayerResult.EmailAlreadyExists;

            }

            await _repository.AddAsync(player);

            return CreatePlayerResult.Success;
        }
    }
    
}
