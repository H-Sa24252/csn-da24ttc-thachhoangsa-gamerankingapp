namespace GameRanking.Web.Data;

internal sealed record ProvisioningCommand(string Name, string Database, string? BaselinePath)
{
    internal const string InitRoles = "init-roles";
    internal const string BackfillPlayers = "backfill-players";
    internal const string InitAdmin = "init-admin";

    internal static bool IsWebsiteInvocation(string[] args)
    {
        if (args.Length == 0)
            return true;
        if (args[0] != "web")
            return false;

        // ASP.NET Core có thể bỏ qua đối số vị trí. Chỉ nhận cặp cấu hình thực sự.
        for (var index = 1; index < args.Length; index++)
        {
            var option = args[index];
            if (option.IndexOf('=') > 0)
                continue;
            if ((!option.StartsWith('-') && !option.StartsWith('/')) || ++index == args.Length)
                return false;
        }

        return true;
    }

    internal static bool TryParse(string[] args, out ProvisioningCommand? command)
    {
        command = null;
        if (args.Length < 4 || args[0] != "cli" || args[2] != "--database"
            || string.IsNullOrWhiteSpace(args[3]))
            return false;

        if (args.Length == 4 && args[1] is InitRoles or InitAdmin)
            command = new(args[1], args[3], null);
        if (args.Length == 6 && args[1] == BackfillPlayers && args[4] == "--baseline"
            && !string.IsNullOrWhiteSpace(args[5]))
            command = new(args[1], args[3], args[5]);

        return command is not null;
    }
}

internal enum ProvisioningExit
{
    Success = 0,
    Usage = 2,
    InvalidTarget = 3,
    Conflict = 4,
    LockUnavailable = 5,
    OperationFailed = 6,
    InputCancelled = 7,
    PasswordRequired = 8 // Tín hiệu nội bộ, không trả ra CLI.
}
