using System.ComponentModel.DataAnnotations;

namespace CollectionManager.Models;

public sealed class RecordFormViewModel
{
    public int Id { get; set; }

    [Required, StringLength(120)]
    public string Artist { get; set; } = "";

    [Required, StringLength(160)]
    public string Album { get; set; } = "";

    [StringLength(80)]
    public string Genre { get; set; } = "";

    [Range(1800, 2100)]
    public int? Year { get; set; }

    [StringLength(2000)]
    [Display(Name = "Artist / album notes")]
    public string? ArtistNotes { get; set; }

    [StringLength(500)]
    [Url]
    [Display(Name = "Cover image URL")]
    public string? ImageUrl { get; set; }
}
