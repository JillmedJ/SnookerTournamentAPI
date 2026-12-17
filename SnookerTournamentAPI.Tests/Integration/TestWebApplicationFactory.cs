using Microsoft.AspNetCore.Hosting;             // LÄR: IWebHostBuilder (bygger värden som kör API:t)
using Microsoft.AspNetCore.Mvc.Testing;         // LÄR: WebApplicationFactory, från paketet Mvc.Testing
using Microsoft.EntityFrameworkCore;            // LÄR: DbContextOptions och till ResetDatabase()
using Microsoft.Extensions.DependencyInjection; // LÄR: ConfigureServices, Remove och till ResetDatabase()
using SnookerTournamentAPI.Data;
using SnookerTournamentAPI.Models;                // LÄR: ApplicationDbContext och för Tournament

namespace SnookerTournamentAPI.Tests.Integration;

// LÄR: ärver (inherits) från WebApplicationFactory<Program>. Den startar HELA API:t i minnet
// LÄR: genom att köra Program.Main, utan att en riktig webbserver behöver vara igång.
public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    // LÄR: const = ett värde som aldrig ändras. Samma sträng som i appsettings.json,
    // LÄR: men Database= pekar på testdatabasen. Den skapas av MigrateAsync() första gången.
    private const string TestConnectionString =
        "Server=localhost;Database=SnookerMatchDb_Test;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    // LÄR: override = vi skriver över en metod som basklassen redan har.
    // LÄR: ConfigureWebHost körs när API:t startas, och här får vi ändra inställningarna.
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // LÄR: steg 1 i flödet: leta upp den vanliga registreringen (SQL Server mot SnookerMatchDb)
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));

            // LÄR: ...och ta bort den, så att testerna inte kan hamna i utvecklingsdatabasen
            if (descriptor != null)
            {
                services.Remove(descriptor);

            }

            // LÄR: steg 2 i flödet: registrera DbContext igen, samma motor (SQL Server)
            // LÄR: men mot SnookerMatchDb_Test. Samma anrop som i Program.cs, med en annan sträng.
            services.AddDbContext<ApplicationDbContext>(options =>
                        options.UseSqlServer(TestConnectionString));
        });
    }

    // LÄR: tömmer alla fyra tabellerna, även startdatan från DataInitializer (beslut A).
    public void ResetDatabase()
    {
        // LÄR: ett scope = en "arbetsomgång". DbContext är registrerad som Scoped,
        // LÄR: så den måste hämtas inifrån ett scope. using = scopet stängs när metoden är klar.
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // LÄR: barnen före föräldrarna (foreign keys). ExecuteDelete() kör DELETE direkt
        // LÄR: i databasen, rad för rad i den här ordningen.
        context.Matches.ExecuteDelete();
        context.TournamentRegistrations.ExecuteDelete();
        context.Players.ExecuteDelete();
        context.Tournaments.ExecuteDelete();
    }

    // LÄR: skapar en turnering DIREKT i testdatabasen, eftersom API:t saknar POST för turneringar
    // LÄR: (inget krav på det → out of scope). Returnerar id:t som databasen gav turneringen.
    public int CreateTournament(string name)
    {
        using var scope = Services.CreateScope();
        var contect = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var tournament = new Tournament { Name = name };
        contect.Tournaments.Add(tournament);
        contect.SaveChanges(); // LÄR: här sparas den, och EF Core fyller i tournament.Id

        return tournament.Id;
    }
}