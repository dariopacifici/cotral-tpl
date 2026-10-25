using LazioMover.Data;
using LazioMover.Models;
using LazioMover.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LazioMover.Controllers;

[ApiController]
[Route("api/trips")]
public class TripsController : ControllerBase
{
    private readonly LazioMoverDbContext _db;

    public TripsController(LazioMoverDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// GET /api/trips/search?from=Zagarolo&to=Anagnina&time=07:30&includeSchoolOnly=true&agency=ALL
    /// Ritorna sia le corse dirette sia le soluzioni intelligenti con interscambio (es. TPL Locale + Cotral).
    /// </summary>
    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<JourneySolutionDto>>> SearchTrips(
        [FromQuery] string? from = null,
        [FromQuery] string? to = null,
        [FromQuery] string? time = null,
        [FromQuery] bool includeSchoolOnly = true,
        [FromQuery] string? agency = null)
    {
        var refMinutes = ResolveReferenceMinutes(time);

        var allStops = await _db.Stops.AsNoTracking().ToListAsync();

        var fromStops = ResolveMatchingStops(allStops, from, defaultId: 5); // Default: Zagarolo FS
        var toStops = ResolveMatchingStops(allStops, to, defaultId: 1);     // Default: Roma Anagnina

        var fromIds = fromStops.Select(s => s.Id).ToHashSet();
        var toIds = toStops.Select(s => s.Id).ToHashSet();

        var allTripsQuery = _db.Trips
            .AsNoTracking()
            .Include(t => t.Route)
            .Include(t => t.DepartureStop)
            .Include(t => t.ArrivalStop)
            .AsQueryable();

        if (!includeSchoolOnly)
        {
            allTripsQuery = allTripsQuery.Where(t => !t.IsSchoolDaysOnly);
        }

        var allTrips = await allTripsQuery.ToListAsync();

        var solutions = new List<JourneySolutionDto>();

        // 1. Soluzioni Dirette
        var directTrips = allTrips
            .Where(t => fromIds.Contains(t.DepartureStopId) && toIds.Contains(t.ArrivalStopId))
            .Where(t => MatchesAgencyFilter(t.Route?.Agency, agency))
            .ToList();

        foreach (var t in directTrips)
        {
            var leg = BuildTripLegDto(t, refMinutes);
            var minsUntil = GeoSpatialService.CalculateMinutesUntil(refMinutes, t.DepartureTime) + leg.DelayMinutes;

            solutions.Add(new JourneySolutionDto(
                SolutionId: $"DIR-{t.Id}",
                IsDirect: true,
                SummaryTitle: $"{leg.RouteCode} • Diretto",
                DepartureStopName: leg.DepartureStopName,
                ArrivalStopName: leg.ArrivalStopName,
                DepartureTime: leg.DepartureTime,
                ArrivalTime: leg.ArrivalTime,
                TotalDurationMinutes: leg.DurationMinutes,
                MinutesUntilDeparture: minsUntil,
                TotalPrice: leg.Price,
                IsSchoolDaysOnly: leg.IsSchoolDaysOnly,
                PrimaryAgency: leg.Agency,
                RealtimeStatus: leg.RealtimeStatus,
                DelayMinutes: leg.DelayMinutes,
                InterchangeStopName: null,
                TransferWaitMinutes: null,
                Legs: [leg]
            ));
        }

        // 2. Soluzioni Intelligenti con 1 Cambio (Interscambio TPL <-> Cotral o Snodo Hub)
        var firstLegs = allTrips
            .Where(t => fromIds.Contains(t.DepartureStopId) && !toIds.Contains(t.ArrivalStopId))
            .ToList();

        var secondLegsByOrigin = allTrips
            .Where(t => toIds.Contains(t.ArrivalStopId) && !fromIds.Contains(t.DepartureStopId))
            .GroupBy(t => t.DepartureStopId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var first in firstLegs)
        {
            var hubStopId = first.ArrivalStopId;
            if (!secondLegsByOrigin.TryGetValue(hubStopId, out var candidateSecondLegs))
                continue;

            var firstArrMin = GeoSpatialService.ParseTimeToMinutes(first.ArrivalTime);

            // Trova la migliore coincidenza tra 5 e 25 minuti dopo l'arrivo al nodo di scambio
            var bestSecond = candidateSecondLegs
                .Select(sec => new
                {
                    Trip = sec,
                    WaitMinutes = GeoSpatialService.ParseTimeToMinutes(sec.DepartureTime) - firstArrMin
                })
                .Where(x => x.WaitMinutes >= 4 && x.WaitMinutes <= 25)
                .OrderBy(x => x.WaitMinutes)
                .FirstOrDefault();

            if (bestSecond is null)
                continue;

            var sec = bestSecond.Trip;
            if (!MatchesAgencyFilter(first.Route?.Agency, agency) && !MatchesAgencyFilter(sec.Route?.Agency, agency))
                continue;

            var leg1 = BuildTripLegDto(first, refMinutes);
            var leg2 = BuildTripLegDto(sec, refMinutes);
            var minsUntil = GeoSpatialService.CalculateMinutesUntil(refMinutes, first.DepartureTime) + leg1.DelayMinutes;
            var totalDuration = leg1.DurationMinutes + bestSecond.WaitMinutes + leg2.DurationMinutes;

            var combinedAgency = leg1.Agency == leg2.Agency
                ? leg1.Agency
                : "Integrato TPL + Cotral";

            solutions.Add(new JourneySolutionDto(
                SolutionId: $"INT-{first.Id}-{sec.Id}",
                IsDirect: false,
                SummaryTitle: $"{leg1.RouteCode} + {leg2.RouteCode}",
                DepartureStopName: leg1.DepartureStopName,
                ArrivalStopName: leg2.ArrivalStopName,
                DepartureTime: leg1.DepartureTime,
                ArrivalTime: leg2.ArrivalTime,
                TotalDurationMinutes: totalDuration,
                MinutesUntilDeparture: minsUntil,
                TotalPrice: CombineTariff(leg1.Price, leg2.Price),
                IsSchoolDaysOnly: leg1.IsSchoolDaysOnly || leg2.IsSchoolDaysOnly,
                PrimaryAgency: combinedAgency,
                RealtimeStatus: leg1.RealtimeStatus,
                DelayMinutes: leg1.DelayMinutes,
                InterchangeStopName: leg1.ArrivalStopName,
                TransferWaitMinutes: bestSecond.WaitMinutes,
                Legs: [leg1, leg2]
            ));
        }

        var ordered = solutions
            .Where(s => s.MinutesUntilDeparture >= -2)
            .OrderBy(s => s.MinutesUntilDeparture)
            .ThenBy(s => s.IsDirect ? 0 : 1)
            .ThenBy(s => s.TotalDurationMinutes)
            .Take(18)
            .ToList();

        return Ok(ordered);
    }

    private static List<Stop> ResolveMatchingStops(List<Stop> allStops, string? filter, int defaultId)
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return allStops.Where(s => s.Id == defaultId).ToList();
        }

