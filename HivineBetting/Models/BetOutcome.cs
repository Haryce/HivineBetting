namespace HivineBetting.Models;

public class BetOutcome
{
    public int Id { get; set; }
    public int MatchId { get; set; }
    public string OutcomeType { get; set; } = string.Empty; // Team1, Team2, Draw
    public decimal Coefficient { get; set; }
    public DateTime LastUpdatedAt { get; set; }
    public string DisplayName { get; set; } = string.Empty; // Для отображения (П1, П2, Ничья)
}
