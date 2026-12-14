using Moq;
using SnookerTournamentAPI.Models;
using SnookerTournamentAPI.Repositories;
using SnookerTournamentAPI.Services;
using SnookerTournamentAPI.Services.Results;

namespace SnookerTournamentAPI.Tests.Unit;

public class TournamentServiceTests
{
    private readonly Mock<ITournamentRepository> _tournamentRepositoryMock;
    private readonly Mock<IPlayerRepository> _playerRepositoryMock;
    private readonly TournamentService _tournamentService;

    public TournamentServiceTests()
    {
        _tournamentRepositoryMock = new Mock<ITournamentRepository>();
        _playerRepositoryMock = new Mock<IPlayerRepository>();

        _tournamentService = new TournamentService(_tournamentRepositoryMock.Object, _playerRepositoryMock.Object);
    }

    // LÄR: const på klassnivå = samma turnerings-id i alla tester.
    private const int ExistingTournamentId = 3;

    // LÄR: hjälpmetod = Arrange som upprepas i flera tester.
    // LÄR: void = metoden lämnar inget svar, den ställer bara in mocken.
    private void SetupExistingTournament()
    {
        var existingTournament = new Tournament
        {
            Id = ExistingTournamentId,
            Name = "Enköpingsturneringen"
        };

        _tournamentRepositoryMock
            .Setup(repository => repository.GetByIdAsync(ExistingTournamentId))
            .ReturnsAsync(existingTournament);
    }


    // Test 1
    // KRAV-03: En spelare som inte finns kan inte anmälas.
    [Fact]
    public async Task RegisterPlayerAsync_PlayerDoesNotExist_ReturnsPlayerNotFound()
    {
        // Arrange
        SetupExistingTournament();

        const int nonExistingPlayerId = 9999;

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(nonExistingPlayerId))
            .ReturnsAsync((Player?)null);

        // Act
        // LÄR: actualResult är alltså variabeln som svaret sparas i och vi behöver svaret, eftersom Assert kontrollerar det (jämfört med test (2) nedan)
        var actualResult = await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, nonExistingPlayerId);

        // Assert
        Assert.Equal(RegistrationResult.PlayerNotFound, actualResult);
    }

    // Test 2
    // KRAV-03: En spelare som inte finns får inte sparas som anmäld.
    [Fact]
    public async Task RegisterPlayerAsync_PlayerDoesNotExist_DoesNotAddRegistration()
    {
        // Arrange
        SetupExistingTournament();

        const int nonExistingPlayerId = 9999;

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(nonExistingPlayerId))
            .ReturnsAsync((Player?)null);

        // Act
        // LÄR: Svaret behövs inte och sparas därför inte i en variabel.
        // LÄR: Beviset finns i mocken, som minns alla anrop den har fått. Verify kontrollerar dem i Assert.
        await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, nonExistingPlayerId);

        // Assert
        _tournamentRepositoryMock
            .Verify(repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Never);
    }

    // Test 3
    // KRAV-03: En registrerad spelare kan anmälas.
    [Fact]
    public async Task RegisterPlayerAsync_RegisteredPlayer_ReturnsSuccess()
    {
        // Arrange
        SetupExistingTournament();

        const int existingPlayerId = 14;

        var existingPlayer = new Player
        {
            Id = existingPlayerId,
            FirstName = "TestFirstName",
            LastName = "TestLastName",
            Email = "existingplayer@example.com"
        };

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(existingPlayerId))
            .ReturnsAsync(existingPlayer);

        // Act
        var actualResult = await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, existingPlayerId);

        // Assert
        Assert.Equal(RegistrationResult.Success, actualResult);

        _tournamentRepositoryMock
            .Verify(repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Once);
    }

    // Test 4
    // KRAV-04: En spelare kan inte anmälas två gånger.
    [Fact]
    public async Task RegisterPlayerAsync_PlayerAlreadyRegistered_ReturnsAlreadyRegistered()
    {
        // Arrange
        SetupExistingTournament();
        const int existingPlayerId = 14;

        var existingPlayer = new Player
        { 
            Id = existingPlayerId,
            FirstName = "TestFirstName",
            LastName = "TestLastName",
            Email = "existingplayer@example.com"
        };

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(existingPlayerId))
            .ReturnsAsync(existingPlayer);

        // LÄR: IsPlayerRegisteredAsync finns i turneringsrepositoryt, därför turneringsmocken.
        _tournamentRepositoryMock
            .Setup(repository => repository.IsPlayerRegisteredAsync(ExistingTournamentId, existingPlayerId))
            // LÄR: true = "spelaren finns redan i anmälningslistan".
            .ReturnsAsync(true);

        // Act
        var actualResult = await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, existingPlayerId);

        // Assert
        Assert.Equal(RegistrationResult.AlreadyRegistered, actualResult);
    }

    // Test 5
    // KRAV-04: En dubbelanmälan sparas inte.
    [Fact]
    public async Task RegisterPlayerAsync_PlayerAlreadyRegistered_DoesNotAddRegistration()
    {
        // Arrange
        SetupExistingTournament();

        const int existingPlayerId = 14;

        var existingPlayer = new Player
        {
            Id = existingPlayerId,
            FirstName = "TestFirstName",
            LastName = "TestLastName",
            Email = "existingplayer@example.com"
        };

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(existingPlayerId))
            .ReturnsAsync(existingPlayer);

        _tournamentRepositoryMock
            .Setup(repository => repository.IsPlayerRegisteredAsync(ExistingTournamentId, existingPlayerId))
            .ReturnsAsync(true);

        // Act
        await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, existingPlayerId);

        // Assert
        _tournamentRepositoryMock
            .Verify(repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Never);
    }
}