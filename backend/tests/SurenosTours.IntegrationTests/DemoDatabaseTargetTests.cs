using Microsoft.Data.SqlClient;
using SurenosTours.Infrastructure.Persistence;
using Xunit;

namespace SurenosTours.IntegrationTests;

public sealed class DemoDatabaseTargetTests
{
    private static SqlConnectionStringBuilder Authorized() => new()
    {
        DataSource="tcp:db87223.public.databaseasp.net,1433", InitialCatalog="db87223",UserID="db87223",
        Encrypt=true,TrustServerCertificate=false
    };

    [Fact]
    public void Only_the_explicit_public_Monster_target_with_validated_TLS_is_authorized()
    {
        var connection=Authorized();
        Assert.True(DemoDatabaseTarget.IsAuthorizedMonster(connection));
        connection.TrustServerCertificate=true; Assert.False(DemoDatabaseTarget.IsAuthorizedMonster(connection));
        connection=Authorized();connection.Encrypt=false;Assert.False(DemoDatabaseTarget.IsAuthorizedMonster(connection));
        connection=Authorized();connection.IntegratedSecurity=true;Assert.False(DemoDatabaseTarget.IsAuthorizedMonster(connection));
        connection=Authorized();connection.InitialCatalog="production";Assert.False(DemoDatabaseTarget.IsAuthorizedMonster(connection));
        connection=Authorized();connection.UserID="another-login";Assert.False(DemoDatabaseTarget.IsAuthorizedMonster(connection));
        connection=Authorized();connection.HostNameInCertificate="different.example.test";Assert.False(DemoDatabaseTarget.IsAuthorizedMonster(connection));
    }

    [Theory]
    [InlineData("db87223.databaseasp.net")]
    [InlineData("db87223.public.databaseasp.net.evil.example")]
    [InlineData("db87223.public.databaseasp.net,1444")]
    [InlineData("127.0.0.1,1433")]
    [InlineData("db99999.public.databaseasp.net,1433")]
    public void Other_hosts_or_ports_are_rejected(string source)
    {
        var connection=Authorized();connection.DataSource=source;
        Assert.False(DemoDatabaseTarget.IsAuthorizedMonster(connection));
    }
}
