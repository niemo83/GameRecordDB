using CollectionManager.Models;
using Microsoft.EntityFrameworkCore;

namespace CollectionManager.Data;

public sealed class CollectionDbContext(DbContextOptions<CollectionDbContext> options) : DbContext(options)
{
    public DbSet<AlbumRecord> Records => Set<AlbumRecord>();
    public DbSet<Game> Games => Set<Game>();
    public DbSet<ConsoleSystem> Consoles => Set<ConsoleSystem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ConsoleSystem>()
            .HasIndex(console => console.Name)
            .IsUnique();

        modelBuilder.Entity<ConsoleSystem>().HasData(
            new ConsoleSystem { Id = 1, Name = "NES", SortOrder = 1 },
            new ConsoleSystem { Id = 2, Name = "SNES", SortOrder = 2 },
            new ConsoleSystem { Id = 3, Name = "Mega Drive", SortOrder = 3 },
            new ConsoleSystem { Id = 4, Name = "Master System", SortOrder = 4 },
            new ConsoleSystem { Id = 5, Name = "Game Boy", SortOrder = 5 },
            new ConsoleSystem { Id = 6, Name = "Nintendo 64", SortOrder = 6 },
            new ConsoleSystem { Id = 7, Name = "PlayStation", SortOrder = 7 },
            new ConsoleSystem { Id = 8, Name = "Other", SortOrder = 8 });

        modelBuilder.Entity<Game>()
            .HasOne(game => game.ConsoleSystem)
            .WithMany(console => console.Games)
            .HasForeignKey(game => game.ConsoleSystemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
