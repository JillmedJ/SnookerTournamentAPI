using Moq;
using SnookerTournamentAPI.Models;
using Match = SnookerTournamentAPI.Models.Match;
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

    private const int ExistingTournamentId = 3;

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

    private const int ExistingPlayerId = 14;

    private void SetupExistingPlayer()
    {
        var existingPlayer = new Player
        {
            Id = ExistingPlayerId,
            FirstName = "Existing",
            LastName = "Player",
            Email = "existingplayer@example.com"
        };

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(ExistingPlayerId))
            .ReturnsAsync(existingPlayer);
    }

    private static List<Player> CreatePlayers(int count)
    {
        return Enumerable.Range(1, count)
            .Select(id => new Player
            {
                Id = id,
                FirstName = $"Player{id}",
                LastName = $"Test{id}",
                Email = $"player{id}@example.com"
            })
            .ToList();
    }

    // Test 1 (1) · KRAV-03
    // Test case: a player who does not exist cannot be registered
    // Type: Error handling (felhantering) · Negative test (negativt test) · Unit test (enhetstest)
    // Preconditions: tournament 3 exists, the player mock returns null for id 9999
    // Test data: tournamentId 3, nonExistingPlayerId 9999
    // Expected result: PlayerNotFound
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-03")]
    public async Task RegisterPlayerAsync_PlayerDoesNotExist_ReturnsPlayerNotFound()
    {
        // Arrange
        SetupExistingTournament();

        const int nonExistingPlayerId = 9999;

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(nonExistingPlayerId))
            .ReturnsAsync((Player?)null);

        // Act
        var actualResult = await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, nonExistingPlayerId);

        // Assert
        Assert.Equal(RegistrationResult.PlayerNotFound, actualResult);
    }

    // Test 2 (2) · KRAV-03
    // Test case: a registration for a player who does not exist is not saved
    // Type: Error handling (felhantering) · Negative test (negativt test) · Unit test (enhetstest)
    // Preconditions: tournament 3 exists, the player mock returns null for id 9999
    // Test data: tournamentId 3, nonExistingPlayerId 9999
    // Expected result: AddRegistrationAsync is never called (Verify Times.Never)
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-03")]
    public async Task RegisterPlayerAsync_PlayerDoesNotExist_DoesNotAddRegistration()
    {
        // Arrange
        SetupExistingTournament();

        const int nonExistingPlayerId = 9999;

        _playerRepositoryMock
            .Setup(repository => repository.GetByIdAsync(nonExistingPlayerId))
            .ReturnsAsync((Player?)null);

        // Act
        await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, nonExistingPlayerId);

        // Assert
        _tournamentRepositoryMock
            .Verify(repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Never);
    }

    // Test 3 (3) · KRAV-03
    // Test case: a registered player can be registered for a tournament
    // Type: Happy path (positive test) · Unit test (enhetstest)
    // Preconditions: tournament 3 and player 14 exist, the player is not registered for the tournament
    // Test data: tournamentId 3, playerId 14
    // Expected result: Success, and AddRegistrationAsync is called once
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-03")]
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

    // Test 4 (1) · KRAV-04
    // Test case: the same player cannot be registered twice for the same tournament
    // Type: Negative test (negativt test) · Unit test (enhetstest)
    // Preconditions: tournament 3 and player 14 exist, and the player is already registered for the tournament
    // Test data: tournamentId 3, playerId 14
    // Expected result: AlreadyRegistered
    // TDD role: Test-first (drivande) · RED 2ce79d0 → GREEN 9b67d22
    [Fact]
    [Trait("Requirement", "KRAV-04")]
    public async Task RegisterPlayerAsync_PlayerAlreadyRegistered_ReturnsAlreadyRegistered()
    {
        // Arrange
        SetupExistingTournament();
        SetupExistingPlayer();


        _tournamentRepositoryMock
            .Setup(repository => repository.IsPlayerRegisteredAsync(ExistingTournamentId, ExistingPlayerId))
            .ReturnsAsync(true);

        // Act
        var actualResult = await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, ExistingPlayerId);

        // Assert
        Assert.Equal(RegistrationResult.AlreadyRegistered, actualResult);
    }

    // Test 5 (2) · KRAV-04
    // Test case: a duplicate registration is not saved
    // Type: Negative test (negativt test) · Unit test (enhetstest)
    // Preconditions: tournament 3 and player 14 exist, and the player is already registered for the tournament
    // Test data: tournamentId 3, playerId 14
    // Expected result: AddRegistrationAsync is never called (Verify Times.Never)
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-04")]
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

    // Test 6 (3) · KRAV-04
    // Test case: a player registered for another tournament can be registered for this one
    // Type: Edge case (kantfall) · Happy path (positive test) · Unit test (enhetstest)
    // Preconditions: tournament 3 and player 14 exist, the player is registered for tournament 5 but not for tournament 3
    // Test data: tournamentId 3, otherTournamentId 5, playerId 14
    // Expected result: Success, and AddRegistrationAsync is called once
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-04")]
    public async Task RegisterPlayerAsync_PlayerRegisteredInOtherTournament_ReturnsSuccess()
    {
        // Arrange
        const int otherTournamentId = 5;

        SetupExistingTournament();
        SetupExistingPlayer();

        _tournamentRepositoryMock
            .Setup(repository => repository.IsPlayerRegisteredAsync(otherTournamentId, ExistingPlayerId))
            .ReturnsAsync(true);

        _tournamentRepositoryMock
            .Setup(repository => repository.IsPlayerRegisteredAsync(ExistingTournamentId, ExistingPlayerId))
            .ReturnsAsync(false);

        // Act
        var actualResult = await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, ExistingPlayerId);

        // Assert
        Assert.Equal(RegistrationResult.Success, actualResult);

        _tournamentRepositoryMock
            .Verify(
            repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Once);
    }

    // Test 7 (4) · KRAV-03
    // Test case: a player cannot be registered for a tournament that does not exist
    // Type: Error handling (felhantering) · Negative test (negativt test) · Unit test (enhetstest)
    // Preconditions: player 14 exists, the tournament mock returns null for id 9999
    // Test data: nonExistingTournamentId 9999, playerId 14
    // Expected result: TournamentNotFound
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-03")]
    public async Task RegisterPlayerAsync_TournamentDoesNotExist_ReturnsTournamentNotFound()
    {
        // Arrange
        const int nonExistingTournamentId = 9999;

        SetupExistingPlayer();

        _tournamentRepositoryMock
             .Setup(repository => repository.GetByIdAsync(nonExistingTournamentId))
             .ReturnsAsync((Tournament?)null);

        // Act
        var actualResult = await _tournamentService.RegisterPlayerAsync(nonExistingTournamentId, ExistingPlayerId);

        // Assert
        Assert.Equal(RegistrationResult.TournamentNotFound, actualResult);
    }

    // Test 8 (5) · KRAV-03
    // Test case: a registration for a tournament that does not exist is not saved
    // Type: Error handling (felhantering) · Negative test (negativt test) · Unit test (enhetstest)
    // Preconditions: player 14 exists, the tournament mock returns null for id 9999
    // Test data: nonExistingTournamentId 9999, playerId 14
    // Expected result: AddRegistrationAsync is never called (Verify Times.Never)
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-03")]
    public async Task RegisterPlayerAsync_TournamentDoesNotExist_DoesNotAddRegistration()
    {
        // Arrange
        const int nonExistingTournamentId = 9999;

        SetupExistingPlayer();

        _tournamentRepositoryMock
            .Setup(repository => repository.GetByIdAsync(nonExistingTournamentId))
            .ReturnsAsync((Tournament?)null);

        // Act
        await _tournamentService.RegisterPlayerAsync(nonExistingTournamentId, ExistingPlayerId);

        // Assert
        _tournamentRepositoryMock
            .Verify(repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Never);
    }

    // Test 9 (1) · KRAV-05
    // Test case: a player cannot be registered when the tournament already has 16 players
    // Type: Negative test (negativt test) · Boundary value (gränsvärde, 17 = first value above the limit) · Unit test (enhetstest)
    // Preconditions: tournament 3 and player 14 exist, the tournament has 16 registrations
    // Test data: registration count 16
    // Expected result: TournamentFull
    // TDD role: Test-first (drivande) · RED f4b0b93 → GREEN ec18dc7
    [Fact]
    [Trait("Requirement", "KRAV-05")]
    public async Task RegisterPlayerAsync_TournamentIsFull_ReturnsTournamentFull()
    {
        // Arrange
        const int maxParticipants = 16;

        SetupExistingTournament();
        SetupExistingPlayer();

        _tournamentRepositoryMock
            .Setup(repository => repository.GetRegistrationCountAsync(ExistingTournamentId))
            .ReturnsAsync(maxParticipants);

        // Act
        var actualResult = await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, ExistingPlayerId);

        // Assert
        Assert.Equal(RegistrationResult.TournamentFull, actualResult);
    }

    // Test 10 (2) · KRAV-05
    // Test case: the sixteenth player can be registered
    // Type: Happy path (positive test) · Boundary value (gränsvärde, 16 = last allowed) · Unit test (enhetstest)
    // Preconditions: tournament 3 and player 14 exist, the tournament has 15 registrations
    // Test data: registration count 15
    // Expected result: Success, and AddRegistrationAsync is called once
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-05")]
    public async Task RegisterPlayerAsync_OneSpotLeftInTournament_ReturnsSuccess()
    {
        // Arrange
        const int registrationWithOneSpotLeft = 15;

        SetupExistingTournament();
        SetupExistingPlayer();

        _tournamentRepositoryMock
            .Setup(repository => repository.GetRegistrationCountAsync(ExistingTournamentId))
            .ReturnsAsync(registrationWithOneSpotLeft);

        // Act
        var actualResult = await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, ExistingPlayerId);

        // Assert
        Assert.Equal(RegistrationResult.Success, actualResult);

        _tournamentRepositoryMock
            .Verify(repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Once);
    }

    // Test 11 (3) · KRAV-05
    // Test case: a registration for a full tournament is not saved
    // Type: Negative test (negativt test) · Boundary value (gränsvärde, 17) · Unit test (enhetstest)
    // Preconditions: tournament 3 and player 14 exist, the tournament has 16 registrations
    // Test data: registration count 16
    // Expected result: AddRegistrationAsync is never called (Verify Times.Never)
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-05")]
    public async Task RegisterPlayerAsync_TournamentIsFull_DoesNotAddRegistration()
    {
        // Arrange
        const int maxParticipants = 16;

        SetupExistingTournament();
        SetupExistingPlayer();

        _tournamentRepositoryMock
            .Setup(repository => repository.GetRegistrationCountAsync(ExistingTournamentId))
            .ReturnsAsync(maxParticipants);

        // Act
        await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, ExistingPlayerId);

        // Assert
        _tournamentRepositoryMock.Verify(
            repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Never);
    }

    // Test 12 (1) · KRAV-06
    // Test case: the players registered for a tournament can be retrieved
    // Type: Happy path (positive test) · Unit test (enhetstest)
    // Preconditions: the repository mock returns two players for tournament 3
    // Test data: two players, existingplayer@example.com and secondplayer@example.com
    // Expected result: the same list as the mock returned
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-06")]
    public async Task GetPlayersAsync_PlayersRegistered_ReturnsPlayers()
    {
        // Arrange
        var expectedPlayers = new List<Player>
        {
            new Player
            {
                Id = 14, FirstName = "Existing",
                LastName = "Player",
                Email = "existingplayer@example.com"
            },
            new Player
            {
                Id = 15, FirstName = "Second",
                LastName = "Player",
                Email = "secondplayer@example.com"
            },
        };

        _tournamentRepositoryMock
            .Setup(repository => repository.GetPlayersAsync(ExistingTournamentId))
            .ReturnsAsync(expectedPlayers);

        // Act
        var actualPlayers = await _tournamentService.GetPlayersAsync(ExistingTournamentId);

        // Assert
        Assert.Equal(expectedPlayers, actualPlayers);
    }

    // Test 13 (2) · KRAV-06
    // Test case: a tournament without players returns an empty list, not null
    // Type: Boundary value (gränsvärde, 0 players) · Unit test (enhetstest)
    // Preconditions: the repository mock returns an empty list for tournament 3
    // Test data: tournamentId 3
    // Expected result: an empty list (Assert.Empty)
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-06")]
    public async Task GetPlayersAsync_NoPlayersRegistered_ReturnsEmptyList()
    {
        // Arrange
        _tournamentRepositoryMock
            .Setup(repository => repository.GetPlayersAsync(ExistingTournamentId))
            .ReturnsAsync(new List<Player>());

        // Act
        var actualPlayers = await _tournamentService.GetPlayersAsync(ExistingTournamentId);

        // Assert
        Assert.Empty(actualPlayers);
    }

    // Test 14 (test 1 och test 2 för KRAV-07 blev ett test via Theory => (1)) · KRAV-07
    // Test case: a draw is rejected when there are too few players or an odd number of players
    // Type: Negative test (negativt test) · Equivalence Partitioning + Boundary Value Analysis (7 = just below the limit) · Unit test (enhetstest)
    // Preconditions: the tournament has the given number of players
    // Test data: 6 and 7 (too few), 9 and 11 (at least 8, but odd)
    // Expected result: NotEnoughPlayers for 6 and 7, OddNumberOfPlayers for 9 and 11
    // TDD role: REFACTOR of two test-first tests · RED 7108cd1 → GREEN d9caa05 (too few) · RED 0d9f139 → GREEN ffedd27 (odd)
    [Theory]
    [Trait("Requirement", "KRAV-07")]
    [InlineData(6, DrawStatus.NotEnoughPlayers)]
    [InlineData(7, DrawStatus.NotEnoughPlayers)]
    [InlineData(9, DrawStatus.OddNumberOfPlayers)]
    [InlineData(11, DrawStatus.OddNumberOfPlayers)]
    public async Task DrawMatchesAsync_InvalidNumberOfPlayers_ReturnsExpectedStatus(
        int numberOfPlayers, DrawStatus expectedStatus)
    {
        // Arrange
        var players = CreatePlayers(numberOfPlayers);

        _tournamentRepositoryMock
            .Setup(repository => repository.GetPlayersAsync(ExistingTournamentId))
            .ReturnsAsync(players);

        // Act
        var actualResult = await _tournamentService.DrawMatchesAsync(ExistingTournamentId);

        // Assert
        Assert.Equal(expectedStatus, actualResult.Status);
    }

    // Test 16 (3) · KRAV-07
    // Test case: a draw with 8 players returns four matches
    // Type: Happy path (positive test) · Boundary value (gränsvärde, 8 = lowest allowed) · Unit test (enhetstest)
    // Preconditions: the tournament has 8 players
    // Test data: 8 players from CreatePlayers(8)
    // Expected result: Success, 4 matches, and AddMatchesAsync is called once
    // TDD role: Test-first (drivande) · RED bdb4413 → GREEN 5c6cc70 (fix b20f546)
    [Fact]
    [Trait("Requirement", "KRAV-07")]
    public async Task DrawMatchesAsync_EightPlayers_ReturnsFourMatches()
    {
        // Arrange
        var players = CreatePlayers(8);

        _tournamentRepositoryMock
            .Setup(repository => repository.GetPlayersAsync(ExistingTournamentId))
            .ReturnsAsync(players);

        // Act
        var actualResult = await _tournamentService.DrawMatchesAsync(ExistingTournamentId);

        // Assert
        Assert.Equal(DrawStatus.Success, actualResult.Status);

        Assert.Equal(4, actualResult.Matches.Count);

        _tournamentRepositoryMock
            .Verify(repository => repository.AddMatchesAsync(It.IsAny<List<Match>>()),
            Times.Once);
    }

    // Test 17 (4) · KRAV-07
    // Test case: every player is in exactly one match, never against themselves
    // Type: Happy path (positive test) · Unit test (enhetstest)
    // Preconditions: the tournament has 8 players
    // Test data: 8 players with id 1–8 from CreatePlayers(8)
    // Expected result: the sorted player ids in the matches are 1–8 (no duplicates, nobody missing)
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-07")]
    public async Task DrawMatchesAsync_EightPlayers_EachPlayerInExactlyOneMatch()
    {
        // Arrange
        var players = CreatePlayers(8);

        _tournamentRepositoryMock
            .Setup(repository => repository.GetPlayersAsync(ExistingTournamentId))
            .ReturnsAsync(players);

        // Act
        var actualResult = await _tournamentService.DrawMatchesAsync(ExistingTournamentId);

        // Assert
        var actualPlayerIds = actualResult.Matches
            .SelectMany(match => new int[] { match.Player1Id, match.Player2Id })
            .OrderBy(id => id)
            .ToList();

        var expectedPlayerIds = players
            .Select(player => player.Id)
            .ToList();

        Assert.Equal(expectedPlayerIds, actualPlayerIds);
    }

    // Test 18 (5) · KRAV-07
    // Test case: a rejected draw (too few players or an odd number of players) is not saved
    // Type: Negative test (negativt test) · Equivalence Partitioning + Boundary Value Analysis (7 = just below the limit) · Unit test (enhetstest)
    // Preconditions: the tournament has the given number of players
    // Test data: 6 and 7 (too few), 9 and 11 (at least 8, but odd)
    // Expected result: AddMatchesAsync is never called (Verify Times.Never)
    // TDD role: REFACTOR of two regression tests (skyddande) · verified with deliberate bug
    [Theory]
    [Trait("Requirement", "KRAV-07")]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(9)]
    [InlineData(11)]
    public async Task DrawMatchesAsync_InvalidNumberOfPlayers_DoesNotAddMatches(int numberOfPlayers)
    {
        // Arrange
        var players = CreatePlayers(numberOfPlayers);

        _tournamentRepositoryMock
            .Setup(repository => repository.GetPlayersAsync(ExistingTournamentId))
            .ReturnsAsync(players);

        // Act
        await _tournamentService.DrawMatchesAsync(ExistingTournamentId);

        // Assert
        _tournamentRepositoryMock
            .Verify(repository => repository.AddMatchesAsync(It.IsAny<List<Match>>()),
            Times.Never);
    }
}