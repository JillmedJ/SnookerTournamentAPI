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

    // Test 1 (1) · KRAV-01
    // Test case: a player with an email that already exists is not added
    // Type: Negative test (negativt test) · Unit test (enhetstest)
    // Preconditions: the repository mock says existing@example.com already exists
    // Test data: a new player with existing@example.com
    // Expected result: AddAsync is never called (Verify Times.Never)
    // TDD role: Test-first (drivande) · RED eb47bee → GREEN c40ae93
    // LÄR: Testnamn = Metod_Situation_Förväntat (PP 02).
    [Fact]
    [Trait("Requirement", "KRAV-01")]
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
            FirstName = "New",
            LastName = "Player",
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

    // Test 2 (2) · KRAV-01
    // Test case: a player with a unique email can be registered
    // Type: Happy path (positive test) · Unit test (enhetstest)
    // Preconditions: the repository mock says new@example.com does not exist
    // Test data: a new player with new@example.com
    // Expected result: Success, and AddAsync is called once
    // TDD role: Test-first (drivande) · RED 1b6a9fc → GREEN 5aa2fc4
    [Fact]
    [Trait("Requirement", "KRAV-01")]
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
            FirstName = "New",
            LastName = "Player",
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

    // Test 3 (3) · KRAV-01
    // Test case: a duplicate email returns EmailAlreadyExists
    // Type: Negative test (negativt test) · Unit test (enhetstest)
    // Preconditions: the repository mock says existing@example.com already exists
    // Test data: a new player with existing@example.com
    // Expected result: EmailAlreadyExists
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-01")]
    public async Task CreateAsync_EmailAlreadyExists_ReturnsEmailAlreadyExists()
    {
        // Arrange
        const string existingEmail = "existing@example.com";

        _playerRepositoryMock
            .Setup(repository => repository.EmailExistsAsync(existingEmail))
            .ReturnsAsync(true);

        var player = new Player
        {
            FirstName = "New",
            LastName = "Player",
            Email = existingEmail
        };

        // Act
        var actualResult = await _playerService.CreateAsync(player);

        // Assert
        Assert.Equal(CreatePlayerResult.EmailAlreadyExists, actualResult);
    }

    // Test 4 (4) · KRAV-01
    // Test case: an email that differs only in upper or lower case counts as a duplicate
    // Type: Edge case (kantfall) · Negative test (negativt test) · Unit test (enhetstest)
    // Preconditions: the repository mock says existing@example.com already exists
    // Test data: a new player with Existing@example.com (capital E)
    // Expected result: EmailAlreadyExists
    // TDD role: Test-first (drivande) · RED 31f4dd1 → GREEN e3e7008
    [Fact]
    [Trait("Requirement", "KRAV-01")]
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
            FirstName = "New",
            LastName = "Player",
            Email = "Existing@example.com"
        };

        // Act
        var actualResult = await _playerService.CreateAsync(player);

        // Assert
        Assert.Equal(CreatePlayerResult.EmailAlreadyExists, actualResult);
    }

    // Test 5 (1) · KRAV-02
    // Test case: a player can be retrieved by id
    // Type: Happy path (positive test) · Unit test (enhetstest)
    // Preconditions: the repository mock returns a player with id 3
    // Test data: existingId 3
    // Expected result: the same player as the mock returned
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-02")]
    public async Task GetByIdAsync_ExistingId_ReturnsPlayer()
    {
        // Arrange
        // LÄR: använd const för de variabler som upprepas, namnkonvention: existingId iom fokus ligger på just test av existerande id
        const int existingId = 3;

        // LÄR: expectedPlayer skapas före Setup, eftersom Setup ska svara med den (allt måste finnas innan det används).
        var expectedPlayer = new Player
        {
            Id = existingId,
            FirstName = "Existing",
            LastName = "Player",
            Email = "existing@example.com"
        };

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(existingId))
            .ReturnsAsync(expectedPlayer);

        // Act
        var actualPlayer = await _playerService.GetByIdAsync(existingId);

        // Assert
        Assert.Equal(expectedPlayer, actualPlayer);
    }

    // Test 6 (2) · KRAV-02
    // Test case: an id that does not exist returns null
    // Type: Error handling (felhantering) · Unit test (enhetstest)
    // Preconditions: the repository mock returns null for id 9999
    // Test data: nonExistingId 9999
    // Expected result: null
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-02")]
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

    // Test 7 (3) · KRAV-02
    // Test case: all players can be retrieved
    // Type: Happy path (positive test) · Unit test (enhetstest)
    // Preconditions: the repository mock returns two players
    // Test data: two players, first@example.com and second@example.com
    // Expected result: the same list as the mock returned
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-02")]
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
                FirstName = "First",
                LastName = "Player",
                Email = "first@example.com"
            },
            new Player
            {   
                FirstName = "Second",
                LastName = "Player",
                Email = "second@example.com"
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

    // Test 8 (4) · KRAV-02
    // Test case: no players returns an empty list, not null
    // Type: Boundary value (gränsvärde, 0 players) · Unit test (enhetstest)
    // Preconditions: the repository mock returns an empty list
    // Test data: none
    // Expected result: an empty list (Assert.Empty)
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-02")]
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