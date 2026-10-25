using LazioMover.Data;
using LazioMover.Models;
using LazioMover.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LazioMover.Controllers;

[ApiController]
[Route("api")]
public class NetworkController : ControllerBase
{
    private readonly LazioMoverDbContext _db;

    public NetworkController(LazioMoverDbContext db)
    {
        _db = db;
    }

    [HttpGet("routes")]
    public async Task<ActionResult<IEnumerable<TransitRoute>>> GetRoutes()
    {
        var routes = await _db.Routes
            .AsNoTracking()
            .OrderBy(r => r.Agency)
            .ThenBy(r => r.Code)
            .ToListAsync();

        return Ok(routes);
    }

    [HttpGet("alerts")]
    public async Task<ActionResult<IEnumerable<NetworkAlert>>> GetAlerts()
    {
        var alerts = await _db.Alerts
            .AsNoTracking()
            .Where(a => a.IsActive)
            .OrderBy(a => a.Id)
            .ToListAsync();

        return Ok(alerts);
    }

    [HttpGet("network/status")]
    public async Task<ActionResult<NetworkStatusResponseDto>> GetNetworkStatus([FromQuery] string? time = null)
    {
        var totalStops = await _db.Stops.CountAsync();
        var totalRoutes = await _db.Routes.CountAsync();
        var totalTrips = await _db.Trips.CountAsync();
        var alerts = await _db.Alerts.AsNoTracking().Where(a => a.IsActive).ToListAsync();

        var now = DateTime.Now;
        var refMin = !string.IsNullOrWhiteSpace(time)
            ? GeoSpatialService.ParseTimeToMinutes(time)
            : (now.Hour * 60) + now.Minute;

        var isPeak = (refMin >= 390 && refMin <= 525) || (refMin >= 990 && refMin <= 1140);

        var hubs = new List<HubStatusDto>
        {
            new(
                Name: "Roma Anagnina (Terminal Cotral / Metro A)",
                Code: "HUB-ANA",
                Status: isPeak ? "Traffico Intenso in Ingresso" : "Regolare",
                ActivePlatforms: "Banchine 1–8 Operativi",
                TapAndGoStatus: "100% Validatori Attivi",
                CrowdLevel: isPeak ? "Affluenza Elevata" : "Affluenza Moderata",
                Notes: "Interscambio diretto Metro A e Corsie Prenestina / Castelli / Casilina"
            ),
            new(
                Name: "Zagarolo Stazione FS (Snodo TPL / Cotral / FL6)",
                Code: "HUB-ZAG",
                Status: "Regolare - Coincidenze Garantite",
                ActivePlatforms: "Piazzale FS Banchine 1–2 + Corsia TPL",
                TapAndGoStatus: "Attivo a bordo TPL & Cotral",
                CrowdLevel: isPeak ? "Affluenza Pendolari" : "Scorrevole",
                Notes: "Navetta TPL-ZAG-01 per Centro Storico sincronizzata con arrivi Trenitalia FL6"
            ),
            new(
                Name: "Roma Ponte Mammolo (Terminal Cotral / Metro B)",
                Code: "HUB-PMM",
                Status: "Regolare",
                ActivePlatforms: "Banchine 1–5 (Direttrice A24 / Tiburtina)",
                TapAndGoStatus: "100% Validatori Attivi",
                CrowdLevel: isPeak ? "Affluenza Media" : "Scorrevole",
                Notes: "Partenze rapide per Zagarolo/Palestrina (via A24) e Subiaco/Tivoli"
            ),
            new(
                Name: "Pantano - Monte Compatri (Capolinea Metro C)",
                Code: "HUB-PAN",
                Status: "Regolare",
                ActivePlatforms: "Piazzale Interscambio TPL / Cotral",
                TapAndGoStatus: "100% Validatori Attivi",
                CrowdLevel: "Scorrevole",
                Notes: "Connessione rapida linea TPL-VMA-02 da Valle Martella e Zagarolo FS"
            )
        };

        return Ok(new NetworkStatusResponseDto(
            ReferenceTime: GeoSpatialService.FormatMinutesToTime(refMin),
            TotalStops: totalStops,
            TotalRoutes: totalRoutes,
            TotalDailyTrips: totalTrips,
            OverallStatus: isPeak ? "Servizio Regolare (Traffico da Ora di Punta)" : "Servizio Regolare sull'intera Rete",
            Hubs: hubs,
            Alerts: alerts
        ));
    }
}

