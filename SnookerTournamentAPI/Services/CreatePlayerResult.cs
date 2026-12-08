namespace SnookerTournamentAPI.Services;

public enum CreatePlayerResult // för skapande av player
{
    Success, // OK
    EmailAlreadyExists // E-postadressen finns redan
}