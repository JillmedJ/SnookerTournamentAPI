using System.Net;                       // LÄR: HttpStatusCode
using System.Net.Http.Json;             // LÄR: PostAsJsonAsync, ReadFromJsonAsync
using SnookerTournamentAPI.Models;      // LÄR: Player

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
    }
}