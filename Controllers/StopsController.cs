using LazioMover.Data;
using LazioMover.Models;
using LazioMover.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LazioMover.Controllers;

[ApiController]
[Route("api/stops")]
public class StopsController : ControllerBase
{
    private readonly LazioMoverDbContext _db;

    public StopsController(LazioMoverDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// GET /api/stops/search?query=zagarolo
    /// Ritorna le fermate corrispondenti per nome, comune o corridoio.
    /// </summary>
    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<StopDto>>> SearchStops(
        [FromQuery] string? query = null,
        [FromQuery] string? type = null)
    {
        var allStops = await _db.Stops.AsNoTracking().ToListAsync();

        IEnumerable<Stop> filtered = allStops;

        if (!string.IsNullOrWhiteSpace(type) && !type.Equals("ALL", StringComparison.OrdinalIgnoreCase))
        {
            filtered = filtered.Where(s => s.Type.Equals(type.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var q = query.Trim();
            filtered = filtered
                .Where(s =>
                    s.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    s.Municipality.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    s.Corridor.Contains(q, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(s => s.Name.StartsWith(q, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(s => s.Municipality.StartsWith(q, StringComparison.OrdinalIgnoreCase))
                .ThenBy(s => s.Name);
        }
        else
        {
            filtered = filtered
                .OrderByDescending(s => s.IsRailHub)
                .ThenBy(s => s.Municipality)
                .ThenBy(s => s.Name);
        }

        var result = filtered.Select(MapStopDto).ToList();
        return Ok(result);
    }

    /// <summary>
    /// GET /api/stops/nearby?lat=41.8258&lon=12.8251&radius=1500
    /// Calcola tramite coordinate geografiche le fermate vicine e allega i prossimi bus in partenza.
    /// </summary>
    [HttpGet("nearby")]
    public async Task<ActionResult<IEnumerable<NearbyStopDto>>> GetNearbyStops(
        [FromQuery] double lat = 41.8258,
        [FromQuery] double lon = 12.8251,
        [FromQuery] double radius = 2500,
        [FromQuery] string? time = null)
    {
        var effectiveRadius = Math.Clamp(radius, 300, 25000);
        var refMinutes = ResolveReferenceMinutes(time);

        var stops = await _db.Stops.AsNoTracking().ToListAsync();

        var nearbyCandidates = stops
            .Select(s =>
            {
                var dist = GeoSpatialService.CalculateDistanceMeters(lat, lon, s.Latitude, s.Longitude);
                return (Stop: s, Distance: dist);
            })
            .Where(x => x.Distance <= effectiveRadius)
            .OrderBy(x => x.Distance)
            .ToList();

        var candidateIds = nearbyCandidates.Select(x => x.Stop.Id).ToHashSet();

        var relevantTrips = await _db.Trips
            .AsNoTracking()
            .Include(t => t.Route)
            .Include(t => t.ArrivalStop)
            .Where(t => candidateIds.Contains(t.DepartureStopId))
            .ToListAsync();

        var tripsByStop = relevantTrips
            .GroupBy(t => t.DepartureStopId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var response = nearbyCandidates.Select(item =>
        {
            var s = item.Stop;
            var stopTrips = tripsByStop.GetValueOrDefault(s.Id) ?? [];

            var upcoming = BuildUpcomingDepartures(stopTrips, refMinutes, maxCount: 4);

            return new NearbyStopDto(
                s.Id,
                s.Name,
                s.Type,
                s.Latitude,
                s.Longitude,
                s.Municipality,
                s.Corridor,
                s.MetrebusZone,
                s.DefaultPlatform,
                s.HasTapAndGo,
                s.IsRailHub,
                item.Distance,
                GeoSpatialService.EstimateWalkingMinutes(item.Distance),
                upcoming
            );
        }).ToList();

        return Ok(response);
    }

    /// <summary>
    /// GET /api/stops/{id}/board?time=07:30
    /// Ritorna il tabellone elettronico (Palina Intelligente) di una fermata con tutte le prossime partenze.
    /// </summary>
    [HttpGet("{id:int}/board")]
    public async Task<ActionResult<StopBoardResponseDto>> GetStopBoard(
        int id,
        [FromQuery] string? time = null)
    {
        var stop = await _db.Stops.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (stop is null)
        {
            return NotFound(new { message = $"Fermata #{id} non trovata." });
        }

        var refMinutes = ResolveReferenceMinutes(time);

        var stopTrips = await _db.Trips
            .AsNoTracking()
            .Include(t => t.Route)
            .Include(t => t.ArrivalStop)
            .Where(t => t.DepartureStopId == id)
            .ToListAsync();

        var upcoming = BuildUpcomingDepartures(stopTrips, refMinutes, maxCount: 16);

        return Ok(new StopBoardResponseDto(
            MapStopDto(stop),
            GeoSpatialService.FormatMinutesToTime(refMinutes),
            upcoming
        ));
    }

    private static List<UpcomingDepartureSummaryDto> BuildUpcomingDepartures(
        List<Trip> trips,
        int refMinutes,
        int maxCount)
    {
        return trips
            .Select(t =>
            {
                var agency = t.Route?.Agency ?? "Cotral";
                var telemetry = GeoSpatialService.ComputeLiveTelemetry(t.Id, t.DepartureTime, refMinutes, agency);
                var minsUntil = GeoSpatialService.CalculateMinutesUntil(refMinutes, t.DepartureTime) + telemetry.DelayMinutes;

                return new UpcomingDepartureSummaryDto(
                    t.Id,
                    t.Route?.Code ?? "COT-01",
                    agency,
                    t.ArrivalStop?.Name ?? "Destinazione",
                    t.DepartureTime,
                    t.ArrivalTime,
                    minsUntil,
                    telemetry.Status,
                    telemetry.DelayMinutes,
                    t.Platform,
                    t.Price,
                    t.IsSchoolDaysOnly,
                    t.BusModel,
                    t.FleetNumber,
                    telemetry.Occupancy
                );
            })
            .Where(d => d.MinutesUntilDeparture >= -2)
            .OrderBy(d => d.MinutesUntilDeparture)
            .Take(maxCount)
            .ToList();
    }

    private static int ResolveReferenceMinutes(string? time)
    {
        if (!string.IsNullOrWhiteSpace(time))
        {
            return GeoSpatialService.ParseTimeToMinutes(time);
        }

        var now = DateTime.Now;
        return (now.Hour * 60) + now.Minute;
    }

    private static StopDto MapStopDto(Stop s) => new(
        s.Id,
        s.Name,
        s.Type,
        s.Latitude,
        s.Longitude,
        s.Municipality,
        s.Corridor,
        s.MetrebusZone,
        s.DefaultPlatform,
        s.HasTapAndGo,
        s.IsRailHub
    );
}

