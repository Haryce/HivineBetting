using System.Security.Cryptography;
using System.Text;
using HivineBetting.Models;
using MySqlConnector;

namespace HivineBetting.Data;

public static class UserRepository
{
    public static string HashPassword(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }

    public static async Task<User?> AuthenticateAsync(string email, string password)
    {
        var hash = HashPassword(password);
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = """
            SELECT u.Id, u.Email, u.PasswordHash, u.RoleId, u.Balance, u.CreatedAt, u.IsActive, r.Name as RoleName
            FROM Users u
            JOIN Roles r ON u.RoleId = r.Id
            WHERE u.Email = @email AND u.IsActive = 1
            """;

        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@email", email);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        var storedHash = reader.GetString("PasswordHash");
        if (storedHash != hash) return null;

        return new User
        {
            Id = reader.GetInt32("Id"),
            Email = reader.GetString("Email"),
            RoleId = reader.GetInt32("RoleId"),
            Balance = reader.GetDecimal("Balance"),
            CreatedAt = reader.GetDateTime("CreatedAt"),
            IsActive = reader.GetBoolean("IsActive"),
            RoleName = reader.GetString("RoleName")
        };
    }

    public static async Task<bool> RegisterAsync(string email, string password)
    {
        var hash = HashPassword(password);
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = "INSERT INTO Users (Email, PasswordHash, RoleId, Balance) VALUES (@email, @hash, 1, 0)";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@email", email);
        cmd.Parameters.AddWithValue("@hash", hash);

        try
        {
            await cmd.ExecuteNonQueryAsync();
            return true;
        }
        catch (MySqlException)
        {
            return false;
        }
    }

    public static async Task UpdateBalanceAsync(int userId, decimal balance)
    {
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = "UPDATE Users SET Balance = @balance WHERE Id = @userId";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@balance", balance);
        cmd.Parameters.AddWithValue("@userId", userId);
        await cmd.ExecuteNonQueryAsync();
    }

    public static async Task<User?> GetUserByIdAsync(int userId)
    {
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = """
            SELECT u.Id, u.Email, u.RoleId, u.Balance, u.CreatedAt, u.IsActive, r.Name as RoleName
            FROM Users u
            JOIN Roles r ON u.RoleId = r.Id
            WHERE u.Id = @id
            """;

        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", userId);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new User
        {
            Id = reader.GetInt32("Id"),
            Email = reader.GetString("Email"),
            RoleId = reader.GetInt32("RoleId"),
            Balance = reader.GetDecimal("Balance"),
            CreatedAt = reader.GetDateTime("CreatedAt"),
            IsActive = reader.GetBoolean("IsActive"),
            RoleName = reader.GetString("RoleName")
        };
    }

    public static async Task<List<User>> GetAllUsersAsync()
    {
        var list = new List<User>();
        await using var conn = DatabaseContext.CreateConnection();
        await conn.OpenAsync();

        const string sql = """
            SELECT u.Id, u.Email, u.RoleId, u.Balance, u.CreatedAt, u.IsActive, r.Name as RoleName
            FROM Users u
            JOIN Roles r ON u.RoleId = r.Id
            ORDER BY u.Id
            """;

        await using var cmd = new MySqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            list.Add(new User
            {
                Id = reader.GetInt32("Id"),
                Email = reader.GetString("Email"),
                RoleId = reader.GetInt32("RoleId"),
                Balance = reader.GetDecimal("Balance"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
                IsActive = reader.GetBoolean("IsActive"),
                RoleName = reader.GetString("RoleName")
            });
        }

        return list;
    }
}
