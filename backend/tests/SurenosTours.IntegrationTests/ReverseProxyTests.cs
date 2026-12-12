using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace SurenosTours.IntegrationTests;

public sealed class ReverseProxyTests
{
    private static Dictionary<string,string?> RenderConfiguration() => new()
    {
        ["ReverseProxy:RenderHttpsOnly"]="true",["RENDER"]="true",
        ["RENDER_SERVICE_ID"]="srv-dcejh9nf3r2c73culr5g",
        ["RENDER_EXTERNAL_HOSTNAME"]="surenos-tours-management.onrender.com",["https_port"]="443",
        // The Docker entrypoint derives AllowedHosts from RENDER_EXTERNAL_HOSTNAME.
        ["AllowedHosts"]="surenos-tours-management.onrender.com"
    };

    [Fact]
    public async Task Authorized_Render_origin_uses_fixed_https_without_trusting_forwarded_headers()
    {
        using var factory=new WebApplicationFactory<Program>().WithWebHostBuilder(builder=>builder.UseEnvironment("Production")
            .ConfigureAppConfiguration((_,config)=>config.AddInMemoryCollection(RenderConfiguration())));
        var response=await factory.Server.SendAsync(context=>
        {
            context.Connection.RemoteIpAddress=IPAddress.Parse("10.28.11.230");
            context.Request.Scheme="http";context.Request.Host=new HostString("surenos-tours-management.onrender.com");
            context.Request.Method="GET";context.Request.Path="/api/no-existe";
            context.Request.Headers["X-Forwarded-For"]="198.51.100.1, 203.0.113.1";
            context.Request.Headers["X-Forwarded-Proto"]="http";
            context.Request.Headers["X-Forwarded-Host"]="attacker.example.test";
        });
        Assert.Equal(404,response.Response.StatusCode);
        Assert.True(response.Request.IsHttps);
        Assert.Equal("surenos-tours-management.onrender.com",response.Request.Host.Host);
        Assert.Equal(IPAddress.Parse("10.28.11.230"),response.Connection.RemoteIpAddress);
        Assert.Empty(response.Response.Headers.Location.ToString());
        var wrongHost=await factory.Server.SendAsync(context=>
        {
            context.Request.Scheme="http";context.Request.Host=new HostString("attacker.example.test");
            context.Request.Method="GET";context.Request.Path="/api/no-existe";
        });
        Assert.Equal(400,wrongHost.Response.StatusCode);
    }

    [Theory]
    [InlineData("RENDER","false")]
    [InlineData("RENDER_SERVICE_ID","srv-other")]
    [InlineData("RENDER_EXTERNAL_HOSTNAME","other.onrender.com")]
    [InlineData("ASPNETCORE_FORWARDEDHEADERS_ENABLED","true")]
    public void Render_mode_fails_closed_outside_the_authorized_platform_or_with_global_trust(string key,string value)
    {
        var configuration=RenderConfiguration();configuration[key]=value;
        using var factory=new WebApplicationFactory<Program>().WithWebHostBuilder(builder=>builder.UseEnvironment("Production")
            .ConfigureAppConfiguration((_,config)=>config.AddInMemoryCollection(configuration)));
        Assert.Throws<InvalidOperationException>(()=>factory.CreateClient());
    }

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
