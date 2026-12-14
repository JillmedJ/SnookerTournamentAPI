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

    // LÄR: samma spelare i alla tester där spelaren finns (id 14 = spelaren från Swagger-testerna).
    private const int ExistingPlayerId = 14;

    // LÄR: hjälpmetod för spelaren, samma idé som SetupExistingTournament().
    private void SetupExistingPlayer()
    {
        var existingPlayer = new Player
        { 
            Id = ExistingPlayerId,
            FirstName = "TestFirstName",
            LastName = "TestLastName",
            Email = "existingplayer@example.com"
        };

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(ExistingPlayerId))
            .ReturnsAsync(existingPlayer);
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
        SetupExistingPlayer();


        // Act
        var actualResult = await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, ExistingPlayerId);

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
        SetupExistingPlayer();


        // LÄR: IsPlayerRegisteredAsync finns i turneringsrepositoryt, därför turneringsmocken.
        _tournamentRepositoryMock
            .Setup(repository => repository.IsPlayerRegisteredAsync(ExistingTournamentId, ExistingPlayerId))
            // LÄR: true = "spelaren finns redan i anmälningslistan".
            .ReturnsAsync(true);

        // Act
        var actualResult = await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, ExistingPlayerId);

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
        SetupExistingPlayer();

        _tournamentRepositoryMock
            .Setup(repository => repository.IsPlayerRegisteredAsync(ExistingTournamentId, ExistingPlayerId))
            .ReturnsAsync(true);

        // Act
        await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, ExistingPlayerId);

        // Assert
        _tournamentRepositoryMock
            .Verify(repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Never);
    }
}