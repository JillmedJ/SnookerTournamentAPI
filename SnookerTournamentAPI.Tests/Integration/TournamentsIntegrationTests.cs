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

    // Integrationstest 3 · KRAV-04
    // Test case: the same player cannot be registered twice for the same tournament
    // Endpoint: POST /api/Tournaments/{id}/registrations
    // LÄR: type handlar om vad testet prövar. negativt test stoppar med flit
    // Type: Negative test (negativt test) · Integration test (integrationstest)
    // Preconditions: one tournament and one player exist, and the player is already registered for the tournament
    // Test data: tournament "Test Open", player Registered Player (registered@example.com)
    // Expected result: 409 Conflict "Spelaren är redan anmäld."
    // TDD role: Regression test (skyddande) · verified with deliberate bug
}