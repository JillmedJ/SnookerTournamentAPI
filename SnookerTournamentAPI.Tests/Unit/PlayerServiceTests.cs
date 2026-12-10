using Moq;
using SnookerTournamentAPI.Models;
using SnookerTournamentAPI.Repositories;
using SnookerTournamentAPI.Services;
using SnookerTournamentAPI.Services.Results;

namespace SnookerTournamentAPI.Tests.Unit;

public class PlayerServiceTests
{
    // LÄR: fält = variabler som hela testklassen når. readonly = sätts bara i konstruktorn.
    private readonly Mock<IPlayerRepository> _playerRepositoryMock;
    private readonly PlayerService _playerService;

    // LÄR: konstruktorn körs före VARJE test, eftersom xUnit skapar en ny instans per test.
    public PlayerServiceTests()
    {
        // LÄR: Mocken = en låtsasversion av IPlayerRepository, "stuntmannen" (PP 05 bild 7, 9).
        // LÄR:    Ingen databas behövs, mocken svarar det vi bestämmer.
        _playerRepositoryMock = new Mock<IPlayerRepository>();

        // LÄR: .Object = själva låtsasobjektet som skickas in i servicen (PP 05 bild 10).
        // LÄR:    PlayerService märker ingen skillnad mot det riktiga repositoryt.
        _playerService = new PlayerService(_playerRepositoryMock.Object);
    }

    // LÄR: Ordning i Arrange: 1 const, 2 testdata som Setup svarar med, 3 .Setup (instruera stuntmannen), 4 testdata som skickas in i Act. Mock och service skapas i konstruktorn.

    // Test 1
    // KRAV-01: Två spelare får inte registreras med samma e-postadress.
    // LÄR: Testnamn = Metod_Situation_Förväntat (PP 02).
    [Fact]
    public async Task CreateAsync_EmailAlreadyExists_DoesNotAddPlayer()
    {
        // Arrange
        const string existingEmail = "existing@example.com";

        // LÄR: Setup + ReturnsAsync = "när EmailExistsAsync anropas med den här e-posten,
        // LÄR:    svara true", alltså e-posten finns redan i systemet (PP 05 bild 13).
        // LÄR:    ReturnsAsync eftersom metoden är asynkron (returnerar Task<bool>).
        _playerRepositoryMock
            .Setup(repository => repository.EmailExistsAsync(existingEmail))
            .ReturnsAsync(true);

        // LÄR: Testdata hör till Arrange: spelaren med en e-post som redan finns.
        var player = new Player
        {
            FirstName = "Jill",
            LastName = "Strong",
            Email = existingEmail
        };

        // Act
        // LÄR: Ett anrop: försök registrera spelaren.
        await _playerService.CreateAsync(player);

        // Assert
        // Dubbletten får aldrig sparas.
        // LÄR: Verify = kontrollera vad servicen GJORDE med beroendet (PP 05 bild 11–12,
        // LÄR:    "testa motsatsen"). It.IsAny<Player>() = "med vilken spelare som helst".
        _playerRepositoryMock.Verify(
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
        const string newEmail = "new@example.com";

        // LÄR: Setup måste vara klar innan Act
        _playerRepositoryMock
            .Setup(repository => repository.EmailExistsAsync(newEmail))
            .ReturnsAsync(false);

        // LÄR: Testdata hör till Arrange: en spelare med en e-post som inte finns.
        var player = new Player
        {
            FirstName = "Nanna",
            LastName = "Nannadotter",
            Email = newEmail
        };

        // Act
        // LÄR: Anropa metoden på OBJEKTET (_playerService), inte på namnrymden eller klassen.
        // LÄR: await eftersom CreateAsync är asynkron. Svaret sparas i actualResult och kontrolleras i Assert.
        var actualResult = await _playerService.CreateAsync(player);

        // Assert
        Assert.Equal(CreatePlayerResult.Success, actualResult);

        _playerRepositoryMock.Verify(
            repository => repository.AddAsync(It.IsAny<Player>()),
            Times.Once);
    }

    // Test 3
    // KRAV-01: När e-posten redan finns ska CreateAsync svara EmailAlreadyExists
    [Fact]
    public async Task CreateAsync_EmailAlreadyExists_ReturnsEmailAlreadyExists()
    {
        // Arrange
        const string existingEmail = "existing@example.com";

        _playerRepositoryMock
            .Setup(repository => repository.EmailExistsAsync(existingEmail))
            .ReturnsAsync(true);

        var player = new Player
        {
            FirstName = "Minna",
            LastName = "Minnasdotter",
            Email = existingEmail
        };

        // Act
        var actualResult = await _playerService.CreateAsync(player);

        // Assert
        Assert.Equal(CreatePlayerResult.EmailAlreadyExists, actualResult);
    }

    // Test 4
    // KRAV-01: Existing@example.com och existing@example.com ska räknas som samma e-post.
    [Fact]
    public async Task CreateAsync_EmailWithDifferentCase_ReturnsEmailAlreadyExists()
    {
        // Arrange
        const string existingEmail = "existing@example.com";

        _playerRepositoryMock
            .Setup(repository => repository.EmailExistsAsync(existingEmail))
            .ReturnsAsync(true);

        // Medvetet stort S: det är det här testet handlar om.
        var player = new Player
        {
            FirstName = "Jill",
            LastName = "Strong",
            Email = "Existing@example.com"
        };

        // Act
        var actualResult = await _playerService.CreateAsync(player);

        // Assert
        Assert.Equal(CreatePlayerResult.EmailAlreadyExists, actualResult);
    }

    // Test 5
    // KRAV-02: En spelare kan hämtas med sitt id.
    [Fact]
    public async Task GetByIdAsync_ExistingId_ReturnsPlayer()
    {
        // Arrange
        // LÄR: använd const för de variabler som upprepas, namnkonvention: existingId iom fokus ligger på just test av existerande id
        const int existingId = 3;

        // LÄR: expectedPlayer skapas före Setup, eftersom Setup ska svara med den (allt måste finnas innan det används).
        var expectedPlayer = new Player
        {
            Id = existingId,
            FirstName = "Minna",
            LastName = "Minnasdotter",
            Email = "id@example.com"
        };

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(existingId))
            .ReturnsAsync(expectedPlayer);

        // Act
        var actualPlayer = await _playerService.GetByIdAsync(existingId);

        // Assert
        Assert.Equal(expectedPlayer, actualPlayer);
    }

