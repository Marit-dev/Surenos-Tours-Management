using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace SurenosTours.IntegrationTests;

public sealed class ReverseProxyTests
{
    [Fact]
    public async Task Only_the_explicit_proxy_can_forward_https_and_plain_http_health_stays_live()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder
            .UseEnvironment("Production")
            .ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string,string?>
            {
                ["ReverseProxy:KnownNetworks:0"]="192.0.2.0/24", ["https_port"]="443", ["ReverseProxy:LogPeer"]="true"
            })));
        var server = factory.Server;
        async Task<HttpContext> Send(string address, string path, bool forwarded) => await server.SendAsync(context =>
        {
            context.Connection.RemoteIpAddress=IPAddress.Parse(address);
            context.Request.Scheme="http";context.Request.Host=new HostString("localhost");
            context.Request.Method="GET";context.Request.Path=path;
            if(forwarded) {context.Request.Headers["X-Forwarded-For"]="198.51.100.23";context.Request.Headers["X-Forwarded-Proto"]="https";}
        });
        var trusted=await Send("192.0.2.10","/api/no-existe",true);
        Assert.Equal(404,trusted.Response.StatusCode);
        Assert.True(trusted.Request.IsHttps);
        var spoofed=await Send("203.0.113.10","/api/no-existe",true);
        Assert.Equal(307,spoofed.Response.StatusCode);
        Assert.False(spoofed.Request.IsHttps);
        Assert.Equal("https://localhost/api/no-existe",spoofed.Response.Headers.Location.ToString());
        var health=await Send("203.0.113.10","/health",false);
        Assert.Equal(200,health.Response.StatusCode);
    }
}
