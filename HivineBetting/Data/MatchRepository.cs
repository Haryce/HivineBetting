using HivineBetting.Models;
using MySqlConnector;

namespace HivineBetting.Data;

public static class MatchRepository
{
    public static async Task<List<Match>> GetActiveMatchesAsync(int? disciplineId = null)
    {
        var list = new List<Match>();
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        var sql = """
            SELECT m.Id, m.Team1Id, m.Team2Id, m.TournamentId, m.DisciplineId, m.MatchDate, m.BettingClosesAt, m.SettlesAt, m.Status, m.WinnerTeamId,
                   t1.Name as Team1Name, t2.Name as Team2Name, d.Name as DisciplineName, d.Code as DisciplineCode,
                   t.Name as TournamentName
            FROM Matches m
            JOIN Teams t1 ON m.Team1Id = t1.Id
            JOIN Teams t2 ON m.Team2Id = t2.Id
            JOIN Disciplines d ON m.DisciplineId = d.Id
            LEFT JOIN Tournaments t ON m.TournamentId = t.Id
            WHERE m.Status = 'Active' AND m.BettingClosesAt > NOW()
            """ + (disciplineId.HasValue ? " AND m.DisciplineId = @discId" : "") + " ORDER BY m.BettingClosesAt ASC";

        await using var cmd = new MySqlCommand(sql, conn);
        if (disciplineId.HasValue)
            cmd.Parameters.AddWithValue("@discId", disciplineId.Value);

        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            list.Add(MapMatch(reader));
        }

        foreach (var m in list)
        {
            m.Outcomes = await GetOutcomesForMatchAsync(m.Id);
        }

