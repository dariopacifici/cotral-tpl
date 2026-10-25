using System.Globalization;

namespace LazioMover.Services;

public static class GeoSpatialService
{
    private const double EarthRadiusMeters = 6371000.0;

    /// <summary>
    /// Calcola la distanza geodetica in metri tra due coordinate (Formula di Haversine).
    /// </summary>
    public static double CalculateDistanceMeters(double lat1, double lon1, double lat2, double lon2)
    {
        var dLat = DegreesToRadians(lat2 - lat1);
        var dLon = DegreesToRadians(lon2 - lon1);

        var rLat1 = DegreesToRadians(lat1);
        var rLat2 = DegreesToRadians(lat2);

        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(rLat1) * Math.Cos(rLat2) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return Math.Round(EarthRadiusMeters * c, 0);
    }

    public static int EstimateWalkingMinutes(double distanceMeters)
    {
        // Velocità media pedonale ~78 metri/minuto (circa 4.7 km/h)
        return Math.Max(1, (int)Math.Ceiling(distanceMeters / 78.0));
    }

    private static double DegreesToRadians(double degrees) => degrees * (Math.PI / 180.0);

    public static int ParseTimeToMinutes(string? timeStr, int fallbackMinutes = 480)
    {
        if (string.IsNullOrWhiteSpace(timeStr))
            return fallbackMinutes;

        var parts = timeStr.Trim().Split(':');
        if (parts.Length >= 2 &&
            int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var h) &&
            int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var m))
        {
            return ((h % 24) * 60) + Math.Clamp(m, 0, 59);
        }

        return fallbackMinutes;
    }

    public static string FormatMinutesToTime(int totalMinutes)
    {
        var normalized = ((totalMinutes % 1440) + 1440) % 1440;
        var h = normalized / 60;
        var m = normalized % 60;
        return $"{h:D2}:{m:D2}";
    }

    /// <summary>
    /// Calcola la durata in minuti tra partenza e arrivo (gestendo eventuale passaggio mezzanotte).
    /// </summary>
    public static int CalculateDurationMinutes(string departureTime, string arrivalTime)
    {
        var dep = ParseTimeToMinutes(departureTime);
        var arr = ParseTimeToMinutes(arrivalTime);
        var diff = arr - dep;
        if (diff <= 0)
            diff += 1440;
        return diff;
    }

    /// <summary>
    /// Calcola i minuti mancanti alla partenza rispetto all'orario di riferimento.
    /// </summary>
    public static int CalculateMinutesUntil(int referenceMinutes, string departureTime)
    {
        var dep = ParseTimeToMinutes(departureTime);
        var diff = dep - referenceMinutes;
        if (diff < -10)
            diff += 1440; // Corsa del giorno successivo se già passata da più di 10 min
        return diff;
    }

    /// <summary>
    /// Simula telemetria AVM / GTFS-RT deterministica per offrire indicatori realistici di puntualità e affollamento.
    /// </summary>
    public static (string Status, int DelayMinutes, string Occupancy) ComputeLiveTelemetry(
        int tripId,
        string departureTime,
        int referenceMinutes,
        string agency)
    {
        var depMin = ParseTimeToMinutes(departureTime);
        var isMorningPeak = depMin >= 390 && depMin <= 525;   // 06:30 - 08:45
        var isAfternoonPeak = depMin >= 990 && depMin <= 1140; // 16:30 - 19:00

        var seed = Math.Abs((tripId * 31) + (depMin * 7));
        int delay = 0;

        if (isMorningPeak || isAfternoonPeak)
        {
            var mod = seed % 10;
            if (mod == 0) delay = 5;
            else if (mod <= 2) delay = 3;
            else if (mod <= 4) delay = 2;
        }
        else
        {
            if (seed % 12 == 0) delay = 2;
        }

        var minsUntil = CalculateMinutesUntil(referenceMinutes, departureTime) + delay;

        string status;
        if (minsUntil >= -2 && minsUntil <= 2)
        {
            status = "In Banchina / In Arrivo";
        }
        else if (delay > 0)
        {
            status = $"+{delay} min (Traffico)";
        }
        else
        {
            status = "In Orario";
        }

        string occupancy;
        if (isMorningPeak || isAfternoonPeak)
        {
            occupancy = (seed % 3 == 0) ? "Posti in piedi (Affollato)" : "Affollamento Medio";
        }
        else
        {
            occupancy = (seed % 4 == 0) ? "Affollamento Medio" : "Posti a sedere disponibili";
        }

        if (agency.Contains("TPL", StringComparison.OrdinalIgnoreCase) && !isMorningPeak)
        {
            occupancy = "Posti a sedere disponibili";
        }

        return (status, delay, occupancy);
    }
}

