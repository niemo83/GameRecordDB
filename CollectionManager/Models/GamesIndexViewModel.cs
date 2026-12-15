namespace CollectionManager.Models;

public sealed class GamesIndexViewModel
{
    public required IReadOnlyList<Game> Games { get; init; }
    public required IReadOnlyList<ConsoleSystem> Consoles { get; init; }
    public int? SelectedConsoleId { get; init; }
}
