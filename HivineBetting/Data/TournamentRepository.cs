using HivineBetting.Models;
using MySqlConnector;

namespace HivineBetting.Data;

public static class TournamentRepository
{
    public static async Task<List<Tournament>> GetTournamentsByDisciplineAsync(int disciplineId)
    {
        var list = new List<Tournament>();
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = "SELECT Id, Name, DisciplineId FROM Tournaments WHERE DisciplineId = @discId ORDER BY Name";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@discId", disciplineId);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new Tournament
            {
                Id = reader.GetInt32("Id"),
                Name = reader.GetString("Name"),
                DisciplineId = reader.GetInt32("DisciplineId")
            });
        }

        return list;
    }

    public static async Task<int> CreateTournamentAsync(string name, int disciplineId)
    {
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = "INSERT INTO Tournaments (Name, DisciplineId) VALUES (@name, @discId)";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.AddWithValue("@discId", disciplineId);
        await cmd.ExecuteNonQueryAsync();
        return (int)cmd.LastInsertedId;
    }
}
