using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SnookerTournamentAPI.Data;
using SnookerTournamentAPI.Models;
using System.Net;
using System.Net.Http.Json;

namespace SnookerTournamentAPI.Tests.Integration;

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

        ResetDatabase();   // LÄR: känt läge (known state) före varje test: tomma tabeller
    }

    // LÄR: tömmer alla fyra tabellerna, även startdatan från DataInitializer (beslut A).
    private void ResetDatabase()
    {
        // LÄR: ett scope = en "arbetsomgång". DbContext är registrerad som Scoped,
        // LÄR: så den måste hämtas inifrån ett scope. using = scopet stängs när metoden är klar.
        using var scope = _testWebApplicationFactory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // LÄR: barnen före föräldrarna (foreign keys). ExecuteDelete() kör DELETE direkt
        // LÄR: i databasen, rad för rad i den här ordningen.
        context.Matches.ExecuteDelete();
        context.TournamentRegistrations.ExecuteDelete();
        context.Players.ExecuteDelete();
        context.Tournaments.ExecuteDelete();
    }

    // Integrationstest 1 · KRAV-01
    // Test case: two players cannot be registered with the same email
    // Type: Negative test (negativt test) · Integration test (integrationstest)
    // Preconditions: a player with duplicate@example.com exists
    // Test data: a new player with the same email
    // Expected result: 409 Conflict
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    [Fact]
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
    // Type: Happy path (positivt test) · Integration test (integrationstest)
    // Preconditions: empty database, no player with unique@example.com exists
    // Test data: a new player with unique@example.com
    // Expected result: 201 Created
    // TDD role: Regression test (skyddande) · verified with deliberate bug
    // LÄR: TDD role forts. koden finns nämligen redan, vilket innebär att det blir grönt direkt (ej rött, då hade det varit drivande)
    [Fact]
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

}