    // Test 6
    // KRAV-02: Ett id som inte finns ger null.
    [Fact]
    public async Task GetByIdAsync_NonExistingId_ReturnsNull()
    {
        // Arrange
        // LÄR: namnkonvention: nonExistingId istället för ex playerId
        const int nonExistingId = 9999;

        // LÄR: (Player?) = cast som talar om att null är av typen Player?.
        // LÄR: Annars vet inte Moq vilken version av ReturnsAsync som menas (tvetydigt anrop).
        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(nonExistingId))
            .ReturnsAsync((Player?)null);

        // Act
        // LÄR: namnkonvention: actualPlayer istället för result
        var actualPlayer = await _playerService.GetByIdAsync(nonExistingId);

        // Assert
        Assert.Null(actualPlayer);
    }

    // Test 7
    // KRAV-02: Alla spelare kan hämtas.
    [Fact]
    public async Task GetAllAsync_PlayersExist_ReturnsAllPlayers()
    {
        // Arrange

        // LÄR: new List<Player> { ... } = samlingsinitierare (collection initializer).
        // LÄR: Varje element inuti är en vanlig objektinitierare: new Player { ... }.
        // LÄR: Elementen skiljs åt med kommatecken.
        var expectedPlayers = new List<Player>
        {
            new Player 
            {
                FirstName = "Minna",
                LastName = "Minnasdotter",
                Email = "minna@example.com"
            },
            new Player
            {   
                FirstName = "Nanna",
                LastName = "Nannasdotter",
                Email = "nanna@example.com" 
            }
        };

        _playerRepositoryMock
            .Setup(repository => repository.GetAllAsync())
            .ReturnsAsync(expectedPlayers);

        // Act
        var actualPlayers = await _playerService.GetAllAsync();

        // Assert
        Assert.Equal(expectedPlayers, actualPlayers);
    }

    // Test 8
    // KRAV-02: Finns inga spelare blir svaret en tom lista, inte null.
    [Fact]
    public async Task GetAllAsync_NoPlayersExist_ReturnsEmptyList()
    {
        // Arrange
        var emptyPlayerList = new List<Player>();

        _playerRepositoryMock
            .Setup(repository => repository.GetAllAsync())
            .ReturnsAsync(emptyPlayerList);

        // Act
        var actualPlayers = await _playerService.GetAllAsync();

        // Assert
        Assert.Empty(actualPlayers);
    }
}