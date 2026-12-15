namespace SnookerTournamentAPI.Services.Results;

// LÄR: lottningens möjliga utfall. Samma idé som RegistrationResult.
public enum DrawStatus
{
    Success,
    NotEnoughPlayers,
    OddNumberOfPlayers
}
