namespace LazioMover.Models;

public record StopDto(
    int Id,
    string Name,
    string Type,
    double Latitude,
    double Longitude,
    string Municipality,
    string Corridor,
    string MetrebusZone,
    string DefaultPlatform,
    bool HasTapAndGo,
    bool IsRailHub
);

public record UpcomingDepartureSummaryDto(
    int TripId,
    string RouteCode,
    string Agency,
    string DestinationName,
    string DepartureTime,
    string ArrivalTime,
    int MinutesUntilDeparture,
    string RealtimeStatus,
    int DelayMinutes,
    string Platform,
    string Price,
    bool IsSchoolDaysOnly,
    string BusModel,
    string FleetNumber,
    string OccupancyLevel
);

public record NearbyStopDto(
    int Id,
    string Name,
    string Type,
    double Latitude,
    double Longitude,
    string Municipality,
    string Corridor,
    string MetrebusZone,
    string DefaultPlatform,
    bool HasTapAndGo,
    bool IsRailHub,
    double DistanceMeters,
    int WalkingMinutes,
    List<UpcomingDepartureSummaryDto> NextDepartures
);

public record TripLegDto(
    int TripId,
    int RouteId,
    string RouteCode,
    string Agency,
    string RouteDescription,
    string ColorHex,
    int DepartureStopId,
    string DepartureStopName,
    string DepartureStopType,
    double DepartureLat,
    double DepartureLon,
    int ArrivalStopId,
    string ArrivalStopName,
    string ArrivalStopType,
    double ArrivalLat,
    double ArrivalLon,
    string DepartureTime,
    string ArrivalTime,
    int DurationMinutes,
    bool IsSchoolDaysOnly,
    string Price,
    string Platform,
    string BusModel,
    string FleetNumber,
    string ViaNotes,
    string RealtimeStatus,
    int DelayMinutes,
    string OccupancyLevel,
    bool HasTapAndGo
);

public record JourneySolutionDto(
    string SolutionId,
    bool IsDirect,
    string SummaryTitle,
    string DepartureStopName,
    string ArrivalStopName,
    string DepartureTime,
    string ArrivalTime,
    int TotalDurationMinutes,
    int MinutesUntilDeparture,
    string TotalPrice,
    bool IsSchoolDaysOnly,
    string PrimaryAgency,
    string RealtimeStatus,
    int DelayMinutes,
    string? InterchangeStopName,
    int? TransferWaitMinutes,
    List<TripLegDto> Legs
);

public record StopBoardResponseDto(
    StopDto Stop,
    string ReferenceTime,
    List<UpcomingDepartureSummaryDto> Departures
);

public record HubStatusDto(
    string Name,
    string Code,
    string Status,
    string ActivePlatforms,
    string TapAndGoStatus,
    string CrowdLevel,
    string Notes
);

public record NetworkStatusResponseDto(
    string ReferenceTime,
    int TotalStops,
    int TotalRoutes,
    int TotalDailyTrips,
    string OverallStatus,
    List<HubStatusDto> Hubs,
    List<NetworkAlert> Alerts
);

