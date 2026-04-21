using GameLibrary.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

public class BucketListController : Controller
{
    private readonly ApplicationDbContext _context;

    public BucketListController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> BucketList()
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Index", "Home");

        var games = await _context.bucket_list
            .Where(b => b.user_id == userId)
            .Join(_context.Games,
                b => b.game_id,
                g => g.id,
                (b, g) => g)
            .ToListAsync();
        ViewBag.TotalBucketGames = games.Count;
        return View(games); // Looks for Views/BucketList/BucketList.cshtml
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int gameId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Index", "Home");

        var entry = await _context.bucket_list
            .FirstOrDefaultAsync(b => b.user_id == userId && b.game_id == gameId);

        if (entry != null)
        {
            _context.bucket_list.Remove(entry);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction("BucketList");
    }
}
