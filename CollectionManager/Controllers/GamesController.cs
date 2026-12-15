using CollectionManager.Data;
using CollectionManager.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CollectionManager.Controllers;

public sealed class GamesController(CollectionDbContext db) : Controller
{
    public async Task<IActionResult> Index(int? consoleId)
    {
        var consoles = await db.Consoles.OrderBy(console => console.SortOrder).ToListAsync();
        var games = db.Games.Include(game => game.ConsoleSystem).AsQueryable();

        if (consoleId.HasValue)
        {
            games = games.Where(game => game.ConsoleSystemId == consoleId.Value);
        }

        return View(new GamesIndexViewModel
        {
            Games = await games.OrderBy(game => game.Name).ToListAsync(),
            Consoles = consoles,
            SelectedConsoleId = consoleId
        });
    }

    public async Task<IActionResult> Create(int? consoleId)
    {
        await SetConsoleOptionsAsync();
        return View(new GameFormViewModel { ConsoleSystemId = consoleId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(GameFormViewModel input)
    {
        if (input.ConsoleSystemId.HasValue &&
            !await db.Consoles.AnyAsync(console => console.Id == input.ConsoleSystemId.Value))
        {
            ModelState.AddModelError(nameof(input.ConsoleSystemId), "Choose a valid console.");
        }

        if (!ModelState.IsValid)
        {
            await SetConsoleOptionsAsync();
            return View(input);
        }

        db.Games.Add(new Game
        {
            Name = input.Name.Trim(),
            Year = input.Year,
            Genre = input.Genre.Trim(),
            Publisher = input.Publisher.Trim(),
            ConsoleSystemId = input.ConsoleSystemId!.Value
        });
        await db.SaveChangesAsync();
        TempData["Notice"] = "Game added to your collection.";
        return RedirectToAction(nameof(Index), new { consoleId = input.ConsoleSystemId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var game = await db.Games.FindAsync(id);
        if (game is null)
        {
            return NotFound();
        }

        await SetConsoleOptionsAsync();
        return View(new GameFormViewModel
        {
            Id = game.Id,
            Name = game.Name,
            Year = game.Year,
            Genre = game.Genre,
            Publisher = game.Publisher,
            ConsoleSystemId = game.ConsoleSystemId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, GameFormViewModel input)
    {
        if (id != input.Id)
        {
            return BadRequest();
        }

        var game = await db.Games.FindAsync(id);
        if (game is null)
        {
            return NotFound();
        }

        if (input.ConsoleSystemId.HasValue &&
            !await db.Consoles.AnyAsync(console => console.Id == input.ConsoleSystemId.Value))
        {
            ModelState.AddModelError(nameof(input.ConsoleSystemId), "Choose a valid console.");
        }

        if (!ModelState.IsValid)
        {
            await SetConsoleOptionsAsync();
            return View(input);
        }

        game.Name = input.Name.Trim();
        game.Year = input.Year;
        game.Genre = input.Genre.Trim();
        game.Publisher = input.Publisher.Trim();
        game.ConsoleSystemId = input.ConsoleSystemId!.Value;
        await db.SaveChangesAsync();
        TempData["Notice"] = "Game details updated.";
        return RedirectToAction(nameof(Index), new { consoleId = input.ConsoleSystemId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int? consoleId)
    {
        var game = await db.Games.FindAsync(id);
        if (game is not null)
        {
            db.Games.Remove(game);
            await db.SaveChangesAsync();
            TempData["Notice"] = "Game removed from your collection.";
        }

        return RedirectToAction(nameof(Index), new { consoleId });
    }

    private async Task SetConsoleOptionsAsync()
    {
        ViewBag.Consoles = await db.Consoles.OrderBy(console => console.SortOrder).ToListAsync();
    }
}
