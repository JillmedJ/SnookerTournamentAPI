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
        var actualResult = await _tournamentService.RegisterPlayerAsync(existingTournamentId, nonExistingPlayerId);

        // Assert
        Assert.Equal(RegistrationResult.PlayerNotFound, actualResult);
    }
}