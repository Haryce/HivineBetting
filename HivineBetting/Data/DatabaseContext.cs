using System.Configuration;
using MySqlConnector;

namespace HivineBetting.Data;

public static class DatabaseContext
{
    private static string _connectionString = ConfigurationManager.ConnectionStrings["HivineBetting"]?.ConnectionString
        ?? "Server=localhost;Port=3306;Database=HivineBetting;Uid=root;Pwd=322555exeSSS;CharSet=utf8mb4;";

    public static string ConnectionString
    {
        get => _connectionString;
        set => _connectionString = value;
    }

    public static MySqlConnection CreateConnection() => new(_connectionString);

    public static async Task<bool> TestConnectionAsync()
    {
        try
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
