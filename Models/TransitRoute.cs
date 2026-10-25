using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LazioMover.Models;

[Table("Routes")]
public class TransitRoute
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(40)]
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// "Cotral" oppure "Consorzio TPL Locale"
    /// </summary>
    [Required]
    [MaxLength(80)]
    public string Agency { get; set; } = "Cotral";

    [Required]
    [MaxLength(240)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(80)]
    public string Corridor { get; set; } = string.Empty;

    [MaxLength(20)]
    public string ColorHex { get; set; } = "#003399";
}

