using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SnookerTournamentAPI.Data;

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
}