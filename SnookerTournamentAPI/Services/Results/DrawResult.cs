using SnookerTournamentAPI.Models;

namespace SnookerTournamentAPI.Services.Results;

public class DrawResult
{
    public DrawStatus Status { get; init; }

    public List<Match> Matches { get; init; } = new();
}