using Moq;
using SnookerTournamentAPI.Models;
using SnookerTournamentAPI.Repositories;
using SnookerTournamentAPI.Services;


namespace SnookerTournamentAPI.Tests.Unit;

public class PlayerServiceTests
{
    // KRAV-01: Två spelare får inte registreras med samma e-postadress.
    // Testnamn: Metod_Situation_Förväntat (PP 02).
    [Fact]
    public async Task CreateAsync_EmailAlreadyExists_DoesNotAddPlayer()
    {
        // Arrange
        // 1. Skapa mocken: en låtsasversion av IPlayerRepository (PP 05 bild 9).
        //    Ingen databas behövs, mocken svarar det vi bestämmer.
        var playerRepositoryMock = new Mock<IPlayerRepository>();

        // 2. Setup + ReturnsAsync: "när EmailExistsAsync anropas med den här e-posten,
        //    svara true" = e-posten finns redan i systemet (PP 05 bild 13).
        //    ReturnsAsync eftersom metoden är asynkron (returnerar Task<bool>).
        playerRepositoryMock
            .Setup(repository => repository.EmailExistsAsync("Strong@test.com"))
            .ReturnsAsync(true);

        // 3. Skapa servicen och skicka in mockens .Object (PP 05 bild 10).
        //    PlayerService märker ingen skillnad mot det riktiga repositoryt.
        var playerService = new PlayerService(playerRepositoryMock.Object);

        // 4. Spelaren som försöker registrera sig med en e-post som redan finns.
        var player = new Player
        {
            FirstName = "Jill",
            LastName = "Strong",
            Email = "Strong@test.com"
        };

        // Act
        // 5. Försök registrera spelaren.
        await playerService.CreateAsync(player);

        // Assert
        // 6. Verify: AddAsync får ALDRIG ha anropats, dubbletten ska inte sparas
        //    (PP 05 bild 11–12, "testa motsatsen").
        //    It.IsAny<Player>() = "med vilken spelare som helst".
        playerRepositoryMock.Verify(
            repository => repository.AddAsync(It.IsAny<Player>()),
            Times.Never);
    }
}
