using System.IO.Pipes;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SurenosTours.Application.Security;
using SurenosTours.Infrastructure;
using SurenosTours.Infrastructure.Persistence;

if (args.Contains("prepare-cloud")) { await CloudPreparation.RunAsync(args); return; }
if (args.Contains("inspect-cloud")) { await CloudPreparation.InspectAsync(args); return; }
var manifestIndex=Array.IndexOf(args,"--manifest");
var manifest=Path.GetFullPath(manifestIndex>=0 && manifestIndex+1<args.Length ? args[manifestIndex+1] : ".local/demo/environment.json");
var localRoot=Path.GetFullPath(".local")+Path.DirectorySeparatorChar;
if(!manifest.StartsWith(localRoot,StringComparison.OrdinalIgnoreCase) || Path.GetExtension(manifest)!=".json")
    throw new InvalidOperationException("The demo manifest must be a JSON file below the workspace .local directory.");
if (args.Contains("inspect"))
{
    var meta = JsonSerializer.Deserialize<Dictionary<string,string>>(await File.ReadAllTextAsync(manifest))!;
    if (!Regex.IsMatch(meta["database"], "^SurenosTours_Demo_[0-9a-f]{32}$")) throw new InvalidOperationException("Not a generated demo database.");
    await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(Connection(meta["server"], meta["database"])).Options);
    var actual = await db.Database.SqlQueryRaw<string>("SELECT DB_NAME() AS [Value]").SingleAsync();
    if (actual != meta["database"]) throw new InvalidOperationException("Database identity mismatch.");
    Console.WriteLine(JsonSerializer.Serialize(new { database=actual, customers=await db.Customers.CountAsync(), drivers=await db.Drivers.CountAsync(), vehicles=await db.Vehicles.CountAsync(), services=await db.TransportServices.CountAsync(), categories=await db.ExpenseCategories.CountAsync(), incomes=await db.IncomeTransactions.CountAsync(), expenses=await db.ExpenseTransactions.CountAsync(), receivables=await db.AccountsReceivable.CountAsync(), payables=await db.AccountsPayable.CountAsync(), seedClaims=await db.AuditLogs.CountAsync(x=>x.EventType=="DemoSeedClaimed"), pendingModelChanges=db.Database.HasPendingModelChanges() }));
    return;
}
if (!args.Contains("create") || !args.Contains("--authorize-demo")) throw new ArgumentException("Use create --authorize-demo [--ephemeral-secrets], or inspect. Never targets an existing database.");
if (File.Exists(manifest)) throw new InvalidOperationException("Existing demo manifest: inspect it; never overwrite or duplicate.");
var server = Environment.GetEnvironmentVariable("SURENOS_DEMO_SERVER") ?? @".\SQLEXPRESS";
var database = "SurenosTours_Demo_" + Guid.NewGuid().ToString("N");
var instance = Guid.NewGuid();
var ephemeral = args.Contains("--ephemeral-secrets");
var password = ephemeral ? Guid.NewGuid().ToString("N") + "!aA9" : ReadPassword();
var staffPassword = ephemeral ? Guid.NewGuid().ToString("N") + "!aA9" : "";
await using (var master = new SqlConnection(Connection(server, "master")))
{
    await master.OpenAsync(); await using var command=master.CreateCommand();
    command.CommandText=$"CREATE DATABASE [{database}]"; await command.ExecuteNonQueryAsync();
}
Directory.CreateDirectory(Path.GetDirectoryName(manifest)!);
await File.WriteAllTextAsync(manifest, JsonSerializer.Serialize(new { database, server, instance=instance.ToString(), origin="https://localhost:7443" }));
var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["ConnectionStrings:DefaultConnection"]=Connection(server,database) }).Build();
var services=new ServiceCollection(); services.AddLogging(); services.AddDataProtection(); services.AddAuthentication().AddCookie(IdentityConstants.ApplicationScheme); services.AddInfrastructure(config);
await using var provider=services.BuildServiceProvider(); await using var scope=provider.CreateAsyncScope();
var context=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); await context.Database.MigrateAsync();
var bootstrap=await scope.ServiceProvider.GetRequiredService<ISecurityInitializer>().BootstrapAdministratorAsync(new BootstrapAdministratorRequest { Email="admin.demo@example.test",DisplayName="Administrador de demostración",Password=password },default);
if(!bootstrap.Succeeded) throw new InvalidOperationException(bootstrap.Failure!.Code);
Console.WriteLine("Nueva base de demostración preparada. Metadata sin credenciales: " + manifest);
if (!ephemeral) return;
Console.WriteLine("Credenciales aleatorias mantenidas solo en memoria. Suministro local CurrentUserOnly: SurenosTours-Demo-"+instance.ToString("N"));
while(true)
{
    await using var pipe=new NamedPipeServerStream("SurenosTours-Demo-"+instance.ToString("N"),PipeDirection.Out,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
    await pipe.WaitForConnectionAsync(); await using var writer=new StreamWriter(pipe);
    await writer.WriteAsync(JsonSerializer.Serialize(new { adminPassword=password, employeePassword=staffPassword })); await writer.FlushAsync();
}
static string Connection(string server,string database) => new SqlConnectionStringBuilder { DataSource=server,InitialCatalog=database,IntegratedSecurity=true,Encrypt=true,TrustServerCertificate=true,ConnectTimeout=10 }.ConnectionString;
static string ReadPassword()
{
    if(Console.IsInputRedirected) throw new InvalidOperationException("Use an interactive terminal for the hidden password prompt.");
    Console.Write("Contraseña del administrador de demostración (entrada oculta): ");
    var password=new System.Text.StringBuilder();
    while(true) { var key=Console.ReadKey(true); if(key.Key==ConsoleKey.Enter)break; if(key.Key==ConsoleKey.Backspace){if(password.Length>0)password.Length--;} else if(!char.IsControl(key.KeyChar))password.Append(key.KeyChar); }
    Console.WriteLine(); return password.ToString();
}
