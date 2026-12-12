using Microsoft.Data.SqlClient;
using System.Text.RegularExpressions;

namespace SurenosTours.Infrastructure.Persistence;

// Explicit academic deployment authorization; this is not a general production allowlist.
public static class DemoDatabaseTarget
{
    public const string MonsterHost = "db87223.public.databaseasp.net";
    public const string MonsterDatabase = "db87223";

    public static bool IsGeneratedDemoName(string name) => Regex.IsMatch(name, "^SurenosTours_Demo_[0-9a-f]{32}$");

    public static bool IsAuthorizedMonster(SqlConnectionStringBuilder connection)
    {
        var source = connection.DataSource.Trim();
        if (source.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase)) source = source[4..];
        var parts = source.Split(',');
        return parts.Length is 1 or 2
            && string.Equals(parts[0].Trim(), MonsterHost, StringComparison.OrdinalIgnoreCase)
            && (parts.Length == 1 || parts[1].Trim() == "1433")
            && connection.InitialCatalog == MonsterDatabase && connection.UserID == MonsterDatabase
            && !connection.IntegratedSecurity && !connection.TrustServerCertificate
            && connection.Encrypt != SqlConnectionEncryptOption.Optional
            && string.IsNullOrEmpty(connection.HostNameInCertificate) && string.IsNullOrEmpty(connection.ServerCertificate);
    }
}
