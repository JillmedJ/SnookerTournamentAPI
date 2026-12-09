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
    public class TournamentsController : ControllerBase
    {
        private readonly ITournamentService _tournamentService;

        public TournamentsController(ITournamentService tournamentService)
        {
            _tournamentService = tournamentService;
        }

        // GET api/tournaments
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var tournaments =
                await _tournamentService.GetAllAsync();

            return Ok(tournaments);
        }

        // GET api/tournaments/1
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var tournament =
                await _tournamentService.GetByIdAsync(id);

            if (tournament is null)
                return NotFound();

            return Ok(tournament);
        }

        // POST api/tournaments/1/registrations
        [HttpPost("{id}/registrations")]
        public async Task<IActionResult> RegisterPlayer(int id, [FromBody] int playerId)
        {
            var result = await _tournamentService.RegisterPlayerAsync(id, playerId);

            return result switch
            {
                RegistrationResult.Success =>
                    Ok("Spelaren har anmälts."),

                RegistrationResult.PlayerNotFound =>
                    NotFound("Spelaren finns inte."),

                RegistrationResult.TournamentNotFound => // => är i detta fall inte lambda utan innebär "blir"
                    NotFound("Turneringen finns inte."),

                RegistrationResult.AlreadyRegistered =>
                    Conflict("Spelaren är redan anmäld."),

                RegistrationResult.TournamentFull =>
                    Conflict("Turneringen är full."),

                _ => StatusCode(500)
            };
        }

        // GET api/tournaments/1/players
        [HttpGet("{id}/players")]
        public async Task<IActionResult> GetPlayers(int id)
        {
            var players =
                await _tournamentService.GetPlayersAsync(id);

            return Ok(players);
        }

        // POST api/tournaments/1/draw
        [HttpPost("{id}/draw")]
        public async Task<IActionResult> DrawMatches(int id)
        {
            var matches =
                await _tournamentService.DrawMatchesAsync(id);

            // TODO JILL: här har vi ett serverfel tills DrawMatchesAsync implementerats (KRAV-07).
            return Ok(matches);
        }
    }
}
