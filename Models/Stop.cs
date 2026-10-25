using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LazioMover.Models;

[Table("Stops")]
public class Stop
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(160)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// "Cotral" oppure "TPL"
    /// </summary>
    [Required]
    [MaxLength(40)]
    public string Type { get; set; } = "Cotral";

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    [MaxLength(100)]
    public string Municipality { get; set; } = string.Empty;

    [MaxLength(80)]
    public string Corridor { get; set; } = string.Empty;

    [MaxLength(20)]
    public string MetrebusZone { get; set; } = "A";

    [MaxLength(80)]
    public string DefaultPlatform { get; set; } = "Palina Unica";

    public bool HasTapAndGo { get; set; } = true;

    public bool IsRailHub { get; set; }
}

