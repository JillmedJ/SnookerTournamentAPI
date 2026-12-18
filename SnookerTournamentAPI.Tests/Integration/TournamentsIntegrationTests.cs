using Azure;
using SnookerTournamentAPI.Models;
using System.Net;
using System.Net.Http.Json;

namespace SnookerTournamentAPI.Tests.Integration;


[Collection("Integration")]
public class TournamentsIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _testWebApplicationFactory;
    private readonly HttpClient _httpClient;

    public TournamentsIntegrationTests(TestWebApplicationFactory testWebApplicationFactory)
    { 
        _testWebApplicationFactory = testWebApplicationFactory;
        _httpClient = testWebApplicationFactory.CreateClient();
        _testWebApplicationFactory.ResetDatabase();
    }

    private async Task<int> CreatePlayerAsync(string firstName, string lastName, string email)
    {
        var newPlayer = new Player
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email

        };

        var response = await _httpClient.PostAsJsonAsync("/api/Players", newPlayer);
        response.EnsureSuccessStatusCode();

        var createdPlayer = await response.Content.ReadFromJsonAsync<Player>();

        return createdPlayer!.Id;
    }

    private async Task<HttpResponseMessage> PostRegistrationAsync(int tournamentId, int playerId)
    {
        return await _httpClient.PostAsJsonAsync($"/api/Tournaments/{tournamentId}/registrations", playerId);
    }

    private async Task RegisterNewPlayersAsync(int tournamentId, int count)
    {
        for (var i = 1; i <= count; i++)
        {
            var playerId = await CreatePlayerAsync(
                $"Player{i}", "Registered", $"player{i}@example.com");

            var registration = await PostRegistrationAsync(tournamentId, playerId);
            registration.EnsureSuccessStatusCode();
        }
    }

    // Integrationstest 3 · KRAV-04
    // Test case: the same player cannot be registered twice for the same tournament
    // Endpoint: POST /api/Tournaments/{id}/registrations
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
        var playerId = await CreatePlayerAsync("Registered", "Player", "registered@example.com");

        var firstRegistration = await PostRegistrationAsync(tournamentId, playerId);

        firstRegistration.EnsureSuccessStatusCode();

        // Act
        var response = await PostRegistrationAsync(tournamentId, playerId);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var message = await response.Content.ReadAsStringAsync();
        Assert.Contains("redan anmäld", message);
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

        await RegisterNewPlayersAsync(tournamentId, maxParticipants);

        var extraPlayerId = await CreatePlayerAsync("Extra", "Player", "extra@example.com");

        // Act
        var response = await PostRegistrationAsync(tournamentId, extraPlayerId);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var message = await response.Content.ReadAsStringAsync();
        Assert.Contains("Turneringen är full", message);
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
        var otherTournamentId = _testWebApplicationFactory.CreateTournament("Other Open");

        var registeredPlayerId = await CreatePlayerAsync("Registered", "Player", "registered@example.com");
        var otherPlayerId = await CreatePlayerAsync("Other", "Player", "other@example.com");

        (await PostRegistrationAsync(tournamentId, registeredPlayerId)).EnsureSuccessStatusCode();
        (await PostRegistrationAsync(otherTournamentId, otherPlayerId)).EnsureSuccessStatusCode();

        // Act
        var response = await _httpClient.GetAsync($"/api/Tournaments/{tournamentId}/players");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var players = await response.Content.ReadFromJsonAsync<List<Player>>();
        var emails = players!.Select(player => player.Email).ToList();

        Assert.Contains("registered@example.com", emails);
        Assert.DoesNotContain("other@example.com", emails);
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
        var response = await _httpClient.PostAsync($"/api/Tournaments/{tournamentId}/draw", null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var matches = await response.Content.ReadFromJsonAsync<List<Match>>();
        Assert.Equal(4, matches!.Count);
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
        await RegisterNewPlayersAsync(tournamentId, 9);

        // Act
        var response = await _httpClient.PostAsync($"/api/Tournaments/{tournamentId}/draw", null);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var message = await response.Content.ReadAsStringAsync();
        Assert.Contains("jämnt", message);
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
        var tournamentId = _testWebApplicationFactory.CreateTournament("Test Open");
        const int nonExistingPlayerId = 9999;

        // Act
        var response = await PostRegistrationAsync(tournamentId, nonExistingPlayerId);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var message = await response.Content.ReadAsStringAsync();
        Assert.Contains("Spelaren finns inte", message);
    }
}