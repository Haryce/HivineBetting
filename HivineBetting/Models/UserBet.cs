namespace HivineBetting.Models;

public class UserBet
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int MatchId { get; set; }
    public int BetOutcomeId { get; set; }
    public decimal Amount { get; set; }
    public decimal CoefficientAtBet { get; set; }
    public decimal PotentialWin { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime PlacedAt { get; set; }
    public DateTime? SettledAt { get; set; }
    public string Team1Name { get; set; } = string.Empty;
    public string Team2Name { get; set; } = string.Empty;
    public string OutcomeDisplay { get; set; } = string.Empty;
}
