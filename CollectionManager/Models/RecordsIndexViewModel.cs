namespace CollectionManager.Models;

public sealed class RecordsIndexViewModel
{
    public required IReadOnlyList<AlbumRecord> Records { get; init; }
}
