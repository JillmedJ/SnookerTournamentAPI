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

    // Test 6
    // KRAV-04: En spelare som är anmäld till en turnering kan anmälas till en annan.
    [Fact]
    public async Task RegisterPlayerAsync_PlayerRegisteredInOtherTournament_ReturnsSuccess()
    {
        // Arrange
        // LÄR: id för turnering A, där spelaren redan är anmäld. Den behöver ingen GetByIdAsync, servicen hämtar bara turneringen vi anmäler till.
        const int otherTournamentId = 5;

        // LÄR: turnering B (id 3, den vi anmäler till) och spelaren finns.
        SetupExistingTournament();
        SetupExistingPlayer();

        // LÄR: spelaren är anmäld till A.
        _tournamentRepositoryMock
            .Setup(repository => repository.IsPlayerRegisteredAsync(otherTournamentId, ExistingPlayerId))
            .ReturnsAsync(true);

        // LÄR: men inte till B. false hade varit standardsvaret ändå, men här är "inte anmäld till B" halva poängen, så det skrivs ut.
        _tournamentRepositoryMock
            .Setup(repository => repository.IsPlayerRegisteredAsync(ExistingTournamentId, ExistingPlayerId))
            .ReturnsAsync(false);

        // Act
        // LÄR: vi anmäler till turnering B (id 3). Spelaren är redan anmäld till A (id 5), men det ska inte spela någon roll.
        var actualResult = await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, ExistingPlayerId);

        // Assert
        // LÄR: servicens svar. Anmälan till B lyckades.
        Assert.Equal(RegistrationResult.Success, actualResult);

        // LÄR: och den sparades verkligen, en gång. Svaret ensamt räcker inte (se test 3).
        _tournamentRepositoryMock
            .Verify(
            repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Once);
    }
}