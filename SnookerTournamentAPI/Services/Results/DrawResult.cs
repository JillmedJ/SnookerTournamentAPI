namespace SnookerTournamentAPI.Services.Results
{
    public class DrawResult
    {
        // LÄR: resultatobjekt = status OCH data i ett paket. Vid nej är Matches tom.
        public DrawStatus Status { get; set; }
        public List<DrawResult> Matches { get; set; } = new();
    }
}
