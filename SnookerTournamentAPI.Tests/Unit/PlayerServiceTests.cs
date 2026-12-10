using Moq;
using SnookerTournamentAPI.Models;
using SnookerTournamentAPI.Repositories;
using SnookerTournamentAPI.Services;
using SnookerTournamentAPI.Services.Results;

namespace SnookerTournamentAPI.Tests.Unit;

public class PlayerServiceTests
{
    // LÄR: (föreslagen struktur för ordning för läsbarheten: 1 consts, 2 new Mock (ta fram stuntmannen), 3 .Setup (instruera stuntmannen), 4 new PlayerService (ge stuntmannen till servicen), 5 New PLayer (testdatan som ska in i Act))

    // Test 1
    // KRAV-01: Två spelare får inte registreras med samma e-postadress.
    // LÄR: Testnamn = Metod_Situation_Förväntat (PP 02).
    [Fact]
    public async Task CreateAsync_EmailAlreadyExists_DoesNotAddPlayer()
    {
        // Arrange
        const string email = "existing@example.com";

        // LÄR: 1. Mocken = en låtsasversion av IPlayerRepository, "stuntmannen" (PP 05 bild 7, 9).
        // LÄR:    Ingen databas behövs, mocken svarar det vi bestämmer.
        var playerRepositoryMock = new Mock<IPlayerRepository>();

        // LÄR: 2. Setup + ReturnsAsync = "när EmailExistsAsync anropas med den här e-posten,
        // LÄR:    svara true", alltså e-posten finns redan i systemet (PP 05 bild 13).
        // LÄR:    ReturnsAsync eftersom metoden är asynkron (returnerar Task<bool>).
        playerRepositoryMock
            .Setup(repository => repository.EmailExistsAsync(email))
            .ReturnsAsync(true);

        // LÄR: 3. .Object = själva låtsasobjektet som skickas in i servicen (PP 05 bild 10).
        // LÄR:    PlayerService märker ingen skillnad mot det riktiga repositoryt.
        var playerService = new PlayerService(playerRepositoryMock.Object);

        // LÄR: 4. Testdata hör till Arrange: spelaren med en e-post som redan finns.
        var player = new Player
        {
            FirstName = "Jill",
            LastName = "Strong",
            Email = email
        };

        // Act
        // LÄR: 5. Ett anrop: försök registrera spelaren.
        await playerService.CreateAsync(player);

        // Assert
        // Dubbletten får aldrig sparas.
        // LÄR: 6. Verify = kontrollera vad servicen GJORDE med beroendet (PP 05 bild 11–12,
        // LÄR:    "testa motsatsen"). It.IsAny<Player>() = "med vilken spelare som helst".
        playerRepositoryMock.Verify(
            repository => repository.AddAsync(It.IsAny<Player>()),
            Times.Never);
    }

    // Test 2
    // KRAV-01: En ny e-post ger Success och spelaren sparas.
    [Fact]
    public async Task CreateAsync_UniqueEmail_AddsPlayer()
    {
        // Arrange
        // LÄR: const = samma värde på båda ställena, så att Setup och spelaren alltid matchar + bra med const eftersom iom det blir färre tillfällen för felstavningar
        const string email = "new@example.com";

        // LÄR: Mocken skapas före servicen, eftersom servicen behöver mocken i sin konstruktor
        var playerRepositoryMock = new Mock<IPlayerRepository>();

        // LÄR: Setup måste vara klar innan Act
        playerRepositoryMock
            .Setup(repository => repository.EmailExistsAsync(email))
            .ReturnsAsync(false);

        var playerService = new PlayerService(playerRepositoryMock.Object);

        // LÄR: Testdata hör till Arrange: en spelare med en e-post som inte finns.
        var player = new Player
        {
            FirstName = "Nanna",
            LastName = "Nannadotter",
            Email = email
        };

        // Act
        // LÄR: Anropa metoden på OBJEKTET (playerService), inte på namnrymden eller klassen.
        // LÄR: await eftersom CreateAsync är asynkron. Svaret sparas i result och kontrolleras i Assert.
        var result = await playerService.CreateAsync(player);

        // Assert
        Assert.Equal(CreatePlayerResult.Success, result);

        playerRepositoryMock.Verify(
            repository => repository.AddAsync(It.IsAny<Player>()),
            Times.Once);
    }

    // Test 3
    // KRAV-01: När e-posten redan finns ska CreateAsync svara EmailAlreadyExists
    [Fact]
    public async Task CreateAsync_EmailAlreadyExists_ReturnsEmailAlreadyExists()
    {
        // Arrange
        const string email = "existing@example.com";

        var playerRepositoryMock = new Mock<IPlayerRepository>();

        playerRepositoryMock
            .Setup(repository => repository.EmailExistsAsync(email))
            .ReturnsAsync(true);

        var playerService = new PlayerService(playerRepositoryMock.Object);

        var player = new Player
        {
            FirstName = "Minna",
            LastName = "Minnasdotter",
            Email = email
        };

        // Act
        var result = await playerService.CreateAsync(player);

        // Assert
        Assert.Equal(CreatePlayerResult.EmailAlreadyExists, result);
    }

    // Test 4
    // KRAV-01: Existing@example.com och existing@example.com ska räknas som samma e-post.
    [Fact]
    public async Task CreateAsync_EmailWithDifferentCase_ReturnsEmailAlreadyExists()
    {
        // Arrange
        const string email = "existing@example.com";

        var playerRepositoryMock = new Mock<IPlayerRepository>();

        playerRepositoryMock
            .Setup(repository => repository.EmailExistsAsync(email))
            .ReturnsAsync(true);

        var playerService = new PlayerService(playerRepositoryMock.Object);

        // Medvetet stort S: det är det här testet handlar om.
        var player = new Player
        {
            FirstName = "Jill",
            LastName = "Strong",
            Email = "Existing@example.com"
        };

        // Act
        var result = await playerService.CreateAsync(player);

        // Assert
        Assert.Equal(CreatePlayerResult.EmailAlreadyExists, result);
    }

    // Test 5
    // KRAV-02: En spelare kan hämtas med sitt id.
    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsPlayer()
    {
        // Arrange
        // LÄR: använd const för de variabler som upprepas
        const int playerId = 3;

        // LÄR: mockPlayer innan new Mock för att den ska kunna användas i setupen.
        // LÄR: expectedPlayer skapas före mocken, eftersom Setup ska svara med den.
        var expectedPlayer = new Player
        {
            Id = playerId,
            FirstName = "Minna",
            LastName = "Minnasdotter",
            Email = "id@example.com"
        };

        var playerRepositoryMock = new Mock<IPlayerRepository>();

        playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(playerId))
            .ReturnsAsync(expectedPlayer);

        var playerService = new PlayerService(playerRepositoryMock.Object);

        // Act
        var result = await playerService.GetByIdAsync(playerId);

        // Assert
        Assert.Equal(expectedPlayer, result);
    }

    // Test 6
    // KRAV-02:
    [Fact]
    public async Task GetByIdAsync_NonExistingID_Returns404()
    {
        // Arrange

        // Act

        // Assert
    }

    // Test 7
    // KRAV-02:
    [Fact]
    public async Task GetAllAsync_PlayersExist_ReturnsAllPlayers()
    {
        // Arrange

        // Act

        // Assert
    }


}