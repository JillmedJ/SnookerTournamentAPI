using Moq;
using SnookerTournamentAPI.Models;
// LÄR: alias. Både Moq och Models har en klass som heter Match. Här bestäms att "Match" betyder vår modell, inte Moqens.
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

    // LÄR: skapar en lista med "count" påhittade spelare, id 1, 2, 3 … upp till x (ex i test 13 x=6)
    // LÄR: linq gör om varje tal till en spelare
    // LÄR: iom static så använder inte metoden något fält och därmed inte heller några mockar, utan bara sin egen paramater 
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

    // Test 7
    // KRAV-03: En spelare kan inte anmälas till en turnering som inte finns.
    [Fact]
    public async Task RegisterPlayerAsync_TournamentDoesNotExist_ReturnsTournamentNotFound()
    {
        // Arrange
        // LÄR: 9999 = vår regel för ett id som inte finns.
        const int nonExistingTournamentId = 9999;

        // LÄR: spelaren finns, så att turneringen är det ENDA som saknas (en anledning att fallera).
        SetupExistingPlayer();

        // LÄR: turneringen finns inte. null hade varit standardsvaret ändå, men här är det poängen, så det skrivs ut.
        // LÄR: (Tournament?) behövs, annars vet C# inte vilken typ null ska ha (samma som (Player?)null i test 1).
        _tournamentRepositoryMock
             .Setup(repository => repository.GetByIdAsync(nonExistingTournamentId))
             .ReturnsAsync((Tournament?)null);

        // Act
        // LÄR: turneringen först (finns inte), spelaren sedan (finns). Samma ordning som i metodens signatur. Från servicen kommer ett svar i form av RegistrationsResult (enums)
        var actualResult = await _tournamentService.RegisterPlayerAsync(nonExistingTournamentId, ExistingPlayerId);

        // Assert
        // LÄR: bara resultatet. Det som händer efter return (spelare, anmälan) hör inte till det här testet.
        Assert.Equal(RegistrationResult.TournamentNotFound, actualResult);
    }

    // Test 8
    // KRAV-03: En anmälan till en turnering som inte finns sparas inte.
    [Fact]
    public async Task RegisterPlayerAsync_TournamentDoesNotExist_DoesNotAddRegistration()
    {
        // Arrange
        // LÄR: samma Arrange som test 7. Spelaren finns, turneringen finns inte.
        const int nonExistingTournamentId = 9999;

        SetupExistingPlayer();

        _tournamentRepositoryMock
            .Setup(repository => repository.GetByIdAsync(nonExistingTournamentId))
            .ReturnsAsync((Tournament?)null);

        // Act
        // LÄR: svaret behövs inte. Beviset finns i mocken, som minns alla anrop.
        await _tournamentService.RegisterPlayerAsync(nonExistingTournamentId, ExistingPlayerId);

        // Assert
        // LÄR: ingen anmälan får sparas till en turnering som inte finns.
        _tournamentRepositoryMock
            .Verify(repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Never);
    }

    // Test 9
    // KRAV-05: En turnering kan ha max 16 deltagare.
    [Fact]
    public async Task RegisterPlayerAsync_TournamentIsFull_ReturnsTournamentFull()
    {
        // Arrange
        // LÄR: gränsen från kravet. Den ligger i testet, så att testet visar vad som är "fullt".
        const int maxParticipants = 16;

        // LÄR: turneringen och spelaren finns. Spelaren är inte anmäld (ingen Setup → false), så flödet kommer förbi KRAV-04.
        SetupExistingTournament();
        SetupExistingPlayer();

        // LÄR: turneringen har redan 16 anmälda. Svaret är ett tal (int), inte bool.
        _tournamentRepositoryMock
            .Setup(repository => repository.GetRegistrationCountAsync(ExistingTournamentId))
            .ReturnsAsync(maxParticipants);

        // Act
        // LÄR: spelare nummer 17 försöker anmäla sig.
        var actualResult = await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, ExistingPlayerId);

        // Assert
        // LÄR: kravet säger max 16, så nummer 17 ska stoppas.
        Assert.Equal(RegistrationResult.TournamentFull, actualResult);
    }

    // Test 10
    // KRAV-05: Den sextonde spelaren kan anmälas.
    [Fact]
    public async Task RegisterPlayerAsync_OneSpotLeftInTournament_ReturnsSuccess()
    {
        // Arrange
        // LÄR: 15 anmälda = en plats kvar. Gränsvärdet precis under "fullt".
        const int registrationWithOneSpotLeft = 15;

        SetupExistingTournament();
        SetupExistingPlayer();

        _tournamentRepositoryMock
            .Setup(repository => repository.GetRegistrationCountAsync(ExistingTournamentId))
            .ReturnsAsync(registrationWithOneSpotLeft);

        // Act
        // LÄR: spelare nummer 16 försöker anmäla sig.
        // LÄR: min förutsägelse: 15 >= 16 är falskt → servicen sparar → actualResult = Success, AddRegistrationAsync 1 gång.
        var actualResult = await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, ExistingPlayerId);

        // Assert
        // LÄR: den sextonde spelaren släpps in…
        Assert.Equal(RegistrationResult.Success, actualResult);

        // LÄR: … och anmälan sparas, en gång (lyckat fall = svar + Verify i samma test).
        _tournamentRepositoryMock
            .Verify(repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Once);
    }

    // Test 11
    // KRAV-05: En anmälan till en full turnering sparas inte.
    [Fact]
    public async Task RegisterPlayerAsync_TournamentIsFull_DoesNotAddRegistration()
    {
        // Arrange
        // LÄR: samma Arrange som test 9. Turneringen har redan 16 anmälda.
        const int maxParticipants = 16;

        SetupExistingTournament();
        SetupExistingPlayer();

        _tournamentRepositoryMock
            .Setup(repository => repository.GetRegistrationCountAsync(ExistingTournamentId))
            .ReturnsAsync(maxParticipants);

        // Act
        // LÄR: svaret behövs inte. Beviset finns i mocken, som minns alla anrop.
        await _tournamentService.RegisterPlayerAsync(ExistingTournamentId, ExistingPlayerId);

        // Assert
        // LÄR: spelare nummer 17 får inte sparas.
        _tournamentRepositoryMock.Verify(
            repository => repository.AddRegistrationAsync(It.IsAny<TournamentRegistration>()),
            Times.Never);
    }

    // Test 12
    // KRAV-06: Deltagarna i en turnering kan hämtas.
    [Fact]
    public async Task GetPlayersAsync_PlayersRegistered_ReturnsPlayers()
    {
        // Arrange
        // LÄR: två anmälda spelare. Repositoryt (mocken) svarar med dem, servicen ska skicka vidare samma lista.
        var expectedPlayers = new List<Player>
        {
            new Player
            {
                Id = 14, FirstName = "TestFirstName",
                 LastName = "TestLastName",
                 Email = "existingplayer@example.com"
            },
            new Player
            {
                Id = 15, FirstName = "SecondFirstName",
                LastName = "SecondLastName",
                Email = "secondplayer@example.com"
            },
        };

        // LÄR: ingen SetupExistingTournament() behövs. GetPlayersAsync frågar inte efter turneringen (se kopplingsbilden).
        _tournamentRepositoryMock
            .Setup(repository => repository.GetPlayersAsync(ExistingTournamentId))
            .ReturnsAsync(expectedPlayers);

        // Act
        // LÄR: GetPlayersAsync returnerar List<Player>, inte ett RegistrationResult.
        var actualPlayers = await _tournamentService.GetPlayersAsync(ExistingTournamentId);

        // Assert
        // LÄR: Equal på listor jämför element för element. Samma spelare i samma ordning som mocken gav.
        Assert.Equal(expectedPlayers, actualPlayers);
    }

    // Test 13
    [Fact]
    public async Task GetPlayersAsync_NoPlayersRegistered_ReturnsEmptyList()
    {
        // Arrange
        // LÄR: mocken svarar med en tom lista, vilket inte är samma sak som null.
        _tournamentRepositoryMock
            .Setup(repository => repository.GetPlayersAsync(ExistingTournamentId))
            .ReturnsAsync(new List<Player>());

        // Act
        var actualPlayers = await _tournamentService.GetPlayersAsync(ExistingTournamentId);

        // Assert
        // LÄR: Assert.Empty kontrollerar att listan finns men saknar element. Den fallerar också om listan är null.
        Assert.Empty(actualPlayers);
    }

    // Test 14 (1)
    // KRAV-07: Lottning kräver minst 8 spelare.
    [Fact]
    public async Task DrawMatchesAsync_TooFewPlayers_ReturnsNotEnoughPlayers()
    {
        // Arrange
        // LÄR: 6 = jämnt men för få. Bara en regel bryts (en anledning att fallera).
        var players = CreatePlayers(6);

        _tournamentRepositoryMock
            .Setup(repository => repository.GetPlayersAsync(ExistingTournamentId))
            .ReturnsAsync(players);

        // Act
        // LÄR: result är ett DrawResult, alltså ett paket med Status och Matches.
        var actualResult = await _tournamentService.DrawMatchesAsync(ExistingTournamentId);

        // Assert
        // LÄR: vi kontrollerar en egenskap i paketet, Status.
        Assert.Equal(DrawStatus.NotEnoughPlayers, actualResult.Status);
    }

    // Test 15 (2)
    // KRAV-07: Lottning kräver ett jämnt antal spelare.
    [Fact]
    public async Task DrawMatchesAsync_OddNumberOfPlayers_ReturnsOddNumberOfPlayers()
    {
        // Arrange
        // LÄR: 9 = minst 8 men udda. Bara jämnt-regeln bryts.
        var players = CreatePlayers(9);

        _tournamentRepositoryMock
            .Setup(repository => repository.GetPlayersAsync(ExistingTournamentId))
            .ReturnsAsync(players);

        // Act
        var actualResult = await _tournamentService.DrawMatchesAsync(ExistingTournamentId);

        // Assert
        Assert.Equal(DrawStatus.OddNumberOfPlayers, actualResult.Status);
    }

    // Test 16 (3)
    // KRAV-07: Lottning med 8 spelare ger 4 matcher.
    [Fact]
    public async Task DrawMatchesAsync_EightPlayers_ReturnsFourMatches()
    {
        // Arrange
        // LÄR: 8 = minst 8 och jämnt. Båda reglerna uppfylls.
        var players = CreatePlayers(8);

        _tournamentRepositoryMock
            .Setup(repository => repository.GetPlayersAsync(ExistingTournamentId))
            .ReturnsAsync(players);

        // Act
        var actualResult = await _tournamentService.DrawMatchesAsync(ExistingTournamentId);

        // Assert
        // LÄR: lyckat fall = flera kontroller av samma händelse (godkänd, rätt antal, sparad).
        Assert.Equal(DrawStatus.Success, actualResult.Status);

        // LÄR: Count är en egenskap på listan, inga parenteser. 8 spelare / 2 = 4 matcher.
        Assert.Equal(4, actualResult.Matches.Count);

        // LÄR: It.IsAny<List<Match>>(), samma typ som parametern i AddMatchesAsync (se interfacet).
        _tournamentRepositoryMock
            .Verify(repository => repository.AddMatchesAsync(It.IsAny<List<Match>>()),
            Times.Once);
    }

    // Test 17 (4)
    // KRAV-07: Inte mot sig själv och inte med någon annan spelare också
    [Fact]
    public async Task DrawMatchesAsync_EightPlayers_EachPlayerInExactlyOneMatch()
    {
        // Arrange
        // LÄR: samma situation som test 16, men en annan sak kontrolleras.
        var players = CreatePlayers(8);

        _tournamentRepositoryMock
            .Setup(repository => repository.GetPlayersAsync(ExistingTournamentId))
            .ReturnsAsync(players);

        // Act
        var actualResult = await _tournamentService.DrawMatchesAsync(ExistingTournamentId);

        // Assert
        // LÄR: steg 1 och 2, plocka ut båda id:na ur varje match (8 id) och sortera dem.
        var actualPlayerIds = actualResult.Matches
            .SelectMany(match => new int[] { match.Player1Id, match.Player2Id })
            .OrderBy(id => id)
            .ToList();

        // LÄR: det vi skickade in, alltså 1, 2, 3 … 8.
        var expectedPlayerIds = players
            .Select(player => player.Id)
            .ToList();

        // LÄR: steg 3, jämför plats för plats. En dubblett eller en saknad spelare → rött.
        Assert.Equal(expectedPlayerIds, actualPlayerIds);
    }

    // Test 18 (5)
    // KRAV-07: En nekad lottning (för få spelare) sparas inte.
    [Fact]
    public async Task DrawMatchesAsync_TooFewPlayers_DoesNotAddMatches()
    {
        // Arrange
        // LÄR: samma situation som test 14, tvillingen kontrollerar sparandet.
        var players = CreatePlayers(6);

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

    // Test 19 (6)
    // KRAV-07: En nekad lottning (udda antal) sparas inte.
    [Fact]
    public async Task DrawMatchesAsync_OddNumberOfPlayers_DoesNotAddMatches()
    {
        // Arrange
        // LÄR: 9 = minst 8 men udda. Bara regeln om jämnt antal bryts.
        var players = CreatePlayers(9);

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