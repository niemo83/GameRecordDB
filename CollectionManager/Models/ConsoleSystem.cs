using System.ComponentModel.DataAnnotations;

namespace CollectionManager.Models;

public sealed class ConsoleSystem
{
    public int Id { get; set; }

    [Required, StringLength(60)]
    public string Name { get; set; } = "";

    public int SortOrder { get; set; }

    public ICollection<Game> Games { get; } = new List<Game>();
}
