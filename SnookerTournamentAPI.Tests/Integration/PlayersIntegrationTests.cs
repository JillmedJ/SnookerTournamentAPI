using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SnookerTournamentAPI.Data;
using SnookerTournamentAPI.Models;
using System.Net;
using System.Net.Http.Json;

namespace SnookerTournamentAPI.Tests.Integration;

// LÄR: samma collection-namn = xUnit kör klasserna EFTER varandra, inte parallellt.
// LÄR: Behövs eftersom alla integrationstester delar SnookerMatchDb_Test.
[Collection("Integration")]
// LÄR: IClassFixture<T> = xUnit skapar fabriken EN gång för hela klassen och delar den
// LÄR: mellan testerna. Att starta API:t tar tid, så det ska inte göras inför varje test.
public class PlayersIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    // LÄR: fabriken sparas så att ResetDatabase (del 2) kan nå databasen via den
    private readonly TestWebApplicationFactory _testWebApplicationFactory;

    // LÄR: HttpClient = "låtsasbrowsern". Den skickar riktiga HTTP-anrop (POST, GET)
    // LÄR: till API:t, precis som Swagger gör när du klickar på Execute.
    private readonly HttpClient _httpClient;

    // LÄR: konstruktorn körs FÖRE VARJE test (xUnit skapar en ny testklass per test).
    // LÄR: xUnit skickar in den delade fabriken som parameter (dependency injection).
    public PlayersIntegrationTests(TestWebApplicationFactory testWebApplicationFactory)
    { 
        _testWebApplicationFactory = testWebApplicationFactory;
        _httpClient = testWebApplicationFactory.CreateClient(); // LÄR: här startar API:t första gången → Program.Main körs

        _testWebApplicationFactory.ResetDatabase();   // LÄR: känt läge (known state) före varje test: tomma tabeller, metoden ligger i fabriken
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
        // LÄR: förutsättningen (precondition) skapas av testet självt, via API:t som en riktig användare
        var existingPlayer = new Player { FirstName = "Existing", LastName = "Player", Email = "duplicate@example.com" };

        var arrangeResponse = await _httpClient.PostAsJsonAsync("/api/Players", existingPlayer);
        // LÄR: kontroll av förutsättningen: misslyckades första anropet stoppar testet HÄR,
        // LÄR: med ett tydligt fel, i stället för att ge ett missvisande svar i Assert
        // LÄR: kastar ett fel om icke 2XX-svar (kallas guard assertion och kontrollerar förutsättningen)
        arrangeResponse.EnsureSuccessStatusCode();

        var newPlayer = new Player { FirstName = "New", LastName = "Player", Email = "duplicate@example.com" };

        // Act
        var actualResponse = await _httpClient.PostAsJsonAsync("/api/Players", newPlayer);

        // Assert
        // LÄR: i integrationstester är statuskoden det som syns utåt, alltså det användaren får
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
    // LÄR: TDD role forts. koden finns nämligen redan, vilket innebär att det blir grönt direkt (ej rött, då hade det varit drivande)
    [Fact]
    [Trait("Requirement", "KRAV-01")]
    public async Task PostPlayer_UniqueEmail_ReturnsCreated()
    {
        // Arrange
        // LÄR: ingen förutsättning behöver skapas, eftersom ResetDatabase() redan har tömt tabellerna
        var newPlayer = new Player { FirstName = "New", LastName = "Player", Email = "unique@example.com" };

        // Act
        var actualResponse = await _httpClient.PostAsJsonAsync("/api/Players", newPlayer);

        // Assert
        // LÄR: HttpStatusCode.Created = 201, det som CreatedAtAction i controllern ger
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
        const int nonExistingId = 9999;   // LÄR: vår regel för ett id som inte finns. Tabellen är tom (ResetDatabase), så inget behöver skapas

        // Act
        var response = await _httpClient.GetAsync($"/api/Players/{nonExistingId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);   // LÄR: controllern översätter null → 404
    }
}