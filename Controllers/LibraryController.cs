using GameLibrary.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class LibraryController : Controller
{
    private readonly ApplicationDbContext _context;

    public LibraryController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Library()
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Index", "Home");

        var library = await _context.Rates
            .Where(r => r.user_id == userId)
            .Join(
                _context.Games,
                r => r.game_id,
                g => g.id,
                (r, g) => new
                {
                    Game = g,
                    score = r.score
                }
            )
            .ToListAsync();
        ViewBag.TotalGames = library.Count;
        return View(library);
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int gameId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Index", "Home");

        var entry = await _context.Rates
            .FirstOrDefaultAsync(r => r.user_id == userId && r.game_id == gameId);

        if (entry != null)
        {
            _context.Rates.Remove(entry);
            await _context.SaveChangesAsync();
        }

        // Redirect back to Library page
        return RedirectToAction("Library");
    }


}