        var trimmed = filter.Trim();
        if (int.TryParse(trimmed, out var stopId))
        {
            var byId = allStops.Where(s => s.Id == stopId).ToList();
            if (byId.Count > 0)
                return byId;
        }

        var exact = allStops
            .Where(s => s.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (exact.Count > 0)
            return exact;

        var partial = allStops
            .Where(s =>
                s.Name.Contains(trimmed, StringComparison.OrdinalIgnoreCase) ||
                s.Municipality.Contains(trimmed, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return partial.Count > 0 ? partial : allStops.Where(s => s.Id == defaultId).ToList();
    }

    private static bool MatchesAgencyFilter(string? routeAgency, string? filterAgency)
    {
        if (string.IsNullOrWhiteSpace(filterAgency) || filterAgency.Equals("ALL", StringComparison.OrdinalIgnoreCase))
            return true;

        if (routeAgency is null)
            return false;

        return routeAgency.Contains(filterAgency.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static TripLegDto BuildTripLegDto(Trip t, int refMinutes)
    {
        var agency = t.Route?.Agency ?? "Cotral";
        var telemetry = GeoSpatialService.ComputeLiveTelemetry(t.Id, t.DepartureTime, refMinutes, agency);
        var duration = GeoSpatialService.CalculateDurationMinutes(t.DepartureTime, t.ArrivalTime);

        return new TripLegDto(
            TripId: t.Id,
            RouteId: t.RouteId,
            RouteCode: t.Route?.Code ?? "COT-01",
            Agency: agency,
            RouteDescription: t.Route?.Description ?? string.Empty,
            ColorHex: t.Route?.ColorHex ?? "#003399",
            DepartureStopId: t.DepartureStopId,
            DepartureStopName: t.DepartureStop?.Name ?? string.Empty,
            DepartureStopType: t.DepartureStop?.Type ?? "Cotral",
            DepartureLat: t.DepartureStop?.Latitude ?? 41.84,
            DepartureLon: t.DepartureStop?.Longitude ?? 12.75,
            ArrivalStopId: t.ArrivalStopId,
            ArrivalStopName: t.ArrivalStop?.Name ?? string.Empty,
            ArrivalStopType: t.ArrivalStop?.Type ?? "Cotral",
            ArrivalLat: t.ArrivalStop?.Latitude ?? 41.84,
            ArrivalLon: t.ArrivalStop?.Longitude ?? 12.58,
            DepartureTime: t.DepartureTime,
            ArrivalTime: t.ArrivalTime,
            DurationMinutes: duration,
            IsSchoolDaysOnly: t.IsSchoolDaysOnly,
            Price: t.Price,
            Platform: t.Platform,
            BusModel: t.BusModel,
            FleetNumber: t.FleetNumber,
            ViaNotes: t.ViaNotes,
            RealtimeStatus: telemetry.Status,
            DelayMinutes: telemetry.DelayMinutes,
            OccupancyLevel: telemetry.Occupancy,
            HasTapAndGo: t.DepartureStop?.HasTapAndGo ?? true
        );
    }

    private static string CombineTariff(string price1, string price2)
    {
        // Formula agevolata Metrebus o somma indicativa
        static decimal ParseEuro(string p)
        {
            var cleaned = p.Replace("€", "").Replace(" ", "").Replace(",", ".");
            return decimal.TryParse(cleaned, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var val)
                ? val
                : 2.20m;
        }

        var total = ParseEuro(price1) + ParseEuro(price2);
        return $"€{total:0.00}".Replace(".", ",");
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
}

