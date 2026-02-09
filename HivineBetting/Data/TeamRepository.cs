using HivineBetting.Models;
using MySqlConnector;

namespace HivineBetting.Data;

public static class TeamRepository
{
    public static async Task<List<Team>> GetTeamsByDisciplineAsync(int disciplineId)
    {
        var list = new List<Team>();
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = "SELECT Id, Name, DisciplineId, LogoUrl FROM Teams WHERE DisciplineId = @discId ORDER BY Name";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@discId", disciplineId);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new Team
            {
                Id = reader.GetInt32("Id"),
                Name = reader.GetString("Name"),
                DisciplineId = reader.GetInt32("DisciplineId"),
                LogoUrl = reader.IsDBNull(reader.GetOrdinal("LogoUrl")) ? null : reader.GetString("LogoUrl")
            });
        }

        return list;
    }

    public static async Task<int> CreateTeamAsync(string name, int disciplineId)
    {
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = "INSERT INTO Teams (Name, DisciplineId) VALUES (@name, @discId)";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.AddWithValue("@discId", disciplineId);
        await cmd.ExecuteNonQueryAsync();
        return (int)cmd.LastInsertedId;
    }
}
