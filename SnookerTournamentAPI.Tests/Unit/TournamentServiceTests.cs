using Moq;
using SnookerTournamentAPI.Models;
using SnookerTournamentAPI.Repositories;
using SnookerTournamentAPI.Services;
using SnookerTournamentAPI.Services.Results;
using System.Numerics;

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

    // Test 1
    // KRAV-03: En spelare som inte finns kan inte anmälas.
    [Fact]
    public async Task RegisterPlayerAsync_PlayerDoesNotExist_ReturnsPlayerNotFound()
    {
        //Arrange
        const int existingTournamentId = 3;
        const int nonExistingPlayerId = 9999;

        var existingTournament = new Tournament
        {
            Id = existingTournamentId,
            Name = "Enköpingsturneringen"
        };

        _tournamentRepositoryMock
            .Setup(repository => repository.GetByIdAsync(existingTournamentId))
            .ReturnsAsync(existingTournament);

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(nonExistingPlayerId))
            .ReturnsAsync((Player?)null);

        // Act
        // LÄR: actualResult är alltså variabeln som svaret sparas i och vi behöver svaret, eftersom Assert kontrollerar det (jämfört med test (2) nedan)
        var actualResult = await _tournamentService.RegisterPlayerAsync(existingTournamentId, nonExistingPlayerId);

        // Assert
        Assert.Equal(RegistrationResult.PlayerNotFound, actualResult);
    }

    // Test 2
    // KRAV-03: En spelare som inte finns får inte sparas som anmäld.
    [Fact]
    public async Task RegisterPlayerAsync_PlayerDoesNotExist_DoesNotAddRegistration()
    {
        // Arrange
        const int existingTournamentId = 3;
        const int nonExistingPlayerId = 9999;

        var existingTournament = new Tournament
        {
            Id = existingTournamentId,
            Name = "Enköpingsturneringen"
        };

        _tournamentRepositoryMock
            .Setup(repository => repository.GetByIdAsync(existingTournamentId))
            .ReturnsAsync(existingTournament);

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(nonExistingPlayerId))
            .ReturnsAsync((Player?)null);

        // Act
        // LÄR: Svaret behövs inte och sparas därför inte i en variabel.
        // LÄR: Beviset finns i mocken, som minns alla anrop den har fått. Verify kontrollerar dem i Assert.
        await _tournamentService.RegisterPlayerAsync(existingTournamentId, nonExistingPlayerId);

        // Assert
        _tournamentRepositoryMock.Verify(
            repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Never);
    }

    // Test 3
    // KRAV-03: En registrerad spelare kan anmälas.
    [Fact]
    public async Task RegisterPlayerAsync_RegisteredPlayer_ReturnsSuccess()
    {
        // Arrange
        const int existingTournamentId = 3;

        const int existingPlayerId = 14;

        var existingTournament = new Tournament
        {
            Id = existingTournamentId,
            Name = "Enköpingsturneringen"
        };

        var existingPlayer = new Player
        {
            Id = existingPlayerId,
            FirstName = "TestFirstName",
            LastName = "TestLastName",
            Email = "existingplayer@example.com"
        };

        _tournamentRepositoryMock
            .Setup(repository => repository.GetByIdAsync(existingTournamentId))
            .ReturnsAsync(existingTournament);

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(existingPlayerId))
            .ReturnsAsync(existingPlayer);

        // Act
        var actualResult = await _tournamentService.RegisterPlayerAsync(existingTournamentId, existingPlayerId);

        // Assert
        Assert.Equal(RegistrationResult.Success, actualResult);

        _tournamentRepositoryMock.Verify(
            repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Once);
    }
}