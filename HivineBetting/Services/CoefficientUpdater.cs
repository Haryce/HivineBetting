using System.Timers;
using HivineBetting.Data;
using MySqlConnector;

namespace HivineBetting.Services;

public class CoefficientUpdater
{
    private readonly System.Timers.Timer _timer = new(60000); // каждую минуту

    public event Action? CoefficientsUpdated;

    public void Start()
    {
        _timer.Elapsed += async (_, _) => await UpdateCoefficientsAsync();
        _timer.AutoReset = true;
        _timer.Start();
    }

    public void Stop() => _timer.Stop();

    private static async Task UpdateCoefficientsAsync()
    {
        try
        {
            var totals = await BetRepository.GetTotalsByMatchAsync();
            await using var conn = DatabaseContext.CreateConnection();
            await conn.OpenAsync();

            foreach (var (matchId, (t1Total, t2Total, drawTotal)) in totals)
            {
                var outcomes = await MatchRepository.GetOutcomesForMatchAsync(matchId);
                var totalBet = t1Total + t2Total + drawTotal;
                if (totalBet < 1) continue;

                foreach (var o in outcomes)
                {
                    var betOnThis = o.OutcomeType switch { "Team1" => t1Total, "Team2" => t2Total, _ => drawTotal };
                    var share = totalBet > 0 ? betOnThis / totalBet : 0.33m;
                    var newCoef = share > 0.1m ? Math.Round(1m / share, 2) : 10m;
                    newCoef = Math.Clamp(newCoef, 1.01m, 50m);

                    const string sql = "UPDATE BetOutcomes SET Coefficient = @coef, LastUpdatedAt = NOW() WHERE Id = @id";
                    await using var cmd = new MySqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@coef", newCoef);
                    cmd.Parameters.AddWithValue("@id", o.Id);
                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }
        catch
        {
            // ignore errors
        }
    }
}
