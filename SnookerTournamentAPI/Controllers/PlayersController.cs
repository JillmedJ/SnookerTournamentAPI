using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SnookerTournamentAPI.Data;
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
                // LÄR: Adressen behöver ett tal (id), och svaret är spelaren. Den har fått sitt Id av EF Core, eftersom det är samma objekt (referenstyp)
                CreatePlayerResult.Success => CreatedAtAction(nameof(GetById), new { id = player.Id }, player),
                
                CreatePlayerResult.EmailAlreadyExists => Conflict("E-postadressen finns redan. Försök igen med en icke redan registrerad e-postadress."),

                //LÄR: _ innebär "allt annat" (discard som fångar alla värden som inte har ett eget fall, 500 svaret som ges är att server tar på sig felet (Internal Server Error)
                _ => StatusCode(500) 
            };
        }
    }
}
