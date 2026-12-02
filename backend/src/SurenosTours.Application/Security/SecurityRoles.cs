namespace SurenosTours.Application.Security;

public static class SecurityRoles
{
    public const string Administrator = "Administrator";
    public const string Administrative = "Administrative";
    public static bool IsSupported(string? role) => role is Administrator or Administrative;
}

public static class SecurityPolicies
{
    public const string ManageUsers = "ManageUsers";
    public const string ReadAudit = "ReadAudit";
    public const string ManageOperations = "ManageOperations";
    public const string RecordFinancialMovements = "RecordFinancialMovements";
    public const string VoidFinancialMovements = "VoidFinancialMovements";
    public const string ReadReports = "ReadReports";
    public const string ManageAdministration = "ManageAdministration";
}
