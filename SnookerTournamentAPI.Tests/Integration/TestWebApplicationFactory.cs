using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SnookerTournamentAPI.Data;
using SnookerTournamentAPI.Models;

namespace SnookerTournamentAPI.Tests.Integration;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private const string TestConnectionString =
        "Server=localhost;Database=SnookerMatchDb_Test;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));

            if (descriptor != null)
            {
                services.Remove(descriptor);

            }

            services.AddDbContext<ApplicationDbContext>(options =>
                        options.UseSqlServer(TestConnectionString));
        });
    }

    public void ResetDatabase()
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        context.Matches.ExecuteDelete();
        context.TournamentRegistrations.ExecuteDelete();
        context.Players.ExecuteDelete();
        context.Tournaments.ExecuteDelete();
    }

    public int CreateTournament(string name)
    {
        using var scope = Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var tournament = new Tournament { Name = name };
        context.Tournaments.Add(tournament);
        context.SaveChanges();

        return tournament.Id;
    }
}