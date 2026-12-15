using SnookerTournamentAPI.Models;

namespace SnookerTournamentAPI.Services.Results;

public class DrawResult
{
    // LÄR: resultatobjekt = status OCH data i ett paket. Vid nej är Matches tom.
    // LÄR: set fungerar också men init är ett extra skydd mot att statusen ska ändras. Vid init så fungerar denna bara när objektet skapas och fungerar bara inuti new DrawResult och kan icke ändras till något annat på vägen
    public DrawStatus Status { get; init; }

    // LÄR: using SnookerTournamentAPI.Models; för at komma åt Match
    public List<Match> Matches { get; init; } = new();
}