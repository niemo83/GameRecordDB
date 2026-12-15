using System.ComponentModel.DataAnnotations;

namespace CollectionManager.Models;

public sealed class GameFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(160)]
    public string Name { get; set; } = "";

    [Range(1970, 2100)]
    public int? Year { get; set; }

    [StringLength(80)]
    public string Genre { get; set; } = "";

    [StringLength(120)]
    public string Publisher { get; set; } = "";

    [Required]
    [Display(Name = "Console")]
    public int? ConsoleSystemId { get; set; }
}
