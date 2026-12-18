using Azure;
using SnookerTournamentAPI.Models;      // LÄR: Player
using System.Net;                       // LÄR: HttpStatusCode
using System.Net.Http.Json;             // LÄR: PostAsJsonAsync, ReadFromJsonAsync

namespace SnookerTournamentAPI.Tests.Integration;


// LÄR: samma collection som PlayersIntegrationTests → klasserna körs efter varandra (delad testdatabas)
[Collection("Integration")]
public class TournamentsIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _testWebApplicationFactory;
    private readonly HttpClient _httpClient;

    public TournamentsIntegrationTests(TestWebApplicationFactory testWebApplicationFactory)
    { 
        _testWebApplicationFactory = testWebApplicationFactory;
        _httpClient = testWebApplicationFactory.CreateClient();
        _testWebApplicationFactory.ResetDatabase(); // LÄR: känt läge före varje test (metoden i fabriken)
    }

    // LÄR: hjälpmetod – skapar en spelare via API:t och returnerar databasens id
    private async Task<int> CreatePlayerAsync(string firstName, string lastName, string email)
    {
        // LÄR: objektinitierare { } – Player har ingen konstruktor med parametrar
        var newPlayer = new Player
        {
            FirstName = firstName,   // LÄR: vänster = egenskapen i Player, höger = parametern som kom in
            LastName = lastName,
            Email = email

        };

        var response = await _httpClient.PostAsJsonAsync("/api/Players", newPlayer);
        response.EnsureSuccessStatusCode(); // LÄR: guard – stoppar här om spelaren inte skapades

        // LÄR: läs spelaren som API:t sparade – den har fått id av databasen
        var createdPlayer = await response.Content.ReadFromJsonAsync<Player>();

        return createdPlayer!.Id; // LÄR: ! = "jag lovar att den inte är null" (guard ovan har redan kollat svaret)
    }

    // LÄR: hjälpmetod – anmäler en spelare till en turnering via API:t och lämnar tillbaka hela svaret
    // LÄR: ingen guard här inne – i Act VILL vi kunna få 409, så testet bestämmer själv vad som ska kontrolleras
    private async Task<HttpResponseMessage> PostRegistrationAsync(int tournamentId, int playerId)
    {
        return await _httpClient.PostAsJsonAsync($"/api/Tournaments/{tournamentId}/registrations", playerId);
    }

    // LÄR: syntax: async Task (utan <…>)	betyder: Metoden väntar på saker men lämnar inte tillbaka något. Det är void för asynkrona metoder
    private async Task RegisterNewPlayersAsync(int tournamentId, int count)
    {
        for (var i = 1; i <= count; i++)
        {
            var playerId = await CreatePlayerAsync(
                $"Player{i}", "Registered", $"player{i}@example.com"); // LÄR: i i e - posten → unik adress(KRAV-01)

            var registration = await PostRegistrationAsync(tournamentId, playerId);
            registration.EnsureSuccessStatusCode(); // LÄR: guard – varje anmälan i förutsättningen MÅSTE lyckas
        }
    }

    // Integrationstest 3 · KRAV-04
    // Test case: the same player cannot be registered twice for the same tournament
    // Endpoint: POST /api/Tournaments/{id}/registrations
    // LÄR: type handlar om vad testet prövar. negativt test stoppar med flit
    // Type: Negative test (negativt test) · Integration test (integrationstest)
    // Preconditions: one tournament and one player exist, and the player is already registered for the tournament
    // Test data: tournament "Test Open", player Registered Player (registered@example.com)
    // Expected result: 409 Conflict "Spelaren är redan anmäld."
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-04")]
    public async Task RegisterPlayerAsync_PlayerAlreadyRegisteredInActualTournament_ReturnsAlreadyRegistered()
    {
        // Arrange
        // förutsättning 1 – via DbContext (vägskäl 11)
        var tournamentId = _testWebApplicationFactory.CreateTournament("Test Open");
        // förutsättning 2 – via API:t
        var playerId = await CreatePlayerAsync("Registered", "Player", "registered@example.com"); // LÄR: $"…{x}…" = stränginterpolering, id:t hamnar i URL:en (route)

        var firstRegistration = await PostRegistrationAsync(tournamentId, playerId); // LÄR: body = bara talet, eftersom controllern tar [FromBody] int playerId

        firstRegistration.EnsureSuccessStatusCode(); // LÄR: guard – förutsättning 3 måste ha lyckats

        // Act
        var response = await PostRegistrationAsync(tournamentId, playerId); // LÄR: SAMMA spelare, SAMMA turnering, andra gången

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); // LÄR: förväntat först, faktiskt sedan

        var message = await response.Content.ReadAsStringAsync(); // LÄR: svarets body som text
        Assert.Contains("redan anmäld", message);                // LÄR: 409 kan också betyda "full" – texten visar att det är RÄTT skäl
    }

    // Integrationstest 4 · KRAV-05
    // Test case: a player cannot be registered when the tournament already has 16 players
    // Endpoint: POST /api/Tournaments/{id}/registrations
    // Type: Negative test (negativt test) · Boundary value (gränsvärde, 17 = first value above the limit) · Integration test (integrationstest)
    // Preconditions: one tournament with 16 registered players, and one more player who exists but is not registered
    // Test data: tournament "Full Open", players player1@example.com – player16@example.com, extra player extra@example.com
    // Expected result: 409 Conflict "Turneringen är full."
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-05")]
    public async Task PostRegistration_TournamentIsFull_ReturnsConflict()
    {
        // Arrange
        const int maxParticipants = 16;

        var tournamentId = _testWebApplicationFactory.CreateTournament("Full Open");

        await RegisterNewPlayersAsync(tournamentId, maxParticipants);   // LÄR: fyller turneringen med 16 spelare

        var extraPlayerId = await CreatePlayerAsync("Extra", "Player", "extra@example.com");   // LÄR: finns, men är inte anmäld

        // Act
        var response = await PostRegistrationAsync(tournamentId, extraPlayerId); // LÄR: spelare nr 17

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var message = await response.Content.ReadAsStringAsync(); // LÄR: svarets body som text
        Assert.Contains("Turneringen är full", message);  // LÄR: rätt ANLEDNING – inte "redan anmäld", som också ger 409
    }

    // Integrationstest 5 · KRAV-06
    // Test case: the players registered for a tournament can be retrieved, and only those players
    // Endpoint: GET /api/Tournaments/{id}/players
    // Type: Happy path (positive test) · Integration test (integrationstest)
    // Preconditions: two tournaments exist, with one registered player each
    // Test data: tournament "Test Open" with registered@example.com, tournament "Other Open" with other@example.com
    // Expected result: 200 OK, the list contains registered@example.com but not other@example.com
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-06")]
    public async Task GetPlayers_PlayersRegistered_ReturnsOnlyPlayersInTournament()
    {
        // Arrange
        var tournamentId = _testWebApplicationFactory.CreateTournament("Test Open");
        var otherTournamentId = _testWebApplicationFactory.CreateTournament("Other Open");   // LÄR: en andra turnering → prövar filtret

        var registeredPlayerId = await CreatePlayerAsync("Registered", "Player", "registered@example.com");
        var otherPlayerId = await CreatePlayerAsync("Other", "Player", "other@example.com");

        (await PostRegistrationAsync(tournamentId, registeredPlayerId)).EnsureSuccessStatusCode();     // LÄR: guard direkt på svaret
        (await PostRegistrationAsync(otherTournamentId, otherPlayerId)).EnsureSuccessStatusCode();

        // Act
        var response = await _httpClient.GetAsync($"/api/Tournaments/{tournamentId}/players");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var players = await response.Content.ReadFromJsonAsync<List<Player>>();   // LÄR: JSON-lista → List<Player> alltså en lista med Players blir en Json-lista
        var emails = players!.Select(player => player.Email).ToList();          // LÄR: plocka ut bara e-posten (LINQ)

        Assert.Contains("registered@example.com", emails);      // LÄR: rätt spelare finns med
        Assert.DoesNotContain("other@example.com", emails);     // LÄR: fel turnerings spelare finns INTE med
    }

    // Integrationstest 6 · KRAV-07
    // Test case: a draw with 8 registered players returns four matches
    // Endpoint: POST /api/Tournaments/{id}/draw
    // Type: Happy path (positive test) · Boundary value (gränsvärde, 8 = lowest allowed) · Integration test (integrationstest)
    // Preconditions: one tournament with 8 registered players
    // Test data: tournament "Draw Open", players player1@example.com – player8@example.com
    // Expected result: 200 OK with 4 matches
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-07")]
    public async Task PostDraw_EightPlayers_ReturnsFourMatches()
    {
        // Arrange
        var tournamentId = _testWebApplicationFactory.CreateTournament("Draw Open");
        await RegisterNewPlayersAsync(tournamentId, 8);

        // Act
        var response = await _httpClient.PostAsync($"/api/Tournaments/{tournamentId}/draw", null);   // LÄR: POST utan body

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var matches = await response.Content.ReadFromJsonAsync<List<Match>>();   // LÄR: JSON-lista → List<Match>
        Assert.Equal(4, matches!.Count);                                         // LÄR: 8 spelare två och två = 4 matcher
    }

    // Integrationstest 7 · KRAV-07
    // Test case: a draw with an odd number of players is not allowed
    // Endpoint: POST /api/Tournaments/{id}/draw
    // Type: Negative test (negativt test) · Integration test (integrationstest)
    // Preconditions: one tournament with 9 registered players
    // Test data: tournament "Odd Open", players player1@example.com – player9@example.com
    // Expected result: 400 Bad Request "Antalet spelare måste vara jämnt för lottningen."
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-07")]
    public async Task PostDraw_OddNumberOfPlayers_ReturnsBadRequest()
    {
        // Arrange
        var tournamentId = _testWebApplicationFactory.CreateTournament("Odd Open");
        await RegisterNewPlayersAsync(tournamentId, 9);   // LÄR: 9 = över minimigränsen, men udda

        // Act
        var response = await _httpClient.PostAsync($"/api/Tournaments/{tournamentId}/draw", null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var message = await response.Content.ReadAsStringAsync();
        Assert.Contains("jämnt", message);   // LÄR: rätt ANLEDNING – "för få" ger också 400, för att tydliggöra/koppla ihop vilket 400 som är för detta tests resultat.
    }

    // Integrationstest 9 · KRAV-03
    // Test case: a player who does not exist cannot be registered for a tournament
    // Endpoint: POST /api/Tournaments/{id}/registrations
    // Type: Error handling (felhantering) · Negative test (negativt test) · Integration test (integrationstest)
    // Preconditions: one tournament exists, no player with id 9999 exists
    // Test data: tournament "Test Open", nonExistingPlayerId 9999
    // Expected result: 404 Not Found "Spelaren finns inte."
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-03")]
    public async Task PostRegistration_PlayerDoesNotExist_ReturnsNotFound()
    {
        // Arrange
        var tournamentId = _testWebApplicationFactory.CreateTournament("Test Open");   // LÄR: turneringen finns → spelaren är det ENDA som saknas
        const int nonExistingPlayerId = 9999;

        // Act
        var response = await PostRegistrationAsync(tournamentId, nonExistingPlayerId);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var message = await response.Content.ReadAsStringAsync();
        Assert.Contains("Spelaren finns inte", message);   // LÄR: rätt ANLEDNING – "Turneringen finns inte" ger också 404
    }
}