        return list;
    }

    public static async Task<List<BetOutcome>> GetOutcomesForMatchAsync(int matchId)
    {
        var list = new List<BetOutcome>();
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = "SELECT Id, MatchId, OutcomeType, Coefficient, LastUpdatedAt FROM BetOutcomes WHERE MatchId = @matchId";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@matchId", matchId);

        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var type = reader.GetString("OutcomeType");
            list.Add(new BetOutcome
            {
                Id = reader.GetInt32("Id"),
                MatchId = reader.GetInt32("MatchId"),
                OutcomeType = type,
                Coefficient = reader.GetDecimal("Coefficient"),
                LastUpdatedAt = reader.GetDateTime("LastUpdatedAt"),
                DisplayName = type switch { "Team1" => "П1", "Team2" => "П2", _ => "Ничья" }
            });
        }

        return list;
    }

    public static async Task<int> CreateMatchAsync(int team1Id, int team2Id, int? tournamentId, int disciplineId, DateTime matchDate, DateTime bettingClosesAt, DateTime settlesAt, int adminId, decimal coef1, decimal coef2, decimal coefDraw = 2.0m)
    {
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sqlMatch = """
            INSERT INTO Matches (Team1Id, Team2Id, TournamentId, DisciplineId, MatchDate, BettingClosesAt, SettlesAt, Status, CreatedBy)
            VALUES (@t1, @t2, @tour, @disc, @mdate, @closes, @settles, 'Active', @admin)
            """;
        await using var cmd = new MySqlCommand(sqlMatch, conn);
        cmd.Parameters.AddWithValue("@t1", team1Id);
        cmd.Parameters.AddWithValue("@t2", team2Id);
        cmd.Parameters.AddWithValue("@tour", (object?)tournamentId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@disc", disciplineId);
        cmd.Parameters.AddWithValue("@mdate", matchDate);
        cmd.Parameters.AddWithValue("@closes", bettingClosesAt);
        cmd.Parameters.AddWithValue("@settles", settlesAt);
        cmd.Parameters.AddWithValue("@admin", adminId);
        await cmd.ExecuteNonQueryAsync();

        var matchId = (int)cmd.LastInsertedId;

        const string sqlOutcomes = "INSERT INTO BetOutcomes (MatchId, OutcomeType, Coefficient) VALUES (@mid, @type, @coef)";
        var outcomes = new[] { ("Team1", coef1), ("Team2", coef2), ("Draw", coefDraw) };
        foreach (var (type, coef) in outcomes)
        {
            await using var cmdOut = new MySqlCommand(sqlOutcomes, conn);
            cmdOut.Parameters.AddWithValue("@mid", matchId);
            cmdOut.Parameters.AddWithValue("@type", type);
            cmdOut.Parameters.AddWithValue("@coef", coef);
            await cmdOut.ExecuteNonQueryAsync();
        }

        return matchId;
    }

    public static async Task CancelMatchAsync(int matchId)
    {
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = "UPDATE Matches SET Status = 'Cancelled' WHERE Id = @id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", matchId);
        await cmd.ExecuteNonQueryAsync();

        const string refundSql = "UPDATE UserBets SET Status = 'Refunded' WHERE MatchId = @id AND Status = 'Pending'";
        await using var refundCmd = new MySqlCommand(refundSql, conn);
        refundCmd.Parameters.AddWithValue("@id", matchId);
        await refundCmd.ExecuteNonQueryAsync();

        await RefundBetsAsync(conn, matchId);
    }

    private static async Task RefundBetsAsync(MySqlConnection conn, int matchId)
    {
        const string sql = "SELECT UserId, Amount FROM UserBets WHERE MatchId = @id AND Status = 'Refunded'";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", matchId);
        await using var reader = await cmd.ExecuteReaderAsync();

        var refunds = new List<(int UserId, decimal Amount)>();
        while (await reader.ReadAsync())
        {
            refunds.Add((reader.GetInt32("UserId"), reader.GetDecimal("Amount")));
        }
        reader.Close();

        foreach (var (userId, amount) in refunds)
        {
            const string upd = "UPDATE Users SET Balance = Balance + @amt WHERE Id = @uid";
            await using var updCmd = new MySqlCommand(upd, conn);
            updCmd.Parameters.AddWithValue("@amt", amount);
            updCmd.Parameters.AddWithValue("@uid", userId);
            await updCmd.ExecuteNonQueryAsync();
        }
    }

    public static async Task UpdateOutcomeCoefficientAsync(int outcomeId, decimal newCoefficient)
    {
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = "UPDATE BetOutcomes SET Coefficient = @coef, LastUpdatedAt = NOW() WHERE Id = @id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@coef", newCoefficient);
        cmd.Parameters.AddWithValue("@id", outcomeId);
        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task<List<Match>> GetAllMatchesForAdminAsync()
    {
        var list = new List<Match>();
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = """
            SELECT m.Id, m.Team1Id, m.Team2Id, m.TournamentId, m.DisciplineId, m.MatchDate, m.BettingClosesAt, m.SettlesAt, m.Status, m.WinnerTeamId,
                   t1.Name as Team1Name, t2.Name as Team2Name, d.Name as DisciplineName, d.Code as DisciplineCode,
                   t.Name as TournamentName
            FROM Matches m
            JOIN Teams t1 ON m.Team1Id = t1.Id
            JOIN Teams t2 ON m.Team2Id = t2.Id
            JOIN Disciplines d ON m.DisciplineId = d.Id
            LEFT JOIN Tournaments t ON m.TournamentId = t.Id
            WHERE m.Status IN ('Active', 'BettingClosed')
            ORDER BY m.BettingClosesAt ASC
            """;

        await using var cmd = new MySqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            list.Add(MapMatch(reader));
        }

        foreach (var m in list)
        {
            m.Outcomes = await GetOutcomesForMatchAsync(m.Id);
        }

        return list;
    }

    public static async Task SettleMatchAsync(int matchId, int winnerTeamId)
    {
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string getMatchSql = "SELECT Team1Id, Team2Id FROM Matches WHERE Id = @id";
        await using var cmdGet = new MySqlCommand(getMatchSql, conn);
        cmdGet.Parameters.AddWithValue("@id", matchId);
        var t1Id = 0;
        var t2Id = 0;
        await using (var r = await cmdGet.ExecuteReaderAsync())
        {
            if (await r.ReadAsync())
            {
                t1Id = r.GetInt32("Team1Id");
                t2Id = r.GetInt32("Team2Id");
            }
        }

        string outcomeType = winnerTeamId == t1Id ? "Team1" : winnerTeamId == t2Id ? "Team2" : "Draw";

        const string updMatch = "UPDATE Matches SET Status = 'Settled', WinnerTeamId = @winner WHERE Id = @id";
        await using var cmdMatch = new MySqlCommand(updMatch, conn);
        cmdMatch.Parameters.AddWithValue("@winner", winnerTeamId);
        cmdMatch.Parameters.AddWithValue("@id", matchId);
        await cmdMatch.ExecuteNonQueryAsync();
        var outcomeMap = new Dictionary<int, string>();
        var outcomes = await GetOutcomesForMatchAsync(matchId);
        foreach (var o in outcomes)
            outcomeMap[o.Id] = o.OutcomeType;

        const string betsSql = "SELECT Id, UserId, BetOutcomeId, PotentialWin FROM UserBets WHERE MatchId = @id AND Status = 'Pending'";
        await using var cmdBets = new MySqlCommand(betsSql, conn);
        cmdBets.Parameters.AddWithValue("@id", matchId);
        await using var betsReader = await cmdBets.ExecuteReaderAsync();

        var toWin = new List<(int UserId, decimal Win)>();

        while (await betsReader.ReadAsync())
        {
            var userId = betsReader.GetInt32("UserId");
            var betOutcomeId = betsReader.GetInt32("BetOutcomeId");
            var potentialWin = betsReader.GetDecimal("PotentialWin");
            var won = outcomeMap.TryGetValue(betOutcomeId, out var type) && type == outcomeType;

            if (won)
                toWin.Add((userId, potentialWin));
        }

        foreach (var (userId, win) in toWin)
        {
            const string upd = "UPDATE Users SET Balance = Balance + @amt WHERE Id = @uid";
            await using var c = new MySqlCommand(upd, conn);
            c.Parameters.AddWithValue("@amt", win);
            c.Parameters.AddWithValue("@uid", userId);
            await c.ExecuteNonQueryAsync();
        }

        const string winUpd = "UPDATE UserBets ub JOIN BetOutcomes bo ON ub.BetOutcomeId = bo.Id SET ub.Status = 'Won', ub.SettledAt = NOW() WHERE ub.MatchId = @id AND ub.Status = 'Pending' AND bo.OutcomeType = @otype";
        await using var cw = new MySqlCommand(winUpd, conn);
        cw.Parameters.AddWithValue("@id", matchId);
        cw.Parameters.AddWithValue("@otype", outcomeType);
        await cw.ExecuteNonQueryAsync();

        const string loseUpd = "UPDATE UserBets ub JOIN BetOutcomes bo ON ub.BetOutcomeId = bo.Id SET ub.Status = 'Lost', ub.SettledAt = NOW() WHERE ub.MatchId = @id AND ub.Status = 'Pending' AND bo.OutcomeType != @otype";
        await using var cl = new MySqlCommand(loseUpd, conn);
        cl.Parameters.AddWithValue("@id", matchId);
        cl.Parameters.AddWithValue("@otype", outcomeType);
        await cl.ExecuteNonQueryAsync();
    }

    private static Match MapMatch(MySqlDataReader reader)
    {
        return new Match
        {
            Id = reader.GetInt32("Id"),
            Team1Id = reader.GetInt32("Team1Id"),
            Team2Id = reader.GetInt32("Team2Id"),
            Team1Name = reader.GetString("Team1Name"),
            Team2Name = reader.GetString("Team2Name"),
            TournamentId = reader.IsDBNull(reader.GetOrdinal("TournamentId")) ? null : reader.GetInt32("TournamentId"),
            TournamentName = reader.IsDBNull(reader.GetOrdinal("TournamentName")) ? null : reader.GetString("TournamentName"),
            DisciplineId = reader.GetInt32("DisciplineId"),
            DisciplineName = reader.GetString("DisciplineName"),
            DisciplineCode = reader.GetString("DisciplineCode"),
            MatchDate = reader.GetDateTime("MatchDate"),
            BettingClosesAt = reader.GetDateTime("BettingClosesAt"),
            SettlesAt = reader.GetDateTime("SettlesAt"),
            Status = reader.GetString("Status"),
            WinnerTeamId = reader.IsDBNull(reader.GetOrdinal("WinnerTeamId")) ? null : reader.GetInt32("WinnerTeamId")
        };
    }
}
