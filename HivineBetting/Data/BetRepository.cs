using HivineBetting.Models;
using MySqlConnector;

namespace HivineBetting.Data;

public static class BetRepository
{
    public static async Task<bool> PlaceBetAsync(int userId, int matchId, int outcomeId, decimal amount)
    {
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string coefSql = "SELECT Coefficient FROM BetOutcomes WHERE Id = @oid";
        await using var cmdCoef = new MySqlCommand(coefSql, conn);
        cmdCoef.Parameters.AddWithValue("@oid", outcomeId);
        var coef = (decimal)(await cmdCoef.ExecuteScalarAsync() ?? 1.0m);

        var potentialWin = amount * coef;

        const string checkSql = "SELECT Balance FROM Users WHERE Id = @uid";
        await using var cmdBal = new MySqlCommand(checkSql, conn);
        cmdBal.Parameters.AddWithValue("@uid", userId);
        var balance = (decimal)(await cmdBal.ExecuteScalarAsync() ?? 0m);
        if (balance < amount) return false;

        const string deductSql = "UPDATE Users SET Balance = Balance - @amt WHERE Id = @uid";
        await using var cmdDeduct = new MySqlCommand(deductSql, conn);
        cmdDeduct.Parameters.AddWithValue("@amt", amount);
        cmdDeduct.Parameters.AddWithValue("@uid", userId);
        await cmdDeduct.ExecuteNonQueryAsync();

        const string betSql = "INSERT INTO UserBets (UserId, MatchId, BetOutcomeId, Amount, CoefficientAtBet, PotentialWin, Status) VALUES (@uid, @mid, @oid, @amt, @coef, @win, 'Pending')";
        await using var cmdBet = new MySqlCommand(betSql, conn);
        cmdBet.Parameters.AddWithValue("@uid", userId);
        cmdBet.Parameters.AddWithValue("@mid", matchId);
        cmdBet.Parameters.AddWithValue("@oid", outcomeId);
        cmdBet.Parameters.AddWithValue("@amt", amount);
        cmdBet.Parameters.AddWithValue("@coef", coef);
        cmdBet.Parameters.AddWithValue("@win", potentialWin);
        await cmdBet.ExecuteNonQueryAsync();

        return true;
    }

    public static async Task<List<UserBet>> GetUserBetsAsync(int userId)
    {
        var list = new List<UserBet>();
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = """
            SELECT ub.Id, ub.UserId, ub.MatchId, ub.BetOutcomeId, ub.Amount, ub.CoefficientAtBet, ub.PotentialWin, ub.Status, ub.PlacedAt, ub.SettledAt,
                   t1.Name as Team1Name, t2.Name as Team2Name, bo.OutcomeType
            FROM UserBets ub
            JOIN Matches m ON ub.MatchId = m.Id
            JOIN Teams t1 ON m.Team1Id = t1.Id
            JOIN Teams t2 ON m.Team2Id = t2.Id
            JOIN BetOutcomes bo ON ub.BetOutcomeId = bo.Id
            WHERE ub.UserId = @uid
            ORDER BY ub.PlacedAt DESC
            """;

        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@uid", userId);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var type = reader.GetString("OutcomeType");
            list.Add(new UserBet
            {
                Id = reader.GetInt32("Id"),
                UserId = reader.GetInt32("UserId"),
                MatchId = reader.GetInt32("MatchId"),
                BetOutcomeId = reader.GetInt32("BetOutcomeId"),
                Amount = reader.GetDecimal("Amount"),
                CoefficientAtBet = reader.GetDecimal("CoefficientAtBet"),
                PotentialWin = reader.GetDecimal("PotentialWin"),
                Status = reader.GetString("Status"),
                PlacedAt = reader.GetDateTime("PlacedAt"),
                SettledAt = reader.IsDBNull(reader.GetOrdinal("SettledAt")) ? null : reader.GetDateTime("SettledAt"),
                Team1Name = reader.GetString("Team1Name"),
                Team2Name = reader.GetString("Team2Name"),
                OutcomeDisplay = type switch { "Team1" => "П1", "Team2" => "П2", _ => "Ничья" }
            });
        }

        return list;
    }

    public static async Task<Dictionary<int, (decimal Team1Total, decimal Team2Total, decimal DrawTotal)>> GetTotalsByMatchAsync()
    {
        var dict = new Dictionary<int, (decimal, decimal, decimal)>();
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = """
            SELECT ub.MatchId, bo.OutcomeType, SUM(ub.Amount) as Total
            FROM UserBets ub
            JOIN BetOutcomes bo ON ub.BetOutcomeId = bo.Id
            WHERE ub.Status = 'Pending'
            GROUP BY ub.MatchId, bo.OutcomeType
            """;

        await using var cmd = new MySqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var mid = reader.GetInt32("MatchId");
            var type = reader.GetString("OutcomeType");
            var total = reader.GetDecimal("Total");

            if (!dict.ContainsKey(mid))
                dict[mid] = (0, 0, 0);

            var (t1, t2, d) = dict[mid];
            dict[mid] = type switch
            {
                "Team1" => (t1 + total, t2, d),
                "Team2" => (t1, t2 + total, d),
                _ => (t1, t2, d + total)
            };
        }

        return dict;
    }
}
