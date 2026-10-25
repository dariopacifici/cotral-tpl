using LazioMover.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Supporto nativo per ospitare l'applicazione su IIS (Windows Server)
builder.WebHost.UseIISIntegration();

// Configurazione SQLite (laziomover.db) ottimizzata per letture concorrenti veloci
var dbPath = Path.Combine(builder.Environment.ContentRootPath, "laziomover.db");
var connectionString = builder.Configuration.GetConnectionString("LazioMoverDb")
                       ?? $"Data Source={dbPath};Cache=Shared";

builder.Services.AddDbContext<LazioMoverDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

// Creazione automatica e Seeding iniziale del database SQLite (Asse Prenestino, Castelli Romani, Roma Anagnina, ecc.)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LazioMoverDbContext>();
    await DatabaseSeeder.EnsureSeededAsync(db);
}

if (args.Contains("--verify"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<LazioMoverDbContext>();
    Console.WriteLine($"[LazioMover Verify] Stops={await db.Stops.CountAsync()}, Routes={await db.Routes.CountAsync()}, Trips={await db.Trips.CountAsync()}, Alerts={await db.Alerts.CountAsync()}");

    var stopsCtrl = new LazioMover.Controllers.StopsController(db);
    var tripsCtrl = new LazioMover.Controllers.TripsController(db);
    var netCtrl = new LazioMover.Controllers.NetworkController(db);

    var searchRes = await stopsCtrl.SearchStops("zagarolo");
    var tripsRes = await tripsCtrl.SearchTrips("Zagarolo", "Anagnina", "07:15", true, "ALL");
    var transferRes = await tripsCtrl.SearchTrips("6", "1", "07:15", true, "ALL");
    var nearbyRes = await stopsCtrl.GetNearbyStops(41.8258, 12.8251, 2500, "07:15");
    var boardRes = await stopsCtrl.GetStopBoard(5, "07:15");
    var statusRes = await netCtrl.GetNetworkStatus("07:15");

    var countSearch = ((searchRes.Result as Microsoft.AspNetCore.Mvc.OkObjectResult)?.Value as System.Collections.ICollection)?.Count ?? 0;
    var countTrips = ((tripsRes.Result as Microsoft.AspNetCore.Mvc.OkObjectResult)?.Value as System.Collections.ICollection)?.Count ?? 0;
    var countTransfer = ((transferRes.Result as Microsoft.AspNetCore.Mvc.OkObjectResult)?.Value as System.Collections.ICollection)?.Count ?? 0;
    var countNearby = ((nearbyRes.Result as Microsoft.AspNetCore.Mvc.OkObjectResult)?.Value as System.Collections.ICollection)?.Count ?? 0;

    Console.WriteLine($"[LazioMover Verify] SearchStops('zagarolo') OK: {countSearch} fermate");
    Console.WriteLine($"[LazioMover Verify] SearchTrips('Zagarolo'->'Anagnina') OK: {countTrips} soluzioni");
    Console.WriteLine($"[LazioMover Verify] SearchTrips('Zagarolo Centro'->'Anagnina' TPL+Cotral) OK: {countTransfer} soluzioni");
    Console.WriteLine($"[LazioMover Verify] GetNearbyStops(Zagarolo FS) OK: {countNearby} fermate vicine");
    Console.WriteLine($"[LazioMover Verify] GetStopBoard(5) OK: {(boardRes.Result as Microsoft.AspNetCore.Mvc.OkObjectResult)?.Value is not null}");
    Console.WriteLine($"[LazioMover Verify] GetNetworkStatus() OK: {(statusRes.Result as Microsoft.AspNetCore.Mvc.OkObjectResult)?.Value is not null}");
    return;
}

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();
