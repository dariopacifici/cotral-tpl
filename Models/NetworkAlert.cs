using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LazioMover.Models;

[Table("Alerts")]
public class NetworkAlert
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(140)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// "Tap&Go", "Deviazione", "Ritardo", "Servizio Regolare", "Scolastico"
    /// </summary>
    [Required]
    [MaxLength(40)]
    public string Category { get; set; } = "Infomobilità";

    /// <summary>
    /// "info", "warning", "critical", "success"
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Severity { get; set; } = "info";

    [MaxLength(80)]
    public string AffectedCorridor { get; set; } = "Rete Regionale";

    [MaxLength(40)]
    public string AffectedRouteCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(600)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(40)]
    public string UpdatedAtText { get; set; } = "Oggi";

    public bool IsActive { get; set; } = true;
}

