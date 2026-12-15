using CollectionManager.Data;
using CollectionManager.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CollectionManager.Controllers;

public sealed class RecordsController(CollectionDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View(new RecordsIndexViewModel
        {
            Records = await db.Records.OrderBy(record => record.Artist).ThenBy(record => record.Album).ToListAsync()
        });
    }

    public IActionResult Create() => View(new RecordFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RecordFormViewModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        db.Records.Add(new AlbumRecord
        {
            Artist = input.Artist.Trim(),
            Album = input.Album.Trim(),
            Genre = input.Genre.Trim(),
            Year = input.Year,
            ArtistNotes = input.ArtistNotes?.Trim(),
            ImageUrl = input.ImageUrl?.Trim()
        });
        await db.SaveChangesAsync();
        TempData["Notice"] = "Record added to your collection.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var record = await db.Records.FindAsync(id);
        return record is null ? NotFound() : View(ToForm(record));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RecordFormViewModel input)
    {
        if (id != input.Id)
        {
            return BadRequest();
        }

        var record = await db.Records.FindAsync(id);
        if (record is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        record.Artist = input.Artist.Trim();
        record.Album = input.Album.Trim();
        record.Genre = input.Genre.Trim();
        record.Year = input.Year;
        record.ArtistNotes = input.ArtistNotes?.Trim();
        record.ImageUrl = input.ImageUrl?.Trim();
        await db.SaveChangesAsync();
        TempData["Notice"] = "Record details updated.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var record = await db.Records.FindAsync(id);
        return record is null ? NotFound() : View(record);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var record = await db.Records.FindAsync(id);
        if (record is not null)
        {
            db.Records.Remove(record);
            await db.SaveChangesAsync();
            TempData["Notice"] = "Record removed from your collection.";
        }

        return RedirectToAction(nameof(Index));
    }

    private static RecordFormViewModel ToForm(AlbumRecord record) => new()
    {
        Id = record.Id,
        Artist = record.Artist,
        Album = record.Album,
        Genre = record.Genre,
        Year = record.Year,
        ArtistNotes = record.ArtistNotes,
        ImageUrl = record.ImageUrl
    };
}
