namespace HivineBetting.Models;

public class Match
{
    public int Id { get; set; }
    public int Team1Id { get; set; }
    public int Team2Id { get; set; }
    public string Team1Name { get; set; } = string.Empty;
    public string Team2Name { get; set; } = string.Empty;
    public int? TournamentId { get; set; }
    public string? TournamentName { get; set; }
    public int DisciplineId { get; set; }
    public string DisciplineName { get; set; } = string.Empty;
    public string DisciplineCode { get; set; } = string.Empty;
    public DateTime MatchDate { get; set; }
    public DateTime BettingClosesAt { get; set; }
    public DateTime SettlesAt { get; set; }
    public string Status { get; set; } = "Active";
    public int? WinnerTeamId { get; set; }
    public List<BetOutcome> Outcomes { get; set; } = new();
}
