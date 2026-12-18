using Microsoft.AspNetCore.Mvc;
using SnookerTournamentAPI.Models;
using SnookerTournamentAPI.Services;
using SnookerTournamentAPI.Services.Results;

namespace SnookerTournamentAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PlayersController : ControllerBase
    {
        private readonly IPlayerService _playerService;

        public PlayersController(IPlayerService playerService)
        {
            _playerService = playerService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var players = await _playerService.GetAllAsync();
            return Ok(players);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var player = await _playerService.GetByIdAsync(id);

            if (player is null)
                return NotFound();

            return Ok(player);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Player player)
        {
            var result = await _playerService.CreateAsync(player);
                        
            return result switch
            {
                CreatePlayerResult.Success => CreatedAtAction(nameof(GetById), new { id = player.Id }, player),
                
                CreatePlayerResult.EmailAlreadyExists => Conflict("E-postadressen finns redan. Försök igen med en icke redan registrerad e-postadress."),

                _ => StatusCode(500) 
            };
        }
    }
}
