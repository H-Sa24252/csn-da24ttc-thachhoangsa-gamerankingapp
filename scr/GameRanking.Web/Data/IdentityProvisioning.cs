using GameRanking.Web.Models;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using GameRanking.Web.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace GameRanking.Web.Data;

internal sealed class IdentityProvisioning(
    GameRankingDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles, SqlTarget target)
{
    internal async Task<ProvisioningExit> RunAsync(ProvisioningCommand command)
    {
        if (!target.AllowsProvisioning(command.Database))
            return ProvisioningExit.InvalidTarget;

        byte[]? baseline = null;
        if (command.BaselinePath is not null)
        {
            baseline = await PlayerBaseline.ReadApprovedDigestAsync(command.BaselinePath);
            if (baseline is null)
                return ProvisioningExit.Conflict;
        }

        string? email = null;
        if (command.Name == ProvisioningCommand.InitAdmin)
        {
            if (Console.IsInputRedirected || Console.IsOutputRedirected)
                return ProvisioningExit.InputCancelled;

            Console.Write("Email Admin: ");
            email = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(email))
                return ProvisioningExit.InputCancelled;
            if (!new EmailAddressAttribute().IsValid(email))
                return ProvisioningExit.Conflict;
        }

        var result = await RunTransactionAsync(command, baseline, email, password: null);
        if (result != ProvisioningExit.PasswordRequired)
            return result;

        // Lần kiểm tra trước đã giải phóng khóa và kết nối khi chờ nhập mật khẩu.
        var password = ReadPassword("Mật khẩu Admin (Esc để hủy): ");
        if (string.IsNullOrEmpty(password) || password != ReadPassword("Nhập lại mật khẩu: "))
            return ProvisioningExit.InputCancelled;

        return await RunTransactionAsync(command, baseline, email, password);
    }

    private async Task<ProvisioningExit> RunTransactionAsync(
        ProvisioningCommand command, byte[]? baseline, string? email, string? password)
    {
        var failure = ProvisioningExit.InvalidTarget;
        try
        {
            await db.Database.OpenConnectionAsync();
            try
            {
                if (!await target.VerifyOpenConnectionAsync(db))
                    return ProvisioningExit.InvalidTarget;

                failure = ProvisioningExit.OperationFailed;
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                if (!await AcquireLockAsync(transaction))
                    return ProvisioningExit.LockUnavailable;

                failure = ProvisioningExit.InvalidTarget;
                if (!await target.VerifyOpenConnectionAsync(db, transaction.GetDbTransaction())
                    || !await HasRoleSchemaAsync(transaction))
                    return ProvisioningExit.InvalidTarget;

                failure = ProvisioningExit.OperationFailed;
                var existing = await roles.Roles.AsNoTracking().ToListAsync();
                if (!ValidRoleSet(existing))
                    return ProvisioningExit.Conflict;

                var result = command.Name switch
                {
                    ProvisioningCommand.InitRoles => await InitRolesAsync(existing),
                    ProvisioningCommand.BackfillPlayers when existing.Count == 2 && baseline is not null
                        => await BackfillPlayersAsync(baseline),
                    ProvisioningCommand.InitAdmin when existing.Count == 2 && email is not null
                        => await InitAdminAsync(email, password),
                    _ => ProvisioningExit.Conflict
                };

                // Dispose rollback nếu còn bất kỳ bước nào chưa hoàn tất.
                if (result == ProvisioningExit.Success)
                    await transaction.CommitAsync();

                return result;
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }
        catch (Exception error) when (error is System.Data.Common.DbException or DbUpdateException
            or InvalidOperationException or IOException)
        {
            // Không xuất lỗi SQL/Identity thô vì có thể chứa thông tin tài khoản.
            return failure;
        }
    }

    private async Task<bool> AcquireLockAsync(IDbContextTransaction transaction)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock
                @Resource = N'GameRanking.IdentityProvisioning', @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 10000, @DbPrincipal = N'public';
            SELECT @result;
            """;
        return await command.ExecuteScalarAsync() is int result && result >= 0;
    }

    private async Task<bool> HasRoleSchemaAsync(IDbContextTransaction transaction)
    {
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = """
            SELECT CASE WHEN OBJECT_ID(N'dbo.AspNetRoles', N'U') IS NOT NULL
                AND OBJECT_ID(N'dbo.AspNetUserRoles', N'U') IS NOT NULL
                AND OBJECT_ID(N'dbo.AspNetRoleClaims', N'U') IS NOT NULL
                THEN 1 ELSE 0 END;
            """;
        if (await command.ExecuteScalarAsync() is not 1)
            return false;

        // Chỉ đọc lịch sử migration. Các lệnh CLI không áp dụng migration.
        var applied = await db.Database.GetAppliedMigrationsAsync();
        return applied.SequenceEqual(db.Database.GetMigrations(), StringComparer.Ordinal);
    }

    private bool ValidRoleSet(List<IdentityRole> existing) =>
        existing.All(role => role.Name is IdentityAccess.Admin or IdentityAccess.Player
            && role.NormalizedName == roles.NormalizeKey(role.Name))
        && existing.Select(role => role.Name).Distinct(StringComparer.Ordinal).Count() == existing.Count;

    private async Task<ProvisioningExit> InitRolesAsync(List<IdentityRole> existing)
    {
        foreach (var name in new[] { IdentityAccess.Admin, IdentityAccess.Player })
        {
            if (!existing.Any(role => role.Name == name)
                && !(await roles.CreateAsync(new IdentityRole(name))).Succeeded)
                return ProvisioningExit.OperationFailed;
        }

        return ProvisioningExit.Success;
    }

    private async Task<ProvisioningExit> BackfillPlayersAsync(byte[] baseline)
    {
        var links = await PlayerBaseline.ReadLinksAsync(db);
        var linkedIds = links.Select(link => link.UserId).ToHashSet(StringComparer.Ordinal);
        if (links.Count != PlayerBaseline.ExpectedPlayers || linkedIds.Count != links.Count
            || links.Select(link => link.PlayerId).Distinct().Count() != links.Count
            || !CryptographicOperations.FixedTimeEquals(PlayerBaseline.ComputeDigest(links), baseline))
            return ProvisioningExit.Conflict;

        var accounts = await users.Users.ToListAsync();
        if (!linkedIds.IsSubsetOf(accounts.Select(account => account.Id)))
            return ProvisioningExit.Conflict;

        var pending = new List<ApplicationUser>();
        var admins = 0;
        foreach (var account in accounts)
        {
            var membership = await users.GetRolesAsync(account);
            if (!linkedIds.Contains(account.Id))
            {
                if (!IdentityAccess.HasOnlyRole(membership, IdentityAccess.Admin) || ++admins > 1)
                    return ProvisioningExit.Conflict;
            }
            else if (membership.Count == 0)
                pending.Add(account);
            else if (!IdentityAccess.HasOnlyRole(membership, IdentityAccess.Player))
                return ProvisioningExit.Conflict;
        }

        // Xác minh toàn bộ tập trước khi ghi bất kỳ membership nào.
        foreach (var account in pending)
        {
            if (!(await users.AddToRoleAsync(account, IdentityAccess.Player)).Succeeded
                || !(await users.UpdateSecurityStampAsync(account)).Succeeded)
                return ProvisioningExit.OperationFailed;
        }

        return ProvisioningExit.Success;
    }

    private async Task<ProvisioningExit> InitAdminAsync(string email, string? password)
    {
        var byName = await users.FindByNameAsync(email);
        var byEmail = await users.FindByEmailAsync(email);
        var admins = await users.GetUsersInRoleAsync(IdentityAccess.Admin);
        if (admins.Count != 0 || byName is not null || byEmail is not null)
        {
            return admins.Count == 1 && byName is not null && byName.Id == byEmail?.Id
                && byName.Id == admins[0].Id
                && IdentityAccess.HasOnlyRole(await users.GetRolesAsync(byName), IdentityAccess.Admin)
                && !await db.Players.AnyAsync(player => player.UserId == byName.Id)
                ? ProvisioningExit.Success
                : ProvisioningExit.Conflict;
        }

        if (password is null)
            return ProvisioningExit.PasswordRequired;

        var admin = new ApplicationUser { UserName = email, Email = email };
        if (!(await users.CreateAsync(admin, password)).Succeeded
            || !(await users.AddToRoleAsync(admin, IdentityAccess.Admin)).Succeeded)
            return ProvisioningExit.OperationFailed;

        return ProvisioningExit.Success;
    }

    private static string? ReadPassword(string prompt)
    {
        Console.Write(prompt);
        var input = new StringBuilder();
        try
        {
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter)
                    return input.ToString();
                if (key.Key == ConsoleKey.Escape)
                    return null;
                if (key.Key == ConsoleKey.Backspace && input.Length > 0)
                    input.Length--;
                else if (!char.IsControl(key.KeyChar) && input.Length < 1024)
                    input.Append(key.KeyChar);
            }
        }
        finally
        {
            for (var index = 0; index < input.Length; index++)
                input[index] = '\0';
            Console.WriteLine();
        }
    }
}
