using System.Data;
using Microsoft.Data.SqlClient;

namespace MyFirstWebApp.Services;

public record SqlUserInfo(string Login, List<string> Roles, List<string> Permissions);

public class SqlAuthService
{
    private const string ProtectedSchema = "dbo";
    private readonly string _baseConnection;

    public SqlAuthService(IConfiguration cfg)
        => _baseConnection = cfg.GetConnectionString("Default")!;

    public async Task<SqlUserInfo?> LoginAsync(string login, string password)
    {
        var csb = new SqlConnectionStringBuilder(_baseConnection)
        {
            UserID = login,
            Password = password,
            IntegratedSecurity = false,
            Pooling = false
        };

        try
        {
            await using var conn = new SqlConnection(csb.ConnectionString);
            await conn.OpenAsync();

            var roles = new List<string>();
            await using (var cmd = new SqlCommand(
                @"SELECT name FROM sys.database_principals
                  WHERE type = 'R' AND name <> 'public' AND IS_MEMBER(name) = 1", conn))
            await using (var r = await cmd.ExecuteReaderAsync())
                while (await r.ReadAsync()) roles.Add(r.GetString(0));

            await using (var cmd = new SqlCommand("SELECT IS_SRVROLEMEMBER('sysadmin')", conn))
                if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 1) roles.Add("sysadmin");

            var perms = new List<string>();
            await using (var cmd = new SqlCommand(
                $"SELECT permission_name FROM sys.fn_my_permissions('{ProtectedSchema}', 'SCHEMA')", conn))
            await using (var r = await cmd.ExecuteReaderAsync())
                while (await r.ReadAsync()) perms.Add(r.GetString(0));

            // запись входа в журнал (сбой журнала не должен мешать входу)
            try
            {
                await using var log = new SqlCommand("dbo.usp_LogLogin", conn)
                { CommandType = CommandType.StoredProcedure };
                await log.ExecuteNonQueryAsync();
            }
            catch (SqlException) { }

            return new SqlUserInfo(login, roles, perms);
        }
        catch (SqlException ex)
        {
            Console.WriteLine($"SQL ERROR {ex.Number}: {ex.Message}");
            return null;
        }
    }
}