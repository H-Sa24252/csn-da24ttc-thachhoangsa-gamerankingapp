using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GameRanking.Web.Data;

/// <summary>Xác định đích SQL từ cấu hình rồi đối chiếu đích kết nối thực tế trước khi dùng.</summary>
internal sealed record SqlTarget(string Database, bool QaMode, string ConnectionString)
{
    internal static bool IsProvisioningDatabase(string database) =>
        Same(database, "GameRankingV02") || Same(database, "GameRankingChat12QA");

    internal static SqlTarget Read(IConfiguration configuration)
    {
        var sql = new SqlConnectionStringBuilder(configuration.GetConnectionString("GameRanking")
            ?? throw new InvalidOperationException("Thiếu cấu hình kết nối GameRanking."));
        var qa = configuration.GetValue<bool>("GameRanking:QaMode");
        var database = sql.InitialCatalog;
        var allowed = qa
            ? Same(database, "GameRankingChat12QA") || Same(database, "GameRankingChat13QA")
            : Same(database, "GameRankingV02");

        if (!allowed || !Same(sql.DataSource, @".\SQLDEV") || !sql.IntegratedSecurity
            || sql.AttachDBFilename.Length != 0 || sql.FailoverPartner.Length != 0 || sql.UserInstance)
        {
            throw new InvalidOperationException("Đích kết nối GameRanking không được phép.");
        }

        sql.DataSource = @"lpc:.\SQLDEV";
        return new SqlTarget(database, qa, sql.ConnectionString);
    }

    internal bool AllowsProvisioning(string requested) =>
        Same(Database, requested) && Same(Database, QaMode ? "GameRankingChat12QA" : "GameRankingV02");

    internal async Task<bool> VerifyOpenConnectionAsync(GameRankingDbContext db, DbTransaction? transaction = null)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT CONVERT(nvarchar(128), SERVERPROPERTY('InstanceName')), DB_NAME(),
                CONVERT(nvarchar(40), CONNECTIONPROPERTY('auth_scheme'))
            """;
        await using var reader = await command.ExecuteReaderAsync();
        return await reader.ReadAsync() && !reader.IsDBNull(0) && !reader.IsDBNull(1) && !reader.IsDBNull(2)
            && Same(reader.GetString(0), "SQLDEV") && Same(reader.GetString(1), Database)
            && reader.GetString(2) is "NTLM" or "KERBEROS";
    }

    private static bool Same(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
