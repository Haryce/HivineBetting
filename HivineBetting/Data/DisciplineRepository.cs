using HivineBetting.Models;
using MySqlConnector;

namespace HivineBetting.Data;

public static class DisciplineRepository
{
    public static async Task<List<Discipline>> GetAllAsync()
    {
        var list = new List<Discipline>();
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = "SELECT Id, Name, Code FROM Disciplines ORDER BY Id";
        await using var cmd = new MySqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            list.Add(new Discipline
            {
                Id = reader.GetInt32("Id"),
                Name = reader.GetString("Name"),
                Code = reader.GetString("Code")
            });
        }

        return list;
    }
}
