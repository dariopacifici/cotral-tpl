using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LazioMover.Models;

[Table("Trips")]
public class Trip
{
    [Key]
    public int Id { get; set; }

    [ForeignKey(nameof(Route))]
    public int RouteId { get; set; }

    public TransitRoute? Route { get; set; }

    [ForeignKey(nameof(DepartureStop))]
    public int DepartureStopId { get; set; }

    public Stop? DepartureStop { get; set; }

    [ForeignKey(nameof(ArrivalStop))]
    public int ArrivalStopId { get; set; }

    public Stop? ArrivalStop { get; set; }

    /// <summary>
    /// Formato "HH:mm"
    /// </summary>
    [Required]
    [MaxLength(10)]
    public string DepartureTime { get; set; } = "07:00";

    /// <summary>
    /// Formato "HH:mm"
    /// </summary>
    [Required]
    [MaxLength(10)]
    public string ArrivalTime { get; set; } = "07:45";

    public bool IsSchoolDaysOnly { get; set; }

    [Required]
    [MaxLength(20)]
    public string Price { get; set; } = "€2,20";

    [MaxLength(60)]
    public string Platform { get; set; } = "Banchina 1";

    [MaxLength(80)]
    public string BusModel { get; set; } = "Solaris InterUrbino 12m";

    [MaxLength(20)]
    public string FleetNumber { get; set; } = "#6104";

    [MaxLength(120)]
    public string ViaNotes { get; set; } = "Via Prenestina";
}

