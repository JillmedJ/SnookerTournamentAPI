using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SnookerTournamentAPI.Data;
using SnookerTournamentAPI.Models;
using System.Net;
using System.Net.Http.Json;

namespace SnookerTournamentAPI.Tests.Integration;

[Collection("Integration")]
public class PlayersIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _testWebApplicationFactory;

    private readonly HttpClient _httpClient;

    public PlayersIntegrationTests(TestWebApplicationFactory testWebApplicationFactory)
    { 
        _testWebApplicationFactory = testWebApplicationFactory;
        _httpClient = testWebApplicationFactory.CreateClient();

        _testWebApplicationFactory.ResetDatabase();
    }

    // Integrationstest 1 · KRAV-01
    // Test case: two players cannot be registered with the same email
    // Endpoint: POST /api/Players
    // Type: Negative test (negativt test) · Integration test (integrationstest)
    // Preconditions: a player with duplicate@example.com exists
    // Test data: a new player with the same email
    // Expected result: 409 Conflict
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-01")]
    public async Task PostPlayer_EmailAlreadyExists_ReturnsConflict()
    {
        // Arrange
        var existingPlayer = new Player { FirstName = "Existing", LastName = "Player", Email = "duplicate@example.com" };

        var arrangeResponse = await _httpClient.PostAsJsonAsync("/api/Players", existingPlayer);
        arrangeResponse.EnsureSuccessStatusCode();

        var newPlayer = new Player { FirstName = "New", LastName = "Player", Email = "duplicate@example.com" };

        // Act
        var actualResponse = await _httpClient.PostAsJsonAsync("/api/Players", newPlayer);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, actualResponse.StatusCode);
    }

    // Integrationstest 2 · KRAV-01
    // Test case: a player with a unique email can be registered
    // Endpoint: POST /api/Players
    // Type: Happy path (positivt test) · Integration test (integrationstest)
    // Preconditions: empty database, no player with unique@example.com exists
    // Test data: a new player with unique@example.com
    // Expected result: 201 Created
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-01")]
    public async Task PostPlayer_UniqueEmail_ReturnsCreated()
    {
        // Arrange
        var newPlayer = new Player { FirstName = "New", LastName = "Player", Email = "unique@example.com" };

        // Act
        var actualResponse = await _httpClient.PostAsJsonAsync("/api/Players", newPlayer);

        // Assert
        Assert.Equal(HttpStatusCode.Created, actualResponse.StatusCode);
    }

    // Integrationstest 8 · KRAV-02
    // Test case: a player id that does not exist returns 404
    // Endpoint: GET /api/Players/{id}
    // Type: Error handling (felhantering) · Integration test (integrationstest)
    // Preconditions: empty database, no player with id 9999 exists
    // Test data: nonExistingId 9999
    // Expected result: 404 Not Found
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
    [Trait("Requirement", "KRAV-02")]
    public async Task GetPlayer_NonExistingId_ReturnsNotFound()
    {
        // Arrange
        const int nonExistingId = 9999;

        // Act
        var response = await _httpClient.GetAsync($"/api/Players/{nonExistingId